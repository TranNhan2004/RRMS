import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { SessionStore } from '../stores/session-store';
import { SKIP_AUTH_ERROR_HANDLING } from '../utils/auth';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  if (req.context.get(SKIP_AUTH_ERROR_HANDLING)) {
    return next(req);
  }

  const sessionStore = inject(SessionStore);
  const router = inject(Router);

  const currentUser = sessionStore.currentUser();

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      if (
        error.status === 401 &&
        currentUser !== null &&
        sessionStore.currentUser() === currentUser
      ) {
        sessionStore.clear();
        void router.navigateByUrl('/auth/login');
      }

      return throwError(() => error);
    }),
  );
};
