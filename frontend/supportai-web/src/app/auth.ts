import { inject, Injectable, signal } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { HttpClient, HttpInterceptorFn } from '@angular/common/http';
import { tap } from 'rxjs';

export const api = 'http://localhost:5080/api';
export interface User {
  id: string;
  email: string;
  displayName: string;
  role: 'Customer' | 'SupportEmployee' | 'Admin';
  token: string;
}
@Injectable({ providedIn: 'root' })
export class Session {
  readonly user = signal<User | null>(null);
  private http = inject(HttpClient);
  private router = inject(Router);
  login(email: string, password: string) {
    return this.http
      .post<User>(api + '/auth/login', { email, password })
      .pipe(tap((u) => this.user.set(u)));
  }
  logout() {
    this.user.set(null);
    this.router.navigateByUrl('/login');
  }
}
export const guard: CanActivateFn = (route) => {
  const u = inject(Session).user();
  return u && (!route.data['roles'] || route.data['roles'].includes(u.role))
    ? true
    : inject(Router).parseUrl(u ? '/home' : '/login');
};
export const authorize: HttpInterceptorFn = (req, next) => {
  const session = inject(Session);
  const token = session.user()?.token;
  if (!token || !req.url.startsWith(api + '/')) return next(req);
  return next(req.clone({ setHeaders: { Authorization: 'Bearer ' + token } })).pipe(
    tap({
      error: (e) => {
        if (e.status === 401 && session.user()?.token === token) session.logout();
      },
    }),
  );
};
