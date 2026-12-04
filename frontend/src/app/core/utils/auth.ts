import { HttpContext, HttpContextToken } from '@angular/common/http';

export const SKIP_AUTH_ERROR_HANDLING = new HttpContextToken<boolean>(() => false);

export function skipAuthErrorHandling(context = new HttpContext()): HttpContext {
  return context.set(SKIP_AUTH_ERROR_HANDLING, true);
}
