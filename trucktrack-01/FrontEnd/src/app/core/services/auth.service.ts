import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { environment } from '../../../environments/environment';
import { tap } from 'rxjs';

export type UserRole = 'Admin' | 'Dispatcher' | 'Driver';

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  expiresAt?: string;
  userId?: number;
  fullName?: string;
  email?: string;
  role?: UserRole;
  mustChangePassword?: boolean;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface ForgotPasswordRequest {
  email: string;
}

export interface ResetPasswordRequest {
  token: string;
  newPassword: string;
}

@Injectable({
  providedIn: 'root',
})
export class AuthService {
  private readonly router = inject(Router);
  private readonly TOKEN_KEY = 'trucktrack_token';
  private readonly VALID_ROLES: readonly UserRole[] = ['Admin', 'Dispatcher', 'Driver'];
  private readonly http = inject(HttpClient);
  // Primary token signal initialized from localStorage
  private readonly _token = signal<string | null>(this.readStoredToken());
  readonly token = this._token.asReadonly();

  // Memoized decoded JWT payload; recomputes only when _token changes
  readonly decodedToken = computed<Record<string, unknown> | null>(() => {
    const rawToken = this._token();
    return rawToken ? this.decodePayload(rawToken) : null;
  });

  // Derived reactive signals for zoneless templates and guards
  readonly userId = computed<number | null>(() => {
    const payload = this.decodedToken();
    if (!payload) return null;

    const id =
      payload['nameid'] ??
      payload['sub'] ??
      payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'];

    return id ? Number(id) : null;
  });

  readonly userRole = computed<UserRole | null>(() => {
    const payload = this.decodedToken();
    if (!payload) return null;

    const role =
      payload['role'] ?? payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'];

    return this.VALID_ROLES.includes(role as UserRole) ? (role as UserRole) : null;
  });

  readonly userDisplayName = computed<string>(() => {
    const payload = this.decodedToken();
    if (!payload) return 'Account';

    const name =
      payload['name'] ??
      payload['unique_name'] ??
      payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] ??
      payload['email'];

    return typeof name === 'string' && name.trim() ? name : 'Account';
  });

  readonly requiresPasswordChange = computed<boolean>(() => {
    const payload = this.decodedToken();
    if (!payload) return false;

    const flag = payload['mustChangePassword'] ?? payload['MustChangePassword'];
    return flag === true || String(flag).toLowerCase() === 'true';
  });

  readonly isAuthenticatedState = computed<boolean>(() => {
    const rawToken = this._token();
    return !!rawToken && !this.isTokenExpired(rawToken);
  });

  constructor() {
    // Sync token signal across browser tabs if localStorage changes externally
    if (typeof window !== 'undefined') {
      window.addEventListener('storage', (event: StorageEvent) => {
        if (event.key === this.TOKEN_KEY) {
          this._token.set(event.newValue);
        }
      });
    }
  }

  saveToken(token: string): void {
    localStorage.setItem(this.TOKEN_KEY, token);
    this._token.set(token);
  }
  login(payload: LoginRequest) {
    return this.http
      .post<LoginResponse>(`${environment.apiUrl}/auth/login`, {
        email: payload.email.trim(),
        password: payload.password,
      })
      .pipe(
        tap((res) => {
          if (res?.token) {
            this.saveToken(res.token);
          }
        }),
      );
  }
  changePassword(payload: ChangePasswordRequest) {
    return this.http.post<{ message?: string }>(`${environment.apiUrl}/auth/change-password`, {
      currentPassword: payload.currentPassword,
      newPassword: payload.newPassword,
    });
  }

  forgotPassword(payload: ForgotPasswordRequest) {
    return this.http.post<{ message?: string }>(`${environment.apiUrl}/auth/forgot-password`, {
      email: payload.email.trim(),
    });
  }

  resetPassword(payload: ResetPasswordRequest) {
    return this.http.post<{ message?: string }>(`${environment.apiUrl}/auth/reset-password`, {
      token: payload.token.trim(),
      newPassword: payload.newPassword,
    });
  }

  getToken(): string | null {
    return this._token();
  }

  isAuthenticated(): boolean {
    return this.isAuthenticatedState();
  }

  isTokenExpired(token?: string): boolean {
    const payload = token ? this.decodePayload(token) : this.decodedToken();
    if (!payload || !payload['exp']) return true;

    const expiryMs = Number(payload['exp']) * 1000;
    return Date.now() >= expiryMs;
  }

  getUserId(): number | null {
    return this.userId();
  }

  getUserRole(): UserRole | null {
    return this.userRole();
  }

  hasRole(allowedRoles: UserRole[]): boolean {
    const currentRole = this.userRole();
    return currentRole !== null && allowedRoles.includes(currentRole);
  }

  getUserDisplayName(): string {
    return this.userDisplayName();
  }

  mustChangePassword(): boolean {
    return this.requiresPasswordChange();
  }

  logout(redirectToLogin = true): void {
    localStorage.removeItem(this.TOKEN_KEY);
    this._token.set(null);
    if (redirectToLogin) {
      this.router.navigate(['/login']);
    }
  }

  private readStoredToken(): string | null {
    return typeof localStorage !== 'undefined' ? localStorage.getItem(this.TOKEN_KEY) : null;
  }

  private decodePayload(token: string): Record<string, unknown> | null {
    try {
      const parts = token.split('.');
      if (parts.length !== 3) return null;

      // Convert Base64URL to standard padded Base64
      const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
      const padded = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), '=');

      const jsonPayload = decodeURIComponent(
        atob(padded)
          .split('')
          .map((c) => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
          .join(''),
      );
      return JSON.parse(jsonPayload) as Record<string, unknown>;
    } catch {
      return null;
    }
  }
}
