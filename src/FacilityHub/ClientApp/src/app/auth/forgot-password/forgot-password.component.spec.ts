import { TestBed } from '@angular/core/testing';
import { RouterTestingHarness } from '@angular/router/testing';
import { ForgotPasswordComponent } from './forgot-password.component';
import { AuthService } from '../../services';
import { provideTestHttp } from '../../../testing/providers';
import { click, text, typeInto } from '../../../testing/dom';

describe('ForgotPasswordComponent', () => {
  let harness: RouterTestingHarness;
  let auth: AuthService;

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    auth = TestBed.inject(AuthService);

    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/auth/forgot-password', ForgotPasswordComponent);
  });

  const submit = async (emailAddress: string) => {
    await typeInto(harness.fixture, 'input[name="email-address"]', emailAddress);
    await click(harness.fixture, 'button');
  };

  it.each([
    [ '', 'An email address is required' ],
    [ 'nope', 'Email address is invalid' ],
  ])('shows a validation message for "%s"', async (emailAddress, message) => {
    const requestReset = vi.spyOn(auth, 'requestReset');

    await submit(emailAddress);

    expect(text(harness.fixture, '.fh-alert-danger')).toBe(message);
    expect(harness.fixture.nativeElement.querySelector('.fh-alert-success')).toBeNull();
    expect(requestReset).not.toHaveBeenCalled();
  });

  it('tells the user to check their email after requesting a reset', async () => {
    const requestReset = vi.spyOn(auth, 'requestReset').mockResolvedValue({});

    await submit('ada@example.com');

    expect(requestReset).toHaveBeenCalledWith({ emailAddress: 'ada@example.com' });
    expect(text(harness.fixture, '.fh-alert-success')).toContain('a reset link is on its way');
    expect(harness.fixture.nativeElement.querySelector('.fh-alert-danger')).toBeNull();
  });

  it('shows the API error when the request fails', async () => {
    vi.spyOn(auth, 'requestReset').mockRejectedValue('Too many requests');

    await submit('ada@example.com');

    expect(text(harness.fixture, '.fh-alert-danger')).toBe('Too many requests');
    expect(harness.fixture.nativeElement.querySelector('.fh-alert-success')).toBeNull();
  });
});
