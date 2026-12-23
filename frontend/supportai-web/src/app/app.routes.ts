import { Routes } from '@angular/router';
import { guard } from './auth';
import { Portal } from './portal';
import { Health } from './health';
export const routes: Routes = [
  { path: 'health', component: Health },
  ...['login', 'register'].map((path) => ({ path, component: Portal })),
  ...['home', 'chat', 'orders', 'tickets', 'profile', 'knowledge', 'users', 'activity'].map(
    (path) => ({
      path,
      component: Portal,
      canActivate: [guard],
      data: {
        roles: ['knowledge', 'users', 'activity'].includes(path)
          ? ['Admin']
          : ['orders', 'chat'].includes(path)
            ? ['Customer']
            : path === 'tickets'
              ? ['Customer', 'SupportEmployee']
              : null,
      },
    }),
  ),
  { path: '**', redirectTo: 'home' },
];
