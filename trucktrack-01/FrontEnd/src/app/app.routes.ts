import { inject } from '@angular/core';
import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { passwordChangeGuard } from './core/guards/password-change.guard';
import { roleGuard } from './core/guards/role.guard';
import { AuthService } from './core/services/auth.service';

export const routes: Routes = [
  // 1. Public routes wrapped inside PublicLayoutComponent (Heroic Features template)
  {
    path: '',
    loadComponent: () =>
      import('./layout/public-layout/public-layout.component').then((m) => m.PublicLayoutComponent),
    children: [
      {
        path: '',
        pathMatch: 'full',
        loadComponent: () =>
          import('./features/home/home.component').then((m) => m.HomeComponent),
      },
      {
        path: 'login',
        loadComponent: () =>
          import('./features/auth/login/login.component').then((m) => m.LoginComponent),
      },
      {
        path: 'track/:token',
        loadComponent: () =>
          import('./features/public-tracking/public-track/public-track.component').then(
            (m) => m.PublicTrackComponent,
          ),
      },
      {
        path: 'forgot-password',
        title: 'Forgot Password | TruckTrack',
        loadComponent: () =>
          import('./features/auth/forgot-password/forgot-password.component').then(
            (m) => m.ForgotPasswordComponent,
          ),
      },
      {
        path: 'reset-password',
        title: 'Reset Password | TruckTrack',
        loadComponent: () =>
          import('./features/auth/reset-password/reset-password.component').then(
            (m) => m.ResetPasswordComponent,
          ),
      },
    ],
  },

  // 2. Mandatory password change on first login (FR-01)
  {
    path: 'change-password',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/auth/change-password/change-password.component').then(
        (m) => m.ChangePasswordComponent,
      ),
  },

  // 3. Protected routes wrapped inside MainLayoutComponent (AdminKit template)
  {
    path: '',
    canActivate: [authGuard, passwordChangeGuard],
    canActivateChild: [authGuard, passwordChangeGuard],
    loadComponent: () =>
      import('./layout/main-layout/main-layout.component').then((m) => m.MainLayoutComponent),
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: () => {
          const authService = inject(AuthService);
          return authService.getUserRole() === 'Driver' ? '/driver/dashboard' : '/dashboard';
        },
      },

      // Operations dashboard — Admin & Dispatcher
      {
        path: 'dashboard',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher'] },
        loadComponent: () =>
          import('./features/dashboard/dashboard/dashboard.component').then(
            (m) => m.DashboardComponent,
          ),
      },

      // Driver dashboard — Driver only
      {
        path: 'driver/dashboard',
        canActivate: [roleGuard],
        data: { roles: ['Driver'] },
        loadComponent: () =>
          import('./features/dashboard/driver-dashboard/driver-dashboard.component').then(
            (m) => m.DriverDashboardComponent,
          ),
      },

      {
        path: 'profile',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher', 'Driver'] },
        loadComponent: () =>
          import('./features/profile/profile/profile.component').then((m) => m.ProfileComponent),
      },

      {
        path: 'profile/forgot-password',
        title: 'Reset Password | TruckTrack',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher', 'Driver'] },
        loadComponent: () =>
          import('./features/auth/forgot-password/forgot-password.component').then(
            (m) => m.ForgotPasswordComponent,
          ),
      },

      // User management — Admin only (FR-06)
      {
        path: 'users',
        canActivate: [roleGuard],
        data: { roles: ['Admin'] },
        loadComponent: () =>
          import('./features/users/user-list/user-list.component').then((m) => m.UserListComponent),
      },
      // Audit logs — Admin only (Bonus)
      {
        path: 'audit-logs',
        canActivate: [roleGuard],
        data: { roles: ['Admin'] },
        loadComponent: () =>
          import('./features/audit-logs/audit-logs.component').then((m) => m.AuditLogsComponent),
      },

      // Fleet, customers, and zones management — Admin & Dispatcher (FR-07..09)
      {
        path: 'trucks',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher'] },
        loadComponent: () =>
          import('./features/trucks/truck-list/truck-list.component').then(
            (m) => m.TruckListComponent,
          ),
      },
      {
        path: 'customers',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher'] },
        children: [
          {
            path: '',
            loadComponent: () =>
              import('./features/customers/customer-list/customer-list.component').then(
                (m) => m.CustomerListComponent,
              ),
          },
          {
            path: ':id',
            loadComponent: () =>
              import('./features/customers/customer-detail/customer-detail.component').then(
                (m) => m.CustomerDetailComponent,
              ),
          },
        ],
      },
      {
        path: 'zones',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher'] },
        loadComponent: () =>
          import('./features/zones/zone-list/zone-list.component').then((m) => m.ZoneListComponent),
      },

      // Trip dispatch and management — Admin & Dispatcher (FR-10..14)
      {
        path: 'trips',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher'] },
        loadComponent: () =>
          import('./features/trips/trip-list/trip-list.component').then((m) => m.TripListComponent),
      },
      {
        path: 'trips/create',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher'] },
        loadComponent: () =>
          import('./features/trips/trip-create/trip-create.component').then(
            (m) => m.TripCreateComponent,
          ),
      },
      {
        path: 'trips/:id',
        title: 'Trip Details | TruckTrack',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher', 'Driver'] },
        loadComponent: () =>
          import('./features/trips/trip-details/trip-details.component').then(
            (m) => m.TripDetailsComponent,
          ),
      },

      // Driver trips — Driver only (FR-15, FR-20)
      {
        path: 'my-trips',
        canActivate: [roleGuard],
        data: { roles: ['Driver'] },
        loadComponent: () =>
          import('./features/driver-trips/my-trips/my-trips.component').then(
            (m) => m.MyTripsComponent,
          ),
      },

      // Live tracking map and alerts — Admin & Dispatcher (FR-18, FR-21, FR-22)
      {
        path: 'live-map',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher'] },
        loadComponent: () =>
          import('./features/live-map/live-map/live-map.component').then((m) => m.LiveMapComponent),
      },
      {
        path: 'alerts',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher'] },
        loadComponent: () =>
          import('./features/alerts/alert-list/alert-list.component').then(
            (m) => m.AlertListComponent,
          ),
      },
      {
        path: 'resolution-notes',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher'] },
        loadComponent: () =>
          import('./features/alerts/resolution-notes/resolution-notes.component').then(
            (m) => m.ResolutionNotesComponent,
          ),
      },
    ],
  },

  // Fallback route

  {
    path: '**',
    title: 'Page Not Found | TruckTrack',
    loadComponent: () =>
      import('./shared/components/not-found/not-found.component').then(
        (m) => m.NotFoundComponent,
      ),
  },
];