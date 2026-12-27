import { TestBed } from '@angular/core/testing';
import { HTTP_INTERCEPTORS, HttpClient } from '@angular/common/http';
import { HttpTestingController } from '@angular/common/http/testing';
import { AuthInterceptor } from './auth.interceptor';
import { AuthService } from '../services';
import { BASE_URL, provideTestHttp } from '../../testing/providers';

describe('AuthInterceptor', () => {
  let client: HttpClient;
  let http: HttpTestingController;
  let auth: AuthService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        ...provideTestHttp(),
        { provide: HTTP_INTERCEPTORS, useClass: AuthInterceptor, multi: true },
      ]
    });
    client = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
  });

  afterEach(() => http.verify());

  const send = () => {
    client.get(`${BASE_URL}api/facilities`).subscribe();
    return http.expectOne(`${BASE_URL}api/facilities`);
  };

  it('adds the bearer token when logged in', () => {
    auth.persistAuth({ id: 'u1' }, 'abc123', new Date(Date.now() + 60_000).toISOString());

    const req = send();

    expect(req.request.headers.get('Authorization')).toBe('Bearer abc123');
    req.flush([]);
  });

  it('adds no header when logged out', () => {
    const req = send();

    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush([]);
  });

  it('adds no header when the token has expired', () => {
    auth.persistAuth({ id: 'u1' }, 'abc123', new Date(Date.now() - 60_000).toISOString());

    const req = send();

    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush([]);
  });
});
