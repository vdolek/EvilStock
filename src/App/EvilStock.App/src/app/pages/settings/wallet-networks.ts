import { WalletNetwork } from '../../api/generated/model';

export interface NetworkText {
  name: string;
  coin: string;
  placeholder: string;
}

export const networkTexts: Record<WalletNetwork, NetworkText> = {
  [WalletNetwork.Bitcoin]: { name: 'Bitcoin', coin: 'BTC', placeholder: 'zpub…' },
  [WalletNetwork.Ethereum]: { name: 'Ethereum', coin: 'ETH', placeholder: '0x…' },
  [WalletNetwork.BnbSmartChain]: { name: 'BNB Smart Chain', coin: 'BNB', placeholder: '0x…' },
  [WalletNetwork.Solana]: { name: 'Solana', coin: 'SOL', placeholder: '' },
  [WalletNetwork.Xrp]: { name: 'XRP', coin: 'XRP', placeholder: 'r…' },
};

/** A long address as its start and end, as wallets show it; none is a key the deployment cannot decrypt. */
export function shortAddress(address: string | null): string {
  if (address === null) {
    return 'nečitelný klíč';
  }

  return address.length > 20 ? `${address.slice(0, 10)}…${address.slice(-6)}` : address;
}
