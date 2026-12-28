import { TestBed } from '@angular/core/testing';
import { HTTP_INTERCEPTORS, HttpClient } from '@angular/common/http';
import { HttpTestingController } from '@angular/common/http/testing';
import { ErrorInterceptor } from './error.interceptor';
import { AuthService, NotificationService } from '../services';
import { asPromise } from '../utils';
import { BASE_URL, provideTestHttp } from '../../testing/providers';

describe('ErrorInterceptor', () => {
  const url = `${BASE_URL}api/issues`;
  let client: HttpClient;
  let http: HttpTestingController;
  let auth: AuthService;
  let notifications: NotificationService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        ...provideTestHttp(),
        { provide: HTTP_INTERCEPTORS, useClass: ErrorInterceptor, multi: true },
      ]
    });
    client = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
    notifications = TestBed.inject(NotificationService);
  });

  afterEach(() => http.verify());

  const fail = (body: { message: string } | null, status: number, statusText: string) => {
    const promise = asPromise(client.get(url));
    http.expectOne(url).flush(body, { status, statusText });
    return promise;
  };

  it('logs the user out on a 401', async () => {
    const logout = vi.spyOn(auth, 'logout');

    await expect(fail({ message: 'Unauthorised' }, 401, 'Unauthorized')).rejects.toBe('Unauthorised');

    expect(logout).toHaveBeenCalledOnce();
  });

  it('shows an error notification for a server error', async () => {
    const showError = vi.spyOn(notifications, 'showError');

    await expect(fail({ message: 'Something broke' }, 500, 'Internal Server Error')).rejects.toBe('Something broke');

    expect(showError).toHaveBeenCalledWith('Something broke', 'Internal Server Error');
  });

  it('passes a validation message to the caller without a notification', async () => {
    const showError = vi.spyOn(notifications, 'showError');
    const logout = vi.spyOn(auth, 'logout');

    await expect(fail({ message: 'Name is required' }, 412, 'Precondition Failed')).rejects.toBe('Name is required');

    expect(showError).not.toHaveBeenCalled();
    expect(logout).not.toHaveBeenCalled();
  });

  it('falls back to the HTTP error message when the body has none', async () => {
    await expect(fail(null, 400, 'Bad Request')).rejects.toBe(`Http failure response for ${url}: 400 Bad Request`);
  });
});
