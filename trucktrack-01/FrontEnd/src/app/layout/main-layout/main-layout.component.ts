import { HttpClient } from '@angular/common/http';
import { Component, HostListener, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { environment } from '../../../environments/environment';
import { AuthService, UserRole } from '../../core/services/auth.service';
import { NotificationBellComponent } from '../components/notification-bell/notification-bell.component';
import { NotificationService } from '../../core/services/notification.service';

interface LayoutProfileDto {
  fullName?: string | null;
  photoUrl?: string | null;
}

@Component({
  selector: 'app-main-layout',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, NotificationBellComponent],
  templateUrl: './main-layout.component.html',
})
export class MainLayoutComponent implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly http = inject(HttpClient);
  private readonly profileUrl = `${environment.apiUrl}/users/me`;

  readonly isSidebarCollapsed = signal(false);
  readonly isAccountMenuOpen = signal(false);
  readonly notificationService = inject(NotificationService);

  readonly userName = signal(this.authService.getUserDisplayName() ?? 'User');
  readonly userRole = this.authService.getUserRole();
  readonly photoUrl = signal<string | null>(null);
  readonly dashboardRoute = this.userRole === 'Driver' ? '/driver/dashboard' : '/dashboard';

  readonly userPhotoUrl = computed(() => {
    const raw = this.photoUrl();
    if (!raw) return null;
    if (raw.startsWith('http') || raw.startsWith('data:')) return raw;
    const apiOrigin = environment.apiUrl.replace(/\/api\/?$/, '');
    return `${apiOrigin}${raw.startsWith('/') ? '' : '/'}${raw}`;
  });

  ngOnInit(): void {
    this.http.get<LayoutProfileDto>(this.profileUrl).subscribe({
      next: (profile) => {
        if (profile.fullName?.trim()) {
          this.userName.set(profile.fullName.trim());
        }
        this.photoUrl.set(profile.photoUrl ?? null);
      },
      error: () => {
        // نبقي الاسم الافتراضي من AuthService والـ fallback الحرفي
      },
    });
  }

  hasRole(roles: UserRole[]): boolean {
    return this.authService.hasRole(roles);
  }

  toggleSidebar(): void {
    this.isSidebarCollapsed.update((collapsed) => !collapsed);
  }

  toggleAccountMenu(event: MouseEvent): void {
    event.stopPropagation();
    this.isAccountMenuOpen.update((open) => !open);
  }

  @HostListener('document:click')
  closeAccountMenu(): void {
    if (this.isAccountMenuOpen()) {
      this.isAccountMenuOpen.set(false);
    }
  }

  logout(): void {
    this.notificationService.stopRealtime();
    this.notificationService.clearState();
    this.isAccountMenuOpen.set(false);
    this.authService.logout(true);
  }

  closeSidebar(): void {
    this.isSidebarCollapsed.set(false);
  }

  onMobileNavClick(): void {
    if (window.innerWidth < 992) {
      this.closeSidebar();
    }
  }
}