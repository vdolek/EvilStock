import type { TaxFilingItem, TaxWarningItem } from '../../api/generated/model';
import { TaxFilingLine, TaxReportWarningKind, TaxRewardKind, TaxSaleStatus } from '../../api/generated/model';
import type { BadgeTone } from '../../ui/badge/badge';
import type { IconName } from '../../ui/icon/icons';
import type { AlertTone } from '../../ui/alert/alert';
import { formatDay, plural } from '../../ui/format';

/** What a row of the return holds. */
export const filingTexts: Record<TaxFilingLine, string> = {
  SharesIncome: 'Příjem z přidělení zaměstnaneckých akcií, přičíst k příjmům podle § 7',
  SecuritiesIncome: 'Úplatný převod cenných papírů: příjmy',
  SecuritiesExpenses: 'Úplatný převod cenných papírů: výdaje',
  SecuritiesDifference: 'Úplatný převod cenných papírů: rozdíl',
  CryptoIncome: 'Úplatný převod kryptoaktiv: příjmy',
  CryptoExpenses: 'Úplatný převod kryptoaktiv: výdaje',
  CryptoDifference: 'Úplatný převod kryptoaktiv: rozdíl',
  StakingIncome: 'Odměny ze stakingu kryptoaktiv: příjmy',
  StakingExpenses: 'Odměny ze stakingu kryptoaktiv: výdaje',
  StakingDifference: 'Odměny ze stakingu kryptoaktiv: rozdíl',
  GiftIncome: 'Bezúplatné odměny kryptoaktiv: příjmy',
  GiftExpenses: 'Bezúplatné odměny kryptoaktiv: výdaje',
  GiftDifference: 'Bezúplatné odměny kryptoaktiv: rozdíl',
  OtherIncome: 'Příjmy podle § 10 celkem',
  OtherExpenses: 'Výdaje podle § 10 celkem',
  OtherBase: 'Dílčí základ daně podle § 10 (přenést na ř. 40)',
  ForeignIncome: 'Dividendy a úroky ze zahraničí',
  ForeignBase: 'Samostatný základ daně ze zahraničí',
  SeparateBase: 'Samostatný základ daně zaokrouhlený na celá sta Kč dolů',
  SeparateTax: 'Daň 15 % ze samostatného základu',
  CreditIncome: 'Příjmy ze zahraničí, u kterých se daň započítává',
  TaxPaidAbroad: 'Daň zaplacená v zahraničí',
  Credit: 'Započtená daň zaplacená v zahraničí',
  TaxAfterCredit: 'Daň ze samostatného základu po zápočtu (přenést na ř. 74a)',
};

/** A kind of crypto rewards: its name, its kind of § 10 income and whose rewards its limit adds up. */
export const rewardTexts: Record<TaxRewardKind, { name: string; kind: string; scope: string }> = {
  [TaxRewardKind.Staking]: {
    name: 'Staking',
    kind: '§ 10 odst. 1 písm. r · druh F',
    scope: 'limit je společný s dalšími příjmy téhož druhu, ty připočtěte',
  },
  [TaxRewardKind.Gift]: {
    name: 'Bezúplatná odměna',
    kind: '§ 10 odst. 1 písm. n · druh G',
    scope: 'limit od téhož poskytovatele',
  },
};

/** Where the row goes: `Příloha 2 · ř. 207`, or a kind of the § 10 table: `Příloha 2 · tabulka, druh D`. */
export function filingPlace(row: TaxFilingItem): string {
  return /^\d/.test(row.row)
    ? `Příloha ${String(row.attachment)} · ř. ${row.row}`
    : `Příloha ${String(row.attachment)} · tabulka, druh ${row.row}${row.code ? `, kód ${row.code}` : ''}`;
}

/** The warnings of one kind: what they mean, the transactions they concern and where to fix them. */
export interface WarningGroup {
  kind: TaxReportWarningKind;
  tone: AlertTone;
  text: string;
  items: string[];
  link?: { label: string; path: string; queryParams?: Record<string, number> };
}

const shownItems = 3;

