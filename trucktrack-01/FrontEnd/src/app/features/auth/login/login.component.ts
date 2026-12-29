import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../../core/services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './login.component.html',
  styleUrl: './login.component.css',
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly successMessage = signal<string | null>(
    this.route.snapshot.queryParamMap.get('passwordReset') === '1'
      ? 'Your password has been reset. Please sign in with your new password.'
      : this.route.snapshot.queryParamMap.get('passwordChanged') === '1'
        ? 'Your password has been changed. Please sign in again.'
        : null,
  );

  readonly isSubmitting = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly showPassword = signal(false);

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(6)]],
  });

  togglePassword(): void {
    this.showPassword.update((v) => !v);
  }

  onSubmit(): void {
    this.errorMessage.set(null);
    this.successMessage.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);

    this.authService.login(this.form.getRawValue()).subscribe({
      next: (res) => {
        this.isSubmitting.set(false);

        const mustChange = res.mustChangePassword ?? this.authService.mustChangePassword();

        if (mustChange) {
          this.router.navigate(['/change-password']);
          return;
        }

        const role = res.role ?? this.authService.getUserRole();
        if (role === 'Driver') {
          this.router.navigate(['/my-trips']);
        } else {
          this.router.navigate(['/dashboard']);
        }
      },
      error: (err: HttpErrorResponse) => {
        this.isSubmitting.set(false);

        if (err.status === 403) {
          this.errorMessage.set(err.error?.detail || 'This account has been deactivated.');
        } else if (err.status === 401) {
          this.errorMessage.set(err.error?.detail || 'Invalid email or password.');
        } else {
          this.errorMessage.set(
            err.error?.detail || 'Unable to sign in right now. Please try again.',
          );
        }
      },
    });
  }
}
