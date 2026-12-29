import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface UserResponseDto {
  id: number;
  roleId: number;
  roleName: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  photoUrl?: string | null;
  licenceNumber?: string | null;
  licenceExpiry?: string | null;
  isActive: boolean;
  mustChangePassword: boolean;
}

export interface CreateUserDto {
  fullName: string;
  email: string;
  phoneNumber: string;
  roleId: number;
  temporaryPassword: string;
  licenceNumber?: string | null;
  licenceExpiry?: string | null;
}

export interface UserFilterParams {
  search?: string;
  role?: string;
  isActive?: boolean | null;
}

@Injectable({
  providedIn: 'root',
})
export class UsersService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/users`;

  getUsers(filters: UserFilterParams = {}): Observable<UserResponseDto[]> {
    let params = new HttpParams();

    if (filters.search?.trim()) {
      params = params.set('search', filters.search.trim());
    }
    if (filters.role?.trim()) {
      params = params.set('role', filters.role.trim());
    }
    if (filters.isActive !== null && filters.isActive !== undefined) {
      params = params.set('isActive', String(filters.isActive));
    }

    return this.http.get<UserResponseDto[]>(this.baseUrl, { params });
  }

  createUser(payload: CreateUserDto): Observable<UserResponseDto> {
    return this.http.post<UserResponseDto>(this.baseUrl, payload);
  }

  changeUserRole(userId: number, roleId: number): Observable<UserResponseDto> {
    return this.http.patch<UserResponseDto>(`${this.baseUrl}/${userId}/role`, { roleId });
  }

  setUserActiveStatus(userId: number, isActive: boolean): Observable<UserResponseDto> {
    return this.http.patch<UserResponseDto>(`${this.baseUrl}/${userId}/status`, { isActive });
  }
}