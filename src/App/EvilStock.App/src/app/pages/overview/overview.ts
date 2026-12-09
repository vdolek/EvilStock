import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { PageHeader } from '../../ui/page-header/page-header';

@Component({
  selector: 'app-overview',
  imports: [Button, Card, EmptyState, PageHeader, RouterLink],
  templateUrl: './overview.html',
  styleUrl: './overview.css',
})
export class Overview {}
