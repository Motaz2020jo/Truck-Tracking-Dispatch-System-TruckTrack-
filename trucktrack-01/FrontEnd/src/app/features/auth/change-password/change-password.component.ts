import { Component, computed, inject, signal } from '@angular/core';
import { CommonModule, Location } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../../core/services/auth.service';

@Component({
  selector: 'app-change-password',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './change-password.component.html',
  styleUrl: './change-password.component.css',
})
export class ChangePasswordComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly location = inject(Location);

  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly mustChange = this.authService.requiresPasswordChange;
  readonly backRoute = computed(() =>
    this.authService.userRole() === 'Driver' ? '/my-trips' : '/dashboard',
  );

  readonly form = this.fb.nonNullable.group({
    currentPassword: ['', [Validators.required]],
    newPassword: ['', [Validators.required, Validators.minLength(8)]],
    confirmPassword: ['', [Validators.required]],
  });

  goBack(): void {
    if (window.history.length > 1) {
      this.location.back();
      return;
    }
    this.router.navigate([this.backRoute()]);
  }

  submit(): void {
    this.errorMessage.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.errorMessage.set('Please fill in all required fields.');
      return;
    }

    const { currentPassword, newPassword, confirmPassword } = this.form.getRawValue();
    if (newPassword !== confirmPassword) {
      this.errorMessage.set('New password and confirmation do not match.');
      return;
    }

    this.loading.set(true);
    this.authService.changePassword({ currentPassword, newPassword }).subscribe({
      next: () => {
        this.loading.set(false);
        this.authService.logout(false);
        this.router.navigate(['/login'], { queryParams: { passwordChanged: '1' } });
      },
      error: (err: HttpErrorResponse) => {
        this.loading.set(false);
        const body = err.error as { message?: string; title?: string; detail?: string } | null;
        this.errorMessage.set(
          body?.detail ||
            body?.message ||
            body?.title ||
            'Failed to change password. Please check your current password.',
        );
      },
    });
  }
}