const warningTexts: Record<TaxReportWarningKind, { tone: AlertTone; text: string; link?: WarningGroup['link'] }> = {
  UnpairedInflow: {
    tone: 'warning',
    text: 'Nespárovaný příchod kryptoaktiva: u kusů není známý den ani cena nabytí, prodej z nich se počítá s nulovou nabývací cenou.',
    link: { label: 'Spárovat v Přesunech', path: '/import/transfers' },
  },
  UnpairedOutflow: {
    tone: 'warning',
    text: 'Nespárovaný odchod kryptoaktiva se bere jako odchod bez příjmu. Šlo-li o platbu, je to prodej.',
    link: { label: 'Spárovat v Přesunech', path: '/import/transfers' },
  },
  MissingPrice: { tone: 'warning', text: 'Chybí cena dne, hodnota se počítá jako nula.' },
  MissingLots: {
    tone: 'warning',
    text: 'Prodej má víc kusů, než bylo nakoupeno. Chybějící kusy mají nulovou nabývací cenu.',
  },
  MissingRate: { tone: 'warning', text: 'Chybí kurz ČNB, částky v měně se počítají jako nula.' },
  MissingGross: { tone: 'warning', text: 'Dividenda nemá hrubou částku, sražená daň se počítá jako nula.' },
  UnknownCountry: {
    tone: 'info',
    text: 'U dividendy nejde z ISIN určit zemi zdroje (chybí, nebo je mezinárodní XS, EU či QS). U ADR je zemí zdroje stát emitenta.',
  },
  ExcessWithholding: {
    tone: 'info',
    text: 'Sraženo víc, než dovoluje smlouva se zemí zdroje. Do přiznání jde nejvýš smluvní sazba, rozdíl lze nárokovat jen v zahraničí.',
  },
  IncomeWithoutCash: { tone: 'warning', text: 'Dividenda nemá připsanou hotovost a do přiznání nejde.' },
  ProvisionalRate: {
    tone: 'info',
    text: 'Jednotný kurz je předběžný, dokud ČNB nevyhlásí kurz posledního dne prosince.',
  },
  UnknownStablecoin: {
    tone: 'warning',
    text: 'Kryptoaktivum vypadá jako stablecoin, ale není v seznamu elektronických peněžních tokenů. Počítá se jako ostatní kryptoaktiva.',
  },
  MissingShareRate: {
    tone: 'warning',
    text: 'Účet zaměstnaneckých akcií nemá nastavené zdanění roku: příjem z přidělení je vidět, daň se neodhadne.',
    link: { label: 'Nastavit zdanění', path: '/import/employee-shares' },
  },
  ExemptNotice: {
    tone: 'warning',
    text: 'Osvobozený příjem nad 5 mil. Kč oznamte do lhůty pro přiznání (§ 38v).',
  },
  UnchosenGrantRate: {
    tone: 'info',
    text: 'U roku přidělení akcií není zvolený kurz. Nabývací cena se počítá výhodnějším kurzem toho roku.',
  },
  UnverifiedTreatyRate: {
    tone: 'info',
    text: 'Strop zápočtu podle smlouvy se zemí zdroje není ověřený, počítá se 15 %.',
  },
  ExemptStablecoin: {
    tone: 'info',
    text: 'Stablecoin držený přes 3 roky je osvobozený podle § 4 odst. 1 písm. zk). Finanční správa se k tomu zatím nevyjádřila.',
  },
  UnknownForm: {
    tone: 'info',
    text: 'Tiskopis přiznání za tento rok není ověřený, řádky platí podle posledního známého.',
  },
};

const countryNames = new Intl.DisplayNames('cs', { type: 'region' });

/** The source country of a treaty warning, with its rate where it is verified: `Nizozemsko 10 %`. */
function countryItem({ country, treatyRate }: TaxWarningItem): string | undefined {
  if (!country) return undefined;
  const name = countryNames.of(country) ?? country;
  return treatyRate == null ? name : `${name} ${String(treatyRate)}\u00a0%`;
}

/** What a warning concerns: `BTC · Trezor · 4. 6. 2026`. */
function warningItem(warning: TaxWarningItem): string {
  const grantYear = warning.year ? `přidělení ${String(warning.year)}` : undefined;
  const day = warning.day ? formatDay(warning.day) : undefined;
  return [warning.symbol, warning.accountName, grantYear, countryItem(warning), day].filter((part) => part).join(' · ');
}

/** The way to the oldest allocation year that waits for its rate; no link for other warnings. */
function grantYearLink(warnings: readonly TaxWarningItem[]): Pick<WarningGroup, 'link'> {
  const years = warnings.map((warning) => warning.year).filter((year) => typeof year === 'number');
  return years.length
    ? { link: { label: 'Zvolit kurz', path: '/taxes', queryParams: { year: Math.min(...years) } } }
    : {};
}

/** The warnings grouped by kind in the order they came, each with at most three items and a count of the rest. */
export function warningGroups(warnings: readonly TaxWarningItem[]): WarningGroup[] {
  const groups = new Map<TaxReportWarningKind, TaxWarningItem[]>();
  for (const warning of warnings) groups.set(warning.kind, [...(groups.get(warning.kind) ?? []), warning]);
  return [...groups].map(([kind, list]) => {
    const items = [...new Set(list.map(warningItem).filter((item) => item))];
    const rest = items.length - shownItems;
    return {
      kind,
      ...warningTexts[kind],
      ...grantYearLink(list),
      items:
        rest > 0
          ? [...items.slice(0, shownItems), `a ${String(rest)} ${plural(rest, 'další', 'další', 'dalších')}`]
          : items,
    };
  });
}

/** How a sale or a lot is taxed, as a badge. */
export const statusBadges: Record<TaxSaleStatus, { label: string; tone: BadgeTone; icon: IconName }> = {
  ExemptLimit: { label: 'Osvobozeno · limit', tone: 'success', icon: 'shield-check' },
  ExemptTest: { label: 'Osvobozeno · 3 roky', tone: 'success', icon: 'shield-check' },
  PartlyExempt: { label: 'Částečně osvobozeno', tone: 'info', icon: 'shield' },
  Taxable: { label: 'Zdanitelné', tone: 'warning', icon: 'receipt-tax' },
  LossOffset: { label: 'Ztráta · započtena', tone: 'error', icon: 'trending-down' },
};

const monthDays = 365.25 / 12;

/** A holding in whole years and months, with no-break spaces: `4 r 1 m`, `0 r 8 m`. */
export function formatHeld(days: number): string {
  const months = Math.floor(days / monthDays);
  return `${String(Math.floor(months / 12))}\u00a0r\u00a0${String(months % 12)}\u00a0m`;
}

/** The holding of a sale's lots: one, or the shortest to the longest: `1 r 10 m – 4 r 1 m`. */
export function formatHeldRange(shortest: number, longest: number): string {
  const from = formatHeld(shortest);
  const to = formatHeld(longest);
  return from === to ? from : `${from} – ${to}`;
}
