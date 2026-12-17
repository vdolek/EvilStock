import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { TruncatedText } from './ui/tooltip/truncated-text';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  hostDirectives: [TruncatedText],
  template: '<router-outlet />',
})
export class App {}
