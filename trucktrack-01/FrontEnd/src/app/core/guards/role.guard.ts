import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService, UserRole } from '../services/auth.service';

export const roleGuard: CanActivateFn = (route) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  const allowedRoles = (route.data?.['roles'] as UserRole[]) ?? [];
  const currentRole = authService.getUserRole();

  if (!currentRole) {
    authService.logout(false);
    return router.createUrlTree(['/login']);
  }

  if (allowedRoles.includes(currentRole)) {
    return true;
  }

  const fallbackRoute = currentRole === 'Driver' ? '/driver/dashboard' : '/dashboard';
  return router.createUrlTree([fallbackRoute]);
};