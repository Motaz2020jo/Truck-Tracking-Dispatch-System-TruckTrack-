import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../../environments/environment';

export interface UserProfileResponseDto {
  id: number;
  roleId?: number;
  roleName?: string | null;
  role?: string | null;
  fullName: string;
  email: string;
  phoneNumber: string;
  photoUrl?: string | null;
  licenceNumber?: string | null;
  licenceExpiry?: string | null;
  isActive?: boolean;
  mustChangePassword?: boolean;
}

export interface UpdateProfileRequestDto {
  fullName: string;
  phoneNumber: string;
  licenceNumber?: string | null;
  licenceExpiry?: string | null;
}

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './profile.component.html',
  styleUrl: './profile.component.css',
})
export class ProfileComponent implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly fb = inject(FormBuilder);
  private readonly baseUrl = `${environment.apiUrl}/users/me`;

  readonly profile = signal<UserProfileResponseDto | null>(null);
  readonly isLoading = signal(false);
  readonly isSaving = signal(false);
  readonly isUploadingPhoto = signal(false);
  readonly selectedFile = signal<File | null>(null);
  readonly previewUrl = signal<string | null>(null);

  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    fullName: ['', [Validators.required, Validators.minLength(2)]],
    phoneNumber: ['', [Validators.required, Validators.minLength(7)]],
    licenceNumber: [''],
    licenceExpiry: [''],
  });

 readonly isDriver = computed(() => {
  const p = this.profile();
  const roleValue = (p?.role ?? p?.roleName ?? '').trim().toLowerCase();
  return roleValue === 'driver';
});

  readonly displayPhotoUrl = computed(() => {
    if (this.previewUrl()) return this.previewUrl();
    const photoUrl = this.profile()?.photoUrl;
    if (!photoUrl) return null;
    if (photoUrl.startsWith('http')) return photoUrl;
    const apiOrigin = environment.apiUrl.replace(/\/api\/?$/, '');
    return `${apiOrigin}${photoUrl.startsWith('/') ? '' : '/'}${photoUrl}`;
  });

  ngOnInit(): void {
    this.loadProfile();
  }

  loadProfile(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.http.get<UserProfileResponseDto>(this.baseUrl).subscribe({
      next: (data) => {
        this.profile.set(data);
        this.form.reset({
          fullName: data.fullName ?? '',
          phoneNumber: data.phoneNumber ?? '',
          licenceNumber: data.licenceNumber ?? '',
          licenceExpiry: data.licenceExpiry ? data.licenceExpiry.slice(0, 10) : '',
        });
        this.isLoading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.isLoading.set(false);
        this.errorMessage.set(
          err.error?.detail || err.error?.message || 'Failed to load profile.',
        );
      },
    });
  }

  saveProfile(): void {
    this.errorMessage.set(null);
    this.successMessage.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    const payload: UpdateProfileRequestDto = {
      fullName: raw.fullName.trim(),
      phoneNumber: raw.phoneNumber.trim(),
      licenceNumber: this.isDriver() ? raw.licenceNumber.trim() || null : null,
      licenceExpiry: this.isDriver() && raw.licenceExpiry ? raw.licenceExpiry : null,
    };

    this.isSaving.set(true);

    this.http.put<UserProfileResponseDto>(this.baseUrl, payload).subscribe({
      next: (updated) => {
        this.isSaving.set(false);
        this.profile.set(updated);
        this.successMessage.set('Profile updated successfully.');
      },
      error: (err: HttpErrorResponse) => {
        this.isSaving.set(false);
        this.errorMessage.set(
          err.error?.detail || err.error?.message || 'Failed to update profile.',
        );
      },
    });
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;

    this.errorMessage.set(null);
    this.successMessage.set(null);

    if (!file) {
      this.selectedFile.set(null);
      this.previewUrl.set(null);
      return;
    }

    this.selectedFile.set(file);

    const reader = new FileReader();
    reader.onload = () => {
      this.previewUrl.set(typeof reader.result === 'string' ? reader.result : null);
    };
    reader.readAsDataURL(file);
  }

  uploadPhoto(): void {
    const file = this.selectedFile();
    if (!file || this.isUploadingPhoto()) return;

    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.isUploadingPhoto.set(true);

    const formData = new FormData();
    formData.append('file', file);

    this.http.post<UserProfileResponseDto>(`${this.baseUrl}/photo`, formData).subscribe({
      next: (updated) => {
        this.isUploadingPhoto.set(false);
        this.selectedFile.set(null);
        this.previewUrl.set(null);
        this.profile.set(updated);
        this.successMessage.set('Profile photo updated successfully.');
      },
      error: (err: HttpErrorResponse) => {
        this.isUploadingPhoto.set(false);
        this.errorMessage.set(
          err.error?.detail || err.error?.message || 'Failed to upload photo.',
        );
      },
    });
  }
}


