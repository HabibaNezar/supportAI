import { Component, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';

interface HealthResponse {
  ready: boolean;
  sql: boolean;
  n8n: boolean;
  qdrant: boolean;
}

@Component({
  selector: 'app-health',
  templateUrl: './health.html',
  styleUrl: './health.scss',
})
export class Health {
  private readonly http = inject(HttpClient);
  readonly services = [
    { key: 'sql', name: 'SQL Server', role: 'Development database' },
    { key: 'n8n', name: 'n8n', role: 'Workflow engine' },
    { key: 'qdrant', name: 'Qdrant', role: 'Knowledge index' },
  ] as const;
  readonly health = signal<HealthResponse | null>(null);
  readonly loading = signal(false);

  constructor() { this.refresh(); }

  refresh() {
    if (this.loading()) return;
    this.loading.set(true);
    this.health.set(null);
    this.http.get<HealthResponse>('http://localhost:5080/health/ready', { timeout: 8000 })
      .subscribe({
        next: result => this.finish(result),
        error: (e: HttpErrorResponse) => this.finish(e.status === 503 ? e.error : null),
      });
  }

  private finish(result: HealthResponse | null) {
    if (result && typeof result.ready === 'boolean' &&
        this.services.every(s => typeof result[s.key] === 'boolean') &&
        result.ready === this.services.every(s => result[s.key])) {
      this.health.set(result);
    }
    this.loading.set(false);
  }
}

