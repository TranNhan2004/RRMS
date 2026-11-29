import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { RoleName } from '../enums/uam';
import { AuthService } from '../services/auth-service';

export const authorizationGuard: CanActivateFn = (route) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  const currentUser = authService.currentUser();

  if (!currentUser) {
    return router.createUrlTree(['/page-not-found']);
  }

  const requiredRoles = (route.data['roles'] as RoleName[] | undefined) ?? [];

  const hasRole = requiredRoles.length === 0 || requiredRoles.includes(currentUser.activeRoleName);

  return hasRole ? true : router.createUrlTree(['/page-not-found']);
};
