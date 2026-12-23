import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Health } from './health';

describe('Local health', () => {
  for (const [code, expected] of [
    [200, 'All services are ready'],
    [503, 'Unavailable'],
    [500, 'Unknown'],
  ] as const) {
    it('renders status ' + code, () => {
      TestBed.configureTestingModule({
        providers: [provideHttpClient(), provideHttpClientTesting()],
      });
      const fixture = TestBed.createComponent(Health);
      const http = TestBed.inject(HttpTestingController);
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Checking services');
      http
        .expectOne('http://localhost:5080/health/ready')
        .flush(
          { ready: code === 200, sql: true, n8n: code === 200, qdrant: true },
          { status: code, statusText: 'Test' },
        );
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain(expected);
      expect(fixture.nativeElement.querySelector('button').disabled).toBe(false);
      http.verify();
    });
  }
});
