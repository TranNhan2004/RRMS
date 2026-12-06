import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionStore } from '../stores/session-store';

export const authorizationGuard: CanActivateFn = (route) => {
  const sessionStore = inject(SessionStore);
  const router = inject(Router);

  const currentUser = sessionStore.currentUser();

  if (!currentUser) {
    return router.createUrlTree(['/page-not-found']);
  }

  const requiredRoles = (route.data['roles'] as string[] | undefined) ?? [];

  const hasRole = requiredRoles.length === 0 || requiredRoles.includes(currentUser.activeRoleCode);

  return hasRole ? true : router.createUrlTree(['/page-not-found']);
};
