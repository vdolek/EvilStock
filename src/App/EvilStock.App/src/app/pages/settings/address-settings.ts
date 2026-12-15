import { Component } from '@angular/core';
import { PageHeader } from '../../ui/page-header/page-header';
import { settingsCrumbs } from './crumbs';
import { WalletAddresses } from './wallet-addresses';

@Component({
  selector: 'app-address-settings',
  imports: [PageHeader, WalletAddresses],
  template: `
    <app-page-header
      heading="Adresy peněženky"
      icon="wallet"
      subtitle="Veřejné adresy, ze kterých se stahují transakce Trezoru"
      [crumbs]="crumbs"
    />
    <app-wallet-addresses />
  `,
  styleUrl: '../page.css',
})
export class AddressSettings {
  protected readonly crumbs = settingsCrumbs;
}
