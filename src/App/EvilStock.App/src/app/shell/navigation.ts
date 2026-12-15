import type { LinkListItem } from '../ui/link-list/link-list';

/** The pages of the import, in the order of the panel. */
export const importPages: readonly LinkListItem[] = [
  { link: '/import/portu', icon: 'building-bank', label: 'Portu', description: 'Soubor · export transakcí' },
  {
    link: '/import/trading-212',
    icon: 'chart-candle',
    label: 'Trading 212',
    description: 'Automaticky · stažení účtu',
  },
  { link: '/import/revolut', icon: 'credit-card', label: 'Revolut', description: 'Soubor · výpis kryptoměn' },
  {
    link: '/import/trezor',
    icon: 'shield-lock',
    label: 'Trezor',
    description: 'Automaticky z adres · soubory Trezor Suite a AnyCoin',
  },
  {
    link: '/import/employee-shares',
    icon: 'briefcase',
    label: 'Zaměstnanecké akcie',
    description: 'Ruční zápis',
  },
  { link: '/import/prices', icon: 'coins', label: 'Ceny a kurzy', description: 'Automaticky · ČNB a Yahoo Finance' },
];

/** The pages of the settings, in the order of the panel. */
export const settingsPages: readonly LinkListItem[] = [
  { link: '/settings/tags', icon: 'tags', label: 'Štítky', description: 'Skupiny portfolií pro Přehled' },
  {
    link: '/settings/wallet-addresses',
    icon: 'wallet',
    label: 'Adresy peněženky',
    description: 'Veřejné adresy, ze kterých se stahuje Trezor',
  },
  { link: '/settings/account', icon: 'user-circle', label: 'Účet', description: 'Přihlášení a heslo' },
];

/** Route data of a page. */
export interface PageData {
  /** The page above a subpage, where the mobile top bar's back arrow leads. */
  back?: string;
  /** The title of the mobile top bar of a subpage. */
  heading?: string;
  /** The content takes the wide limit of the overview. */
  wide?: boolean;
}
