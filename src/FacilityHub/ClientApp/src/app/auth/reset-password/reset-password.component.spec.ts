import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { ResetPasswordComponent } from './reset-password.component';
import { AuthService, NotificationService } from '../../services';
import { provideTestHttp } from '../../../testing/providers';
import { click, text, typeInto } from '../../../testing/dom';

describe('ResetPasswordComponent', () => {
  const resetLink = '/auth/reset-password?user-ref=user-123&reset-code=RC7Q2X';
  let harness: RouterTestingHarness;
  let auth: AuthService;

  const open = async () => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(resetLink, ResetPasswordComponent);
  };

  const submit = async (password: string, confirmPassword: string) => {
    await typeInto(harness.fixture, 'input[name="password"]', password);
    await typeInto(harness.fixture, 'input[name="confirm-password"]', confirmPassword);
    await click(harness.fixture, 'button');
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    auth = TestBed.inject(AuthService);
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  it('does not write the reset code to the console', async () => {
    const spies = (['log', 'info', 'debug', 'warn'] as const).map(m => vi.spyOn(console, m).mockImplementation(() => {}));

    await open();

    const written = spies.flatMap(s => s.mock.calls).map(args => JSON.stringify(args)).join(' ');
    expect(written).not.toContain('RC7Q2X');
  });

  describe('with the reset link open', () => {
    beforeEach(async () => {
      await open();
    });

    it.each([
      [ '', '', 'A password is required' ],
      [ 'Secret1!', '', 'A password confirmation is required' ],
      [ 'weakpass', 'weakpass', 'Use at least 8 characters, including a capital letter, a number and a special character.' ],
      [ 'Secret1!', 'Secret2!', 'Password and confirmation do not match' ],
    ])('shows a validation message for "%s" / "%s"', async (password, confirmPassword, message) => {
      const resetPassword = vi.spyOn(auth, 'resetPassword');

      await submit(password, confirmPassword);

      expect(text(harness.fixture, '.fh-alert-danger')).toBe(message);
      expect(resetPassword).not.toHaveBeenCalled();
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

    it('sends the user and code from the link, then opens the login page after 3 seconds', async () => {
      const resetPassword = vi.spyOn(auth, 'resetPassword').mockResolvedValue({});
      const showSuccess = vi.spyOn(TestBed.inject(NotificationService), 'showSuccess');
      const router = TestBed.inject(Router);

      vi.useFakeTimers({ toFake: [ 'setTimeout' ] });

      await submit('Secret1!', 'Secret1!');

      expect(resetPassword).toHaveBeenCalledWith({
        userId: 'user-123', resetCode: 'RC7Q2X', password: 'Secret1!', confirmPassword: 'Secret1!'
      });
      expect(showSuccess).toHaveBeenCalledOnce();
      expect(router.url).toBe(resetLink);

      await vi.advanceTimersByTimeAsync(3000);

      expect(router.url).toBe('/auth/login');
    });

    it('shows the API error when the reset fails', async () => {
      vi.spyOn(auth, 'resetPassword').mockRejectedValue('Reset code has expired');

      await submit('Secret1!', 'Secret1!');

      expect(text(harness.fixture, '.fh-alert-danger')).toBe('Reset code has expired');
    });
  });
});
