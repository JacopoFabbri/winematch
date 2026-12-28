import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CSRF_HEADER, CSRF_HEADER_VALUE, csrfInterceptor } from './csrf.interceptor';

describe('csrfInterceptor', () => {
  let http: HttpClient;
  let controller: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([csrfInterceptor])), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpClient);
    controller = TestBed.inject(HttpTestingController);
  });

  afterEach(() => controller.verify());

  it('adds the header to unsafe requests', () => {
    http.post('/api/v1/x', {}).subscribe();

    expect(controller.expectOne('/api/v1/x').request.headers.get(CSRF_HEADER)).toBe(CSRF_HEADER_VALUE);
  });

  it('leaves safe requests alone', () => {
    http.get('/api/v1/x').subscribe();

    expect(controller.expectOne('/api/v1/x').request.headers.has(CSRF_HEADER)).toBe(false);
  });
});
