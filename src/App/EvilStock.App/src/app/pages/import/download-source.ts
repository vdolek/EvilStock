import type { HttpResourceRef } from '@angular/common/http';
import type { Observable } from 'rxjs';
import type { ImportRunItem } from '../../api/generated/model';

/** What a download card shows of its download's state. */
export interface DownloadState {
  running: boolean;
  lastRun?: ImportRunItem | null;
  nextDownload?: string | null;
}

/** The download a download card reads and asks for; the component around the card provides it. */
export abstract class DownloadSource {
  abstract readonly state: HttpResourceRef<DownloadState | undefined>;

  /** Whether the download has what it needs to run. */
  abstract ready(state: DownloadState): boolean;

  /** Asks for a download; a 409 says the download lacks what it needs. */
  abstract request(): Observable<unknown>;
}
