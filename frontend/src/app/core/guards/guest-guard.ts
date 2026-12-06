import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

import { SessionStore } from '../stores/session-store';

export const guestGuard: CanActivateFn = async () => {
  const sessionStore = inject(SessionStore);
  const router = inject(Router);

  try {
    const authenticated = await sessionStore.load(true);

    return authenticated ? router.createUrlTree(['/home']) : true;
  } catch {
    return router.createUrlTree(['/service-unavailable']);
  }
};
