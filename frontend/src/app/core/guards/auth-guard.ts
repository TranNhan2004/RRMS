import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionStore } from '../stores/session-store';

export const authGuard: CanActivateFn = async (_, state) => {
  const sessionStore = inject(SessionStore);
  const router = inject(Router);

  try {
    const authenticated = await sessionStore.load();

    if (authenticated) {
      return true;
    }

    return router.createUrlTree(['/auth/login'], {
      queryParams: {
        returnUrl: state.url,
      },
    });
  } catch {
    return router.createUrlTree(['/service-unavailable']);
  }
};
