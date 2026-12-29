import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../../core/services/auth.service';

@Component({
  selector: 'app-reset-password',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './reset-password.component.html',
})
export class ResetPasswordComponent {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly authService = inject(AuthService);

  private readonly queryParamMap = toSignal(this.route.queryParamMap, {
    initialValue: this.route.snapshot.queryParamMap,
  });

  readonly token = computed(() => this.queryParamMap().get('token')?.trim() ?? '');
  readonly isSubmitting = signal(false);
  readonly showPassword = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    newPassword: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', [Validators.required]],
  });

  togglePassword(): void {
    this.showPassword.update((v) => !v);
  }

  onSubmit(): void {
    this.errorMessage.set(null);

    const currentToken = this.token();
    if (!currentToken) {
      this.errorMessage.set('Reset token is missing. Please request a new link.');
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.errorMessage.set(
        this.form.controls.newPassword.hasError('minlength')
          ? 'New password must be at least 8 characters.'
          : 'Please fill in all required fields.',
      );
      return;
    }

    const { newPassword, confirmPassword } = this.form.getRawValue();
    if (newPassword !== confirmPassword) {
      this.errorMessage.set('New password and confirmation do not match.');
      return;
    }

    this.isSubmitting.set(true);
    this.authService.resetPassword({ token: currentToken, newPassword }).subscribe({
      next: () => {
        this.isSubmitting.set(false);
        this.authService.logout(false);
        this.router.navigate(['/login'], { queryParams: { passwordReset: '1' } });
      },
      error: (err: HttpErrorResponse) => {
        this.isSubmitting.set(false);
        this.errorMessage.set(this.extractErrorMessage(err));
      },
    });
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
    return 'This reset link is invalid or has expired.';
  }
}
