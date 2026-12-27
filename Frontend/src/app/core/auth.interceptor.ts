import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { environment } from '../../environments/environment';
import { CustomerSession } from './customer-session';

// Adds "Authorization: Bearer <token>" to calls to our API while the customer is signed in.
// Only our API gets the token, never another site the app might call.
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

// Reads both addresses the way the browser will, then compares the site (scheme, host and
// port) and the path. A plain text check misses tricks such as "/\other-site", which the
// browser sends to other-site. With no API address (production), the API is on the same site
// as the web app.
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