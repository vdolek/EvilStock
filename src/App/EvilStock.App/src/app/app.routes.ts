import { Routes } from '@angular/router';
import { signedInGuard, signedOutGuard } from './auth/auth.guards';
import { Layout } from './shell/layout';
import type { PageData } from './shell/navigation';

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
        data: { wide: true, named: 'Přehled' } satisfies PageData,
        loadComponent: () => import('./pages/overview/overview').then((m) => m.Overview),
      },
      {
        path: 'transactions',
        title: 'Transakce · EvilStock',
        data: { wide: true, named: 'Transakce' } satisfies PageData,
        loadComponent: () => import('./pages/transactions/transactions').then((m) => m.Transactions),
      },
      {
        path: 'analyses',
        title: 'Analýzy · EvilStock',
        loadComponent: () => import('./pages/analyses/analyses').then((m) => m.Analyses),
      },
      {
        path: 'allocation',
        title: 'Alokace · EvilStock',
        data: { wide: true, back: '/analyses', heading: 'Alokace', named: 'Alokaci' } satisfies PageData,
        loadComponent: () => import('./pages/allocation/allocation').then((m) => m.Allocation),
      },
      {
        path: 'projection',
        title: 'Projekce · EvilStock',
        data: { wide: true, back: '/analyses', heading: 'Projekce' } satisfies PageData,
        loadComponent: () => import('./pages/projection/projection').then((m) => m.Projection),
      },
      {
        path: 'comparison',
        title: 'Srovnání · EvilStock',
        data: { wide: true, back: '/analyses', heading: 'Srovnání' } satisfies PageData,
        loadComponent: () => import('./pages/comparison/comparison').then((m) => m.Comparison),
      },
      {
        path: 'income',
        title: 'Příjmy · EvilStock',
        data: { wide: true, back: '/analyses', heading: 'Příjmy', named: 'Příjmy' } satisfies PageData,
        loadComponent: () => import('./pages/income/income').then((m) => m.Income),
      },
      {
        path: 'taxes',
        title: 'Daně · EvilStock',
        data: { wide: true, back: '/analyses', heading: 'Daně', named: 'Daně' } satisfies PageData,
        loadComponent: () => import('./pages/taxes/taxes').then((m) => m.Taxes),
      },
      {
        path: 'assets/:key',
        title: 'Aktivum · EvilStock',
        data: { wide: true, back: '/', heading: 'Aktivum', investment: true, named: 'aktivum' } satisfies PageData,
        loadComponent: () => import('./pages/asset/asset').then((m) => m.Asset),
      },
      {
        path: 'portfolios/:portfolioId',
        title: 'Portfolio · EvilStock',
        data: { wide: true, back: '/', heading: 'Portfolio', investment: true, named: 'portfolio' } satisfies PageData,
        loadComponent: () => import('./pages/detail/detail').then((m) => m.Detail),
      },
      {
        path: 'tags/:tagId',
        title: 'Štítek · EvilStock',
        data: { wide: true, back: '/', heading: 'Štítek', investment: true, named: 'štítek' } satisfies PageData,
        loadComponent: () => import('./pages/detail/detail').then((m) => m.Detail),
      },
      {
        path: 'data',
        redirectTo: 'import',
      },
      {
        path: 'import',
        title: 'Import · EvilStock',
        loadComponent: () => import('./pages/import/import').then((m) => m.Import),
      },
      {
        path: 'import/portu',
        title: 'Portu · EvilStock',
        data: { back: '/import', heading: 'Portu' } satisfies PageData,
        loadComponent: () => import('./pages/import/portu').then((m) => m.Portu),
      },
      {
        path: 'import/trading-212',
        title: 'Trading 212 · EvilStock',
        data: { back: '/import', heading: 'Trading 212' } satisfies PageData,
        loadComponent: () => import('./pages/import/trading212').then((m) => m.Trading212),
      },
      {
        path: 'import/revolut',
        title: 'Revolut · EvilStock',
        data: { back: '/import', heading: 'Revolut' } satisfies PageData,
        loadComponent: () => import('./pages/import/revolut').then((m) => m.Revolut),
      },
      {
        path: 'import/trezor',
        title: 'Trezor · EvilStock',
        data: { back: '/import', heading: 'Trezor' } satisfies PageData,
        loadComponent: () => import('./pages/import/trezor').then((m) => m.Trezor),
      },
      {
        path: 'import/employee-shares',
        title: 'Zaměstnanecké akcie · EvilStock',
        data: { back: '/import', heading: 'Zaměstnanecké akcie' } satisfies PageData,
        loadComponent: () => import('./pages/import/shares').then((m) => m.Shares),
      },
      {
        path: 'import/prices',
        title: 'Ceny a kurzy · EvilStock',
        data: { back: '/import', heading: 'Ceny a kurzy' } satisfies PageData,
        loadComponent: () => import('./pages/import/prices').then((m) => m.Prices),
      },
      {
        path: 'import/transfers',
        title: 'Přesuny · EvilStock',
        data: { back: '/import', heading: 'Přesuny' } satisfies PageData,
        loadComponent: () => import('./pages/import/transfers/transfers').then((m) => m.Transfers),
      },
      {
        path: 'settings',
        title: 'Nastavení · EvilStock',
        loadComponent: () => import('./pages/settings/settings').then((m) => m.Settings),
      },
      {
        path: 'settings/tags',
        title: 'Štítky · EvilStock',
        data: { back: '/settings', heading: 'Štítky' } satisfies PageData,
        loadComponent: () => import('./pages/settings/tags').then((m) => m.Tags),
      },
      {
        path: 'settings/connections',
        title: 'Připojení · EvilStock',
        data: { back: '/settings', heading: 'Připojení' } satisfies PageData,
        loadComponent: () => import('./pages/settings/connections').then((m) => m.Connections),
      },
      {
        path: 'settings/wallet-addresses',
        title: 'Adresy peněženky · EvilStock',
        data: { back: '/settings', heading: 'Adresy peněženky' } satisfies PageData,
        loadComponent: () => import('./pages/settings/address-settings').then((m) => m.AddressSettings),
      },
      {
        path: 'settings/projection',
        title: 'Předpoklady projekce · EvilStock',
        data: { back: '/settings', heading: 'Předpoklady projekce' } satisfies PageData,
        loadComponent: () => import('./pages/settings/projection-assumptions').then((m) => m.ProjectionAssumptions),
      },
      {
        path: 'settings/account',
        title: 'Účet · EvilStock',
        data: { back: '/settings', heading: 'Účet' } satisfies PageData,
        loadComponent: () => import('./pages/settings/account').then((m) => m.Account),
      },
      {
        path: '**',
        title: 'Stránka nenalezena · EvilStock',
        data: { notFound: true } satisfies PageData,
        loadComponent: () => import('./shell/not-found').then((m) => m.NotFound),
      },
    ],
  },
];
