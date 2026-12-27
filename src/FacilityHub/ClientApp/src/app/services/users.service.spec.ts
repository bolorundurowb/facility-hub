import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { UsersService } from './users.service';
import { BASE_URL, provideTestHttp } from '../../testing/providers';

describe('UsersService', () => {
  const api = `${BASE_URL}api/users/current`;
  let service: UsersService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    service = TestBed.inject(UsersService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('getProfile gets the current user', async () => {
    const promise = service.getProfile();
    const req = http.expectOne(api);
    expect(req.request.method).toBe('GET');
    req.flush({ id: 'u1' });

    await expect(promise).resolves.toEqual({ id: 'u1' });
  });

  it('updateProfile puts the user', async () => {
    const user = { firstName: 'Ada', lastName: 'Lovelace' };

    const promise = service.updateProfile(user);
    const req = http.expectOne(api);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual(user);
    req.flush(user);

    await expect(promise).resolves.toEqual(user);
  });

  it('updatePassword puts the payload to the password endpoint', async () => {
    const payload = { currentPassword: 'Old1!pass', password: 'New1!pass', confirmPassword: 'New1!pass' };

    const promise = service.updatePassword(payload);
    const req = http.expectOne(`${api}/password`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual(payload);
    req.flush({ message: 'Updated' });

    await expect(promise).resolves.toEqual({ message: 'Updated' });
  });
});
