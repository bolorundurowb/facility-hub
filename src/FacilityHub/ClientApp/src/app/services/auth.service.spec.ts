import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { AuthService } from './auth.service';
import { BASE_URL, provideTestHttp } from '../../testing/providers';

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;

  const future = () => new Date(Date.now() + 60_000).toISOString();
  const past = () => new Date(Date.now() - 60_000).toISOString();

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  describe('isLoggedIn', () => {
    it('is true with a token that has not expired', () => {
      service.persistAuth({ id: 'u1' }, 'token', future());

      expect(service.isLoggedIn()).toBe(true);
    });

    it('is false when the token has expired', () => {
      service.persistAuth({ id: 'u1' }, 'token', past());

      expect(service.isLoggedIn()).toBe(false);
    });

    it('is false without a token', () => {
      localStorage.setItem(service.expiryKey, future());

      expect(service.isLoggedIn()).toBe(false);
    });

    it('is false without an expiry', () => {
      localStorage.setItem(service.tokenKey, 'token');

      expect(service.isLoggedIn()).toBe(false);
    });
  });

  it('persistAuth stores the token, expiry and user', () => {
    const expires = future();

    service.persistAuth({ id: 'u1', firstName: 'Ada' }, 'token', expires);

    expect(service.getToken()).toBe('token');
    expect(localStorage.getItem(service.expiryKey)).toBe(expires);
    expect(service.getUser()).toEqual({ id: 'u1', firstName: 'Ada' });
  });

  it('logout removes the token, expiry and user', () => {
    service.persistAuth({ id: 'u1' }, 'token', future());

    service.logout();

    expect(localStorage.getItem(service.tokenKey)).toBeNull();
    expect(localStorage.getItem(service.expiryKey)).toBeNull();
    expect(localStorage.getItem(service.userKey)).toBeNull();
    expect(service.isLoggedIn()).toBe(false);
  });

  it('getUser returns an empty object when no user is stored', () => {
    expect(service.getUser()).toEqual({});
  });

  it.each([
    [ 'register', 'register' ],
    [ 'login', 'login' ],
    [ 'requestReset', 'request-password-reset' ],
    [ 'resetPassword', 'reset-password' ],
  ] as const)('%s posts the payload to api/auth/%s', async (method, path) => {
    const payload = { emailAddress: 'ada@example.com' };

    const promise = service[method](payload);
    const req = http.expectOne(`${BASE_URL}api/auth/${path}`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(payload);
    req.flush({ ok: true });

    await expect(promise).resolves.toEqual({ ok: true });
  });
});
