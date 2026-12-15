import { Component } from '@angular/core';

/** A wide main column and a narrow side column, `[main]` and `[side]` content; on a narrow screen one below the other. */
@Component({
  selector: 'app-columns',
  template: `
    <div class="main"><ng-content select="[main]" /></div>
    <div class="side"><ng-content select="[side]" /></div>
  `,
  styleUrl: './columns.css',
})
export class Columns {}
