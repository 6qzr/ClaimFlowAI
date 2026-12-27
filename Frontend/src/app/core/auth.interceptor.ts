import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { environment } from '../../environments/environment';
import { CustomerSession } from './customer-session';

// Adds the customer token only to the appropriate API requests.
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(CustomerSession).token();

  // Preserve the staff token and exclude personnel API requests.
  if (
    request.headers.has('Authorization') ||
    isOurApi(
      request.url,
      `${environment.apiBaseUrl}/api/personnel`
    )
  ) {
    return next(request);
  }

  // Only our API gets the customer token.
  if (!token || !isOurApi(request.url, environment.apiBaseUrl)) {
    return next(request);
  }

  return next(
    request.clone({
      setHeaders: {
        Authorization: `Bearer ${token}`
      }
    })
  );
};

// Compare the target origin and path with our API.
export function isOurApi(
  url: string,
  apiBaseUrl: string,
  pageOrigin = location.origin
): boolean {
  const target = new URL(url, pageOrigin);
  const api = new URL(apiBaseUrl || '/', pageOrigin);

  const apiPath = api.pathname.endsWith('/')
    ? api.pathname
    : api.pathname + '/';

  return target.origin === api.origin &&
    target.pathname.startsWith(apiPath);
}