import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CreateUserDto, UserResponseDto, UsersService } from '../users';
interface RoleOption {
  id: number;
  name: 'Admin' | 'Dispatcher' | 'Driver';
}

@Component({
  selector: 'app-user-list',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './user-list.component.html',
  styleUrls: ['../../../shared/style/crud-page.css', './user-list.component.css'],
})
export class UserListComponent implements OnInit {
  private readonly usersService = inject(UsersService);
  private readonly fb = inject(FormBuilder);

  readonly roles: readonly RoleOption[] = [
    { id: 1, name: 'Admin' },
    { id: 2, name: 'Dispatcher' },
    { id: 3, name: 'Driver' },
  ];

  readonly users = signal<UserResponseDto[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  readonly isCreateModalOpen = signal(false);
  readonly isSubmitting = signal(false);
  readonly modalError = signal<string | null>(null);
  readonly busyUserId = signal<number | null>(null);

  readonly filterForm = this.fb.nonNullable.group({
    search: [''],
    role: [''],
    isActive: [''],
  });

  readonly createForm = this.fb.nonNullable.group({
    fullName: ['', [Validators.required, Validators.minLength(2)]],
    email: ['', [Validators.required, Validators.email]],
    phoneNumber: ['', [Validators.required, Validators.minLength(7)]],
    roleId: [3, [Validators.required]],
    temporaryPassword: ['', [Validators.required, Validators.minLength(6)]],
    licenceNumber: [''],
    licenceExpiry: [''],
  });

  readonly selectedRoleName = computed(() => {
    const roleId = Number(this.createForm.controls.roleId.value);
    return this.roles.find((r) => r.id === roleId)?.name ?? '';
  });

  readonly isDriverSelected = computed(() => this.selectedRoleName() === 'Driver');

  ngOnInit(): void {
    this.loadUsers();
  }

  loadUsers(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    const raw = this.filterForm.getRawValue();
    const isActive =
      raw.isActive === 'true' ? true : raw.isActive === 'false' ? false : null;

    this.usersService
      .getUsers({
        search: raw.search,
        role: raw.role,
        isActive,
      })
      .subscribe({
        next: (data) => {
          this.users.set(data);
          this.isLoading.set(false);
        },
        error: (err: HttpErrorResponse) => {
          this.isLoading.set(false);
          this.errorMessage.set(
            err.error?.detail || err.error?.message || 'Failed to load users.',
          );
        },
      });
  }

  resetFilters(): void {
    this.filterForm.reset({ search: '', role: '', isActive: '' });
    this.loadUsers();
  }

  openCreateModal(): void {
    this.modalError.set(null);
    this.createForm.reset({
      fullName: '',
      email: '',
      phoneNumber: '',
      roleId: 3,
      temporaryPassword: '',
      licenceNumber: '',
      licenceExpiry: '',
    });
    this.isCreateModalOpen.set(true);
  }

  closeCreateModal(): void {
    if (this.isSubmitting()) return;
    this.isCreateModalOpen.set(false);
    this.modalError.set(null);
  }

  submitCreateUser(): void {
    this.modalError.set(null);

    if (this.createForm.invalid) {
      this.createForm.markAllAsTouched();
      return;
    }

    const raw = this.createForm.getRawValue();
    const roleId = Number(raw.roleId);
    const isDriver = this.roles.find((r) => r.id === roleId)?.name === 'Driver';

    const payload: CreateUserDto = {
      fullName: raw.fullName.trim(),
      email: raw.email.trim(),
      phoneNumber: raw.phoneNumber.trim(),
      roleId,
      temporaryPassword: raw.temporaryPassword,
      licenceNumber: isDriver ? raw.licenceNumber.trim() || null : null,
      licenceExpiry: isDriver && raw.licenceExpiry ? raw.licenceExpiry : null,
    };

    this.isSubmitting.set(true);

    this.usersService.createUser(payload).subscribe({
      next: (created) => {
        this.isSubmitting.set(false);
        this.isCreateModalOpen.set(false);
        this.users.update((list) => [created, ...list]);
        this.successMessage.set(
          `User "${created.fullName}" created. Temporary password must be changed on first login.`,
        );
      },
      error: (err: HttpErrorResponse) => {
        this.isSubmitting.set(false);
        if (err.status === 409) {
          this.modalError.set(
            err.error?.detail || err.error?.message || 'A user with this email already exists.',
          );
        } else {
          this.modalError.set(
            err.error?.detail || err.error?.message || 'Failed to create user.',
          );
        }
      },
    });
  }

  toggleUserStatus(user: UserResponseDto): void {
    if (this.busyUserId() === user.id) return;

    const nextStatus = !user.isActive;
    if (!nextStatus && !window.confirm(`Deactivate account for ${user.fullName}?`)) {
      return;
    }

    this.errorMessage.set(null);
    this.busyUserId.set(user.id);

    this.usersService.setUserActiveStatus(user.id, nextStatus).subscribe({
      next: (updated) => {
        this.busyUserId.set(null);
        this.users.update((list) =>
          list.map((item) => (item.id === updated.id ? updated : item)),
        );
        this.successMessage.set(
          `Account ${updated.isActive ? 'activated' : 'deactivated'} for ${updated.fullName}.`,
        );
      },
      error: (err: HttpErrorResponse) => {
        this.busyUserId.set(null);
        this.errorMessage.set(
          err.error?.detail || err.error?.message || 'Failed to update account status.',
        );
      },
    });
  }

  onRoleChange(user: UserResponseDto, event: Event): void {
    const select = event.target as HTMLSelectElement;
    const roleId = Number(select.value);
    if (!roleId || roleId === user.roleId || this.busyUserId() === user.id) return;

    this.errorMessage.set(null);
    this.busyUserId.set(user.id);

    this.usersService.changeUserRole(user.id, roleId).subscribe({
      next: (updated) => {
        this.busyUserId.set(null);
        this.users.update((list) =>
          list.map((item) => (item.id === updated.id ? updated : item)),
        );
        this.successMessage.set(`Updated role for ${updated.fullName} to ${updated.roleName}.`);
      },
      error: (err: HttpErrorResponse) => {
        this.busyUserId.set(null);
        select.value = String(user.roleId);
        this.errorMessage.set(
          err.error?.detail || err.error?.message || 'Failed to update user role.',
        );
      },
    });
  }
}