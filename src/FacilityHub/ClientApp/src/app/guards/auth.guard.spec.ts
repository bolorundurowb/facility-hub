import { TestBed } from '@angular/core/testing';
import { AuthGuard } from './auth.guard';
import { AuthService } from '../services';
import { provideTestHttp } from '../../testing/providers';

describe('AuthGuard', () => {
  let guard: AuthGuard;
  let auth: AuthService;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    guard = TestBed.inject(AuthGuard);
    auth = TestBed.inject(AuthService);
  });

  it('allows a logged-in user', () => {
    auth.persistAuth({ id: 'u1' }, 'token', new Date(Date.now() + 60_000).toISOString());

    expect(guard.canActivate()).toBe(true);
  });

  it('blocks a logged-out user', () => {
    expect(guard.canActivate()).toBe(false);
  });
});
