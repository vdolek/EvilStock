import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ErrorDialog } from './errors/error-dialog';
import { TruncatedText } from './ui/tooltip/truncated-text';

@Component({
  selector: 'app-root',
  imports: [ErrorDialog, RouterOutlet],
  hostDirectives: [TruncatedText],
  template: '<router-outlet /><app-error-dialog />',
})
export class App {}
