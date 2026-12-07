import { Routes } from '@angular/router';
import { Layout } from './shell/layout';

export const routes: Routes = [
  {
    path: '',
    component: Layout,
    children: [
      {
        path: '',
        title: 'Pozdravy · EvilStock',
        loadComponent: () => import('./pages/hello/hello').then((m) => m.Hello),
      },
      {
        path: '**',
        title: 'Stránka nenalezena · EvilStock',
        loadComponent: () => import('./shell/not-found').then((m) => m.NotFound),
      },
    ],
  },
];
