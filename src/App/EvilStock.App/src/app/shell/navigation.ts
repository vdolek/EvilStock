import { ImportPage } from '../api/generated/model';
import type { LinkListItem } from '../ui/link-list/link-list';

/** A page of the import with its source. */
export interface ImportPageLink extends LinkListItem {
  page: ImportPage;
}

/** The pages of the import, in the order of the panel. */
export const importPages: readonly ImportPageLink[] = [
  {
    page: ImportPage.Portu,
    link: '/import/portu',
    icon: 'building-bank',
    label: 'Portu',
    description: 'Soubor · export transakcí',
  },
  {
    page: ImportPage.Trading212,
    link: '/import/trading-212',
    icon: 'chart-infographic',
    label: 'Trading 212',
    description: 'Automaticky · stažení účtu',
  },
  {
    page: ImportPage.Revolut,
    link: '/import/revolut',
    icon: 'credit-card',
    label: 'Revolut',
    description: 'Soubor · výpis kryptoměn',
  },
  {
    page: ImportPage.Trezor,
    link: '/import/trezor',
    icon: 'shield-lock',
    label: 'Trezor',
    description: 'Automaticky z adres · soubory AnyCoin a Trezor Suite',
  },
  {
    page: ImportPage.EmployeeShares,
    link: '/import/employee-shares',
    icon: 'briefcase',
    label: 'Zaměstnanecké akcie',
    description: 'Ruční zápis',
  },
  {
    page: ImportPage.Prices,
    link: '/import/prices',
    icon: 'report-money',
    label: 'Ceny a kurzy',
    description: 'Automaticky · ČNB, ČSÚ a Yahoo Finance',
  },
];

/** The transfers between the portfolios, last of the import. */
export const transfersPage: LinkListItem = {
  link: '/import/transfers',
  icon: 'arrows-exchange',
  label: 'Přesuny',
  description: 'Nespárované, potvrzené ručně a spárované automaticky',
};

/** An analysis with its definition. */
export interface AnalysisPageLink extends LinkListItem {
  description: string;
}

/** The analyses of the selection, in the order of the panel. */
export const analysisPages: readonly AnalysisPageLink[] = [
  {
    link: '/allocation',
    icon: 'chart-donut',
    label: 'Alokace',
    description: 'Jak se hodnota dělí podle druhu, měny, platformy, účtu, štítku, portfolia nebo aktiva',
  },
  {
    link: '/projection',
    icon: 'trending-up',
    label: 'Projekce',
    description: 'Odhad hodnoty do budoucna ve třech scénářích',
  },
  {
    link: '/comparison',
    icon: 'scale',
    label: 'Srovnání',
    description: 'Výnos výběru proti indexům, Bitcoinu, inflaci a spořicímu účtu',
  },
  {
    link: '/income',
    icon: 'coins',
    label: 'Příjmy',
    description: 'Dividendy, úroky a staking po měsících s odhadem na rok',
  },
  {
    link: '/taxes',
    icon: 'receipt-tax',
    label: 'Daně',
    description: 'Podklad k přiznání: prodeje, dividendy ze zahraničí a zaměstnanecké akcie',
  },
];

/** The definition of the analysis at `link`. */
export function analysisDefinition(link: string): string {
  return analysisPages.find((page) => page.link === link)?.description ?? '';
}

/** The pages of the settings, in the order of the panel. */
export const settingsPages: readonly LinkListItem[] = [
  { link: '/settings/tags', icon: 'tags', label: 'Štítky', description: 'Skupiny portfolií pro výběr' },
  {
    link: '/settings/connections',
    icon: 'plug-connected',
    label: 'Připojení',
    description: 'Klíče Trading 212 a NodeReal',
  },
  {
    link: '/settings/wallet-addresses',
    icon: 'wallet',
    label: 'Adresy peněženky',
    description: 'Veřejné adresy, ze kterých se stahuje Trezor',
  },
  {
    link: '/settings/projection',
    icon: 'trending-up',
    label: 'Předpoklady projekce',
    description: 'Předpoklady výnosu a volatility druhů aktiv',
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
  /** An investment detail: its back arrow leads to the page the user came from, with its selection and period. */
  investment?: boolean;
  /** The page's name after „Zpět na“ on the back arrow of a detail opened from it. */
  named?: string;
  /** The page of an unknown address. */
  notFound?: boolean;
}
