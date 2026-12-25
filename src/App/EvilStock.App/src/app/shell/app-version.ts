import { Component, computed, signal } from '@angular/core';
import { getVersionResource } from '../api/generated/version/version.resource';
import { Button } from '../ui/button/button';
import { Dialog } from '../ui/dialog/dialog';
import { formatDateTime } from '../ui/format';

/** The version of the application; a press opens the commit and the dates of its build. */
@Component({
  selector: 'app-version',
  imports: [Button, Dialog],
  templateUrl: './app-version.html',
  styleUrl: './app-version.css',
})
export class AppVersion {
  private readonly resource = getVersionResource();

  protected readonly build = computed(() => (this.resource.hasValue() ? this.resource.value() : undefined));
  protected readonly open = signal(false);
  protected readonly formatDateTime = formatDateTime;
}
