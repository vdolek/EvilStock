import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { Session } from '../auth/session';
import { SignOut } from '../auth/sign-out';
import { Button } from '../ui/button/button';
import { Icon } from '../ui/icon/icon';
import { PrivateMode } from '../ui/private/private-mode';
import { PrivacyChoice, privacyChoices } from '../ui/private/privacy-choice';
import { formatCount, plural } from '../ui/format';
import { SourceState, stateLabels } from '../pages/import/source-state';
import { SourceStatuses } from '../pages/import/source-statuses';
import { InvestmentLinks, pageActive } from '../investments/investment-links';
import { analysisPages, importPages, settingsPages, transfersPage } from './navigation';

/** The desktop side panel: logo, navigation, the private mode, the signed-in user and the sign-out. */
@Component({
  selector: 'app-panel',
  imports: [Button, Icon, PrivacyChoice, RouterLink, RouterLinkActive],
  templateUrl: './panel.html',
  styleUrl: './panel.css',
})
export class Panel {
  protected readonly session = inject(Session);
  protected readonly signOut = inject(SignOut);
  protected readonly privateMode = inject(PrivateMode);
  protected readonly privacy = computed(() => privacyChoices[this.privateMode.mode()]);

  protected readonly statuses = inject(SourceStatuses);
  protected readonly stateLabels = stateLabels;
  /** The states the panel marks with a dot. */
  protected readonly dotStates = new Set<SourceState>(['ok', 'warning', 'stale', 'failed']);

  protected readonly links = inject(InvestmentLinks);
  protected readonly pageActive = pageActive;
  protected readonly analysisPages = analysisPages;
  protected readonly importPages = importPages;
  protected readonly settingsPages = settingsPages;
  protected readonly transfersPage = transfersPage;

  protected unpairedLabel(count: number): string {
    return `${formatCount(count)} ${plural(count, 'nespárovaný', 'nespárované', 'nespárovaných')}`;
  }
}
