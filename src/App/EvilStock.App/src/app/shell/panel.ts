import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { Session } from '../auth/session';
import { SignOut } from '../auth/sign-out';
import { Badge } from '../ui/badge/badge';
import { Button } from '../ui/button/button';
import { Help } from '../ui/help/help';
import { Icon } from '../ui/icon/icon';
import { PrivateMode } from '../ui/private/private-mode';
import { PrivacyChoice, privacyChoices } from '../ui/private/privacy-choice';
import { SourceState, stateLabels } from '../investments/source-state';
import { SourceStatuses, unpairedLabel } from '../investments/source-statuses';
import { InvestmentLinks, pageActive } from '../investments/investment-links';
import { AppVersion } from './app-version';
import { analysisPages, importPages, settingsPages, transfersPage } from './navigation';
import { RunningEnvironment } from './running-environment';

/** The desktop side panel: logo, navigation, the private mode, the signed-in user and the sign-out. */
@Component({
  selector: 'app-panel',
  imports: [AppVersion, Badge, Button, Help, Icon, PrivacyChoice, RouterLink, RouterLinkActive],
  templateUrl: './panel.html',
  styleUrl: './panel.css',
})
export class Panel {
  protected readonly session = inject(Session);
  protected readonly signOut = inject(SignOut);
  protected readonly privateMode = inject(PrivateMode);
  protected readonly privacy = computed(() => privacyChoices[this.privateMode.mode()]);

  protected readonly environment = inject(RunningEnvironment);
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

  protected readonly unpairedLabel = unpairedLabel;
}
