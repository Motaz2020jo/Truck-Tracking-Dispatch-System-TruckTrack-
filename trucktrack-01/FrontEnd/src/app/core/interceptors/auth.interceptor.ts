import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { EMPTY, catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from '../services/auth.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);

  const isApiRequest = req.url.startsWith(environment.apiUrl);

  // Extract pathname so query parameters cannot falsely match public endpoint rules
  let pathname = req.url;
  try {
    pathname = new URL(req.url, environment.apiUrl).pathname;
  } catch {
    pathname = req.url.split('?')[0];
  }

  const normalizedPath = pathname.toLowerCase();
  const isPublicEndpoint =
    normalizedPath.includes('/auth/login') ||
    normalizedPath.includes('/public/') ||
    /(^|\/)trips\/track\/[^/]+\/?$/i.test(pathname);

  if (!isApiRequest || isPublicEndpoint) {
    return next(req);
  }

  const token = authService.getToken();
  let authReq = req;

  if (token) {
    if (authService.isTokenExpired(token)) {
      authService.logout(true);
      return EMPTY;
    }

    authReq = req.clone({
      setHeaders: {
        Authorization: `Bearer ${token}`,
      },
    });
  }

  return next(authReq).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status === 401) {
        authService.logout(true);
      }
      return throwError(() => error);
    }),
  );
};
