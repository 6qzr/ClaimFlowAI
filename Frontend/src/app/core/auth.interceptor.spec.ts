import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environments/environment';
import { authInterceptor, isOurApi } from './auth.interceptor';
import { CustomerSession } from './customer-session';

describe('authInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let session: CustomerSession;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    session = TestBed.inject(CustomerSession);
  });

  afterEach(() => backend.verify());

  it('sends the token to our API once signed in', () => {
    session.signIn('abc');

    http.get(`${environment.apiBaseUrl}/api/incidents/drafts`).subscribe();

    expect(backend.expectOne(() => true).request.headers.get('Authorization')).toBe('Bearer abc');
  });

  it('sends no token before sign-in', () => {
    http.get(`${environment.apiBaseUrl}/api/incidents/drafts`).subscribe();

    expect(backend.expectOne(() => true).request.headers.has('Authorization')).toBe(false);
  });

  it('never sends the token to another site', () => {
    session.signIn('abc');

    http.get('https://example.com/data').subscribe();

    expect(backend.expectOne(() => true).request.headers.has('Authorization')).toBe(false);
  });
});

describe('isOurApi', () => {
  it('with an API address, accepts only URLs under it', () => {
    expect(isOurApi('http://localhost:5062/api/incidents', 'http://localhost:5062')).toBe(true);
    expect(isOurApi('http://localhost:50620/api/incidents', 'http://localhost:5062')).toBe(false);
    expect(isOurApi('https://example.com/data', 'http://localhost:5062')).toBe(false);
  });

  it('without an API address (production), accepts only relative URLs', () => {
    expect(isOurApi('/api/incidents', '')).toBe(true);
    expect(isOurApi('https://example.com/data', '')).toBe(false);
    expect(isOurApi('//example.com/data', '')).toBe(false);
    // Browsers read a backslash like a slash, so this one leaves the site too.
    expect(isOurApi('/\\example.com/data', '')).toBe(false);
  });
});

describe('CustomerSession', () => {
  it('takes the token from the URL in development', () => {
    const session = new CustomerSession();

    session.useTokenFromUrlInDevelopment('http://localhost:4200/?token=abc');

    expect(session.token()).toBe('abc');
    expect(session.isSignedIn()).toBe(true);
  });
});
