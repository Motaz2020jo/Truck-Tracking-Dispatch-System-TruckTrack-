import { AfterViewInit, Component, Input, inject } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService, UserRole } from '../../../core/services/auth.service';

@Component({
  selector: 'app-dashboard-sidebar',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './dashboard-sidebar.component.html',
  styleUrl: './dashboard-sidebar.component.css'
})
export class DashboardSidebarComponent implements AfterViewInit {
  @Input() isCollapsed = false;
  private readonly authService = inject(AuthService);

  ngAfterViewInit(): void {
    (window as any).lucide?.createIcons?.();
  }

  get role(): UserRole | null {
    return this.authService.getUserRole();
  }

  hasRole(roles: UserRole[]): boolean {
    const current = this.role;
    return !current || roles.includes(current);
  }
}