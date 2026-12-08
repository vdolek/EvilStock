import { Routes } from '@angular/router';
import { signedInGuard, signedOutGuard } from './auth/auth.guards';
import { Layout } from './shell/layout';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Přihlášení · EvilStock',
    canActivate: [signedOutGuard],
    loadComponent: () => import('./pages/login/login').then((m) => m.Login),
  },
  {
    path: '',
    component: Layout,
    canActivate: [signedInGuard],
    children: [
      {
        path: '',
        title: 'Pozdravy · EvilStock',
        loadComponent: () => import('./pages/hello/hello').then((m) => m.Hello),
      },
      {
        path: 'settings',
        title: 'Nastavení · EvilStock',
        loadComponent: () => import('./pages/settings/settings').then((m) => m.Settings),
      },
      {
        path: '**',
        title: 'Stránka nenalezena · EvilStock',
        loadComponent: () => import('./shell/not-found').then((m) => m.NotFound),
      },
    ],
  },
];
