import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { EmptyState } from '../../ui/empty-state/empty-state';
import type { IconName } from '../../ui/icon/icons';

/** The card of a page while there is no transaction, with the way to the Import. */
@Component({
  selector: 'app-no-transactions',
  imports: [Button, Card, EmptyState, RouterLink],
  template: `
    <app-card>
      <app-empty-state [icon]="icon()" text="Zatím tu nejsou žádné transakce. Nahrajte nebo stáhněte data v Importu.">
        <a appButton variant="primary" icon="database-import" routerLink="/import">Otevřít Import</a>
      </app-empty-state>
    </app-card>
  `,
})
export class NoTransactions {
  readonly icon = input.required<IconName>();
}
