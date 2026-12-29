import { Component, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../../core/services/auth.service';

@Component({
  selector: 'app-forgot-password',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './forgot-password.component.html',
})
export class ForgotPasswordComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);

  readonly isAuthenticated = this.authService.isAuthenticatedState;
  readonly backRoute = computed(() => (this.isAuthenticated() ? '/profile' : '/login'));
  readonly backLabel = computed(() =>
    this.isAuthenticated() ? 'Back to Profile' : 'Back to Sign in',
  );

  readonly isSubmitting = signal(false);
  readonly submitted = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    email: [
      this.readEmailFromToken(),
      [Validators.required, Validators.email, Validators.maxLength(256)],
    ],
  });

  onSubmit(): void {
    this.errorMessage.set(null);

    const trimmedEmail = this.form.controls.email.value.trim();
    this.form.controls.email.setValue(trimmedEmail);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.authService.forgotPassword({ email: trimmedEmail }).subscribe({
      next: () => {
        this.isSubmitting.set(false);
        this.submitted.set(true);
      },
      error: (err: HttpErrorResponse) => {
        this.isSubmitting.set(false);
        this.errorMessage.set(this.extractErrorMessage(err));
      },
    });
  }

  private readEmailFromToken(): string {
    const payload = this.authService.decodedToken();
    const email =
      payload?.['email'] ??
      payload?.['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress'];
    return typeof email === 'string' ? email.trim() : '';
  }

  private extractErrorMessage(err: HttpErrorResponse): string {
    const body = err.error;
    if (body && typeof body === 'object') {
      const typed = body as {
        detail?: string;
        message?: string;
        title?: string;
        errors?: Record<string, string[]>;
      };
      if (typed.detail) return typed.detail;
      if (typed.message) return typed.message;
      if (typed.errors) {
        const firstError = Object.values(typed.errors).flat().find(Boolean);
        if (firstError) return firstError;
      }
      if (typed.title) return typed.title;
    }
    return 'Unable to process your request right now. Please try again.';
  }
}
