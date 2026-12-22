import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { environment } from '../../environments/environment';
import { CustomerSession } from './customer-session';

// Adds "Authorization: Bearer <token>" to calls to our API while the customer is signed in.
// Only our API gets the token, never another site the app might call.
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(CustomerSession).token();
  if (!token || !isOurApi(request.url, environment.apiBaseUrl)) {
    return next(request);
  }
  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};

// With an API address, the URL must be under it ("http://localhost:5062/...", not
// "http://localhost:50620/..."). With none (production: same address as the web app),
// only relative URLs count: "/api/..." but not "//other-site/..." or "https://...".
export function isOurApi(url: string, apiBaseUrl: string): boolean {
  if (apiBaseUrl) {
    return url.startsWith(apiBaseUrl.replace(/\/$/, '') + '/');
  }
  return url.startsWith('/') && !url.startsWith('//');
}
