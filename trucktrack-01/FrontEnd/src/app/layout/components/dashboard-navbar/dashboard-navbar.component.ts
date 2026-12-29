import { Component, EventEmitter, Output, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { NotificationService } from '../../../core/services/notification.service';

@Component({
  selector: 'app-dashboard-navbar',
  imports: [RouterLink],
  templateUrl: './dashboard-navbar.component.html',
  styleUrl: './dashboard-navbar.component.css',
})
export class DashboardNavbarComponent {
  @Output() toggleSidebar = new EventEmitter<void>();
  private readonly authService = inject(AuthService);
  private readonly notificationService = inject(NotificationService);

  onLogout(): void {
    this.authService.logout(true);
  }
}
