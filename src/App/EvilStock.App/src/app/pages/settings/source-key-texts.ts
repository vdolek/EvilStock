import { KeySource } from '../../api/generated/model';
import type { IconName } from '../../ui/icon/icons';

export interface SourceKeyTexts {
  name: string;
  icon: IconName;
  purpose: string;
  /** Where the key is created. */
  howTo: string;
  /** What a missing key stops. */
  withoutKey: string;
  /** What a delete stops; the downloaded data stays. */
  afterDelete: string;
}

export const sourceKeyTexts: Record<KeySource, SourceKeyTexts> = {
  [KeySource.Trading212]: {
    name: 'Trading 212',
    icon: 'chart-infographic',
    purpose: 'Stahování účtu Invest',
    howTo: 'Klíč vytvoříte v aplikaci Trading 212 v Nastavení → API. Stačí oprávnění ke čtení.',
    withoutKey: 'Bez klíče se účet Trading 212 nestahuje.',
    afterDelete: 'Stahování z Trading 212 se zastaví. Stažené transakce a portfolia zůstanou.',
  },
  [KeySource.NodeReal]: {
    name: 'NodeReal',
    icon: 'world',
    purpose: 'Čtení sítí Ethereum a BNB Smart Chain pro adresy Trezoru',
    howTo: 'Klíč vytvoříte na webu NodeReal v části API Keys. Stačí bezplatný tarif.',
    withoutKey: 'Bez klíče se adresy v sítích Ethereum a BNB Smart Chain nečtou. Ostatní sítě klíč nepotřebují.',
    afterDelete: 'Adresy v sítích Ethereum a BNB Smart Chain se přestanou číst. Stažené transakce zůstanou.',
  },
};
