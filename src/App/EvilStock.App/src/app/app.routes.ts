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
        title: 'Přehled · EvilStock',
        loadComponent: () => import('./pages/overview/overview').then((m) => m.Overview),
      },
      {
        path: 'data',
        title: 'Data · EvilStock',
        loadComponent: () => import('./pages/data/data').then((m) => m.Data),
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
