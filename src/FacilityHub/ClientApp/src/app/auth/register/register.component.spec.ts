import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { RegisterComponent } from './register.component';
import { AuthService } from '../../services';
import { provideTestHttp } from '../../../testing/providers';
import { click, text, typeInto } from '../../../testing/dom';

describe('RegisterComponent', () => {
  const valid = {
    firstName: 'Ada',
    lastName: 'Lovelace',
    emailAddress: 'ada@example.com',
    password: 'Secret1!',
    confirmPassword: 'Secret1!',
  };
  let harness: RouterTestingHarness;
  let auth: AuthService;

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    auth = TestBed.inject(AuthService);

    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/auth/register', RegisterComponent);
  });

  const submit = async (form: typeof valid) => {
    await typeInto(harness.fixture, 'input[name="first-name"]', form.firstName);
    await typeInto(harness.fixture, 'input[name="last-name"]', form.lastName);
    await typeInto(harness.fixture, 'input[name="email-address"]', form.emailAddress);
    await typeInto(harness.fixture, 'input[name="password"]', form.password);
    await typeInto(harness.fixture, 'input[name="confirm-password"]', form.confirmPassword);
    await click(harness.fixture, 'button');
  };

  it.each([
    [ { ...valid, emailAddress: '' }, 'An email address is required' ],
    [ { ...valid, emailAddress: 'ada@' }, 'Email address is invalid' ],
    [ { ...valid, password: '' }, 'A password is required' ],
    [ { ...valid, confirmPassword: '' }, 'A password confirmation is required' ],
    [ { ...valid, password: 'weakpass', confirmPassword: 'weakpass' }, 'Use at least 8 characters, including a capital letter, a number and a special character.' ],
    [ { ...valid, confirmPassword: 'Secret2!' }, 'Password and confirmation do not match' ],
  ])('shows a validation message for %o', async (form, message) => {
    const register = vi.spyOn(auth, 'register');

    await submit(form);

    expect(text(harness.fixture, '.fh-alert-danger')).toBe(message);
    expect(register).not.toHaveBeenCalled();
  });

  it('ticks off each password rule as the user types', async () => {
    const met = () => Array.from(harness.fixture.nativeElement.querySelectorAll('.rules li.is-met') as NodeListOf<HTMLElement>)
      .map(li => li.textContent?.replace(/:.*$/, '').trim());

    expect(met()).toEqual([]);

    await typeInto(harness.fixture, 'input[name="password"]', 'secret1');
    expect(met()).toEqual([ 'A number' ]);

    await typeInto(harness.fixture, 'input[name="password"]', 'Secret1!');
    expect(met()).toEqual([ 'At least 8 characters', 'A capital letter', 'A number', 'A special character' ]);
  });

  it('stores the session and opens the dashboard after registering', async () => {
    const register = vi.spyOn(auth, 'register').mockResolvedValue({ token: 't', user: { id: 'u1' }, expiresAt: 'later' });
    const persist = vi.spyOn(auth, 'persistAuth');

    await submit(valid);

    expect(register).toHaveBeenCalledWith(valid);
    expect(persist).toHaveBeenCalledWith({ id: 'u1' }, 't', 'later');
    expect(TestBed.inject(Router).url).toBe('/dashboard/home');
  });

  it('shows the API error when registering fails', async () => {
    vi.spyOn(auth, 'register').mockRejectedValue('Email address already in use');

    await submit(valid);

    expect(text(harness.fixture, '.fh-alert-danger')).toBe('Email address already in use');
  });
});
