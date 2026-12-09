import { Component } from '@angular/core';
import { listImportRunsResource } from '../../api/generated';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCount, formatDateTime } from '../../ui/format';
import { PageHeader } from '../../ui/page-header/page-header';
import { PortuUpload } from './portu-upload';
import { PriceSources } from './price-sources';
import { outcomeLabel, runNote, sourceLabel } from './run-labels';

@Component({
  selector: 'app-data',
  imports: [Alert, Badge, Button, Card, DataList, EmptyState, PageHeader, PortuUpload, PriceSources],
  templateUrl: './data.html',
  styleUrl: './data.css',
})
export class Data {
  protected readonly runs = listImportRunsResource();

  protected readonly outcomeLabel = outcomeLabel;
  protected readonly sourceLabel = sourceLabel;
  protected readonly runNote = runNote;
  protected readonly formatCount = formatCount;
  protected readonly formatDateTime = formatDateTime;
}
