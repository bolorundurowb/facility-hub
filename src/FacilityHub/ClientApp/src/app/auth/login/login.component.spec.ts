import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { LoginComponent } from './login.component';
import { AuthService } from '../../services';
import { provideTestHttp } from '../../../testing/providers';
import { button, click, text, typeInto } from '../../../testing/dom';

describe('LoginComponent', () => {
  let harness: RouterTestingHarness;
  let auth: AuthService;

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    auth = TestBed.inject(AuthService);

    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/auth/login', LoginComponent);
  });

  const signIn = async (emailAddress: string, password: string) => {
    await typeInto(harness.fixture, 'input[name="email-address"]', emailAddress);
    await typeInto(harness.fixture, 'input[name="password"]', password);
    await click(harness.fixture, 'button');
  };

  it.each([
    [ '', '', 'An email address is required' ],
    [ 'not-an-email', '', 'Email address is invalid' ],
    [ 'ada@example.com', '', 'A password is required' ],
  ])('shows a validation message for "%s" / "%s"', async (emailAddress, password, message) => {
    const login = vi.spyOn(auth, 'login');

    await signIn(emailAddress, password);

    expect(text(harness.fixture, '.fh-alert-danger')).toBe(message);
    expect(login).not.toHaveBeenCalled();
  });

  it('stores the session and opens the dashboard after signing in', async () => {
    const login = vi.spyOn(auth, 'login').mockResolvedValue({ token: 't', user: { id: 'u1' }, expiresAt: '2030-01-01T00:00:00Z' });
    const persist = vi.spyOn(auth, 'persistAuth');

    await signIn('ada@example.com', 'secret');

    expect(login).toHaveBeenCalledWith({ emailAddress: 'ada@example.com', password: 'secret' });
    expect(persist).toHaveBeenCalledWith({ id: 'u1' }, 't', '2030-01-01T00:00:00Z');
    expect(TestBed.inject(Router).url).toBe('/dashboard/home');
  });

  it('shows the API error when signing in fails', async () => {
    vi.spyOn(auth, 'login').mockRejectedValue('Invalid credentials');

    await signIn('ada@example.com', 'wrong');

    expect(text(harness.fixture, '.fh-alert-danger')).toBe('Invalid credentials');
    expect(TestBed.inject(Router).url).toBe('/auth/login');
  });

  it('disables the button while signing in', async () => {
    let fail!: (reason: string) => void;
    vi.spyOn(auth, 'login').mockReturnValue(new Promise((_, reject) => fail = reject));

    await signIn('ada@example.com', 'secret');
    expect(button(harness.fixture, 'button').disabled).toBe(true);

    fail('Invalid credentials');
    await harness.fixture.whenStable();
    harness.detectChanges();
    expect(button(harness.fixture, 'button').disabled).toBe(false);
  });
});
