import { ApplicationConfig, LOCALE_ID, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, TitleStrategy } from '@angular/router';

import { provideHttpClient, withInterceptors, withXsrfConfiguration } from '@angular/common/http';
import { provideTeamPlatformUI } from '@team-platform/ui';
import { routes } from './app.routes';
import { CSRF_COOKIE_NAME, CSRF_HEADER_NAME } from './core/constants/interceptors';
import { apiBaseUrlInterceptor } from './core/interceptors/api-base-url-interceptor';
import { authInterceptor } from './core/interceptors/auth-interceptor';
import { PageTitleStrategy } from './core/strategies/page-title-strategy';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideHttpClient(
      withInterceptors([apiBaseUrlInterceptor, authInterceptor]),
      withXsrfConfiguration({
        cookieName: CSRF_COOKIE_NAME,
        headerName: CSRF_HEADER_NAME,
      }),
    ),
    provideTeamPlatformUI(),
    {
      provide: LOCALE_ID,
      useValue: 'vi-VN',
    },
    {
      provide: TitleStrategy,
      useClass: PageTitleStrategy,
    },
  ],
};
