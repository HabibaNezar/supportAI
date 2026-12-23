import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRouteSnapshot, provideRouter, Router, RouterStateSnapshot } from '@angular/router';
import { api, authorize, guard, Session } from './auth';

describe('Session boundaries', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(withInterceptors([authorize])), provideHttpClientTesting()],
    });
    TestBed.inject(Session).user.set({
      id: 'demo', email: 'mira@supportai.test', displayName: 'Mira', role: 'Customer', token: 'fixture',
    });
  });
  it('keeps credentials on the API origin and prefix', () => {
    const http = TestBed.inject(HttpClient);
    const mock = TestBed.inject(HttpTestingController);
    for (const url of [api + '/orders', 'http://localhost:5678/webhook', api + '-other', 'https://example.invalid/']) {
      http.get(url).subscribe();
      const req = mock.expectOne(url);
      expect(req.request.headers.get('Authorization')).toBe(url === api + '/orders' ? 'Bearer fixture' : null);
      req.flush({});
    }
    mock.verify();
  });
  it('redirects unauthorized users and permits their own routes', () => {
    const check = (role: string) => TestBed.runInInjectionContext(() =>
      guard({data: {roles: [role]}} as unknown as ActivatedRouteSnapshot, {} as RouterStateSnapshot));
    expect(check('Customer')).toBe(true);
    expect(String(check('Admin'))).toBe('/home');
    TestBed.inject(Session).user.set(null);
    expect(String(check('Customer'))).toBe('/login');
  });
  it('clears an expired session on 401', () => {
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    TestBed.inject(HttpClient).get(api + '/orders').subscribe({ error: () => undefined });
    TestBed.inject(HttpTestingController).expectOne(api + '/orders').flush({}, {status: 401, statusText: 'Unauthorized'});
    expect(TestBed.inject(Session).user()).toBeNull();
  });
});
