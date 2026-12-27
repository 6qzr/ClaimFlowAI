import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { DashboardPage } from './dashboard-page';

describe('DashboardPage', () => {
  it('sends only the filters that were chosen', () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const page = TestBed.createComponent(DashboardPage).componentInstance;
    const http = TestBed.inject(HttpTestingController);
    http.match(() => true); // the requests made when the page opens

    page.load('2026-12-01', '', '', 'theft');

    const request = http.expectOne((r) => r.url.endsWith('/metrics'));
    expect(request.request.params.keys()).toEqual(['from', 'category']);
  });
});
