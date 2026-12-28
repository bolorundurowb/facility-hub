import { TestBed } from '@angular/core/testing';
import { RouterTestingHarness } from '@angular/router/testing';
import { ProfileComponent } from './profile.component';
import { AuthService, NotificationService, UsersService } from '../../services';
import { provideTestHttp } from '../../../testing/providers';
import { clickButtonLabelled, text, typeInto } from '../../../testing/dom';

describe('ProfileComponent', () => {
  const user = { id: 'u1', firstName: 'Ada', lastName: 'Lovelace', emailAddress: 'ada@example.com', phoneNumber: '+2348000000000' };
  let harness: RouterTestingHarness;
  let component: ProfileComponent;
  let users: UsersService;
  let auth: AuthService;
  let notifications: NotificationService;

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    users = TestBed.inject(UsersService);
    auth = TestBed.inject(AuthService);
    notifications = TestBed.inject(NotificationService);
    vi.spyOn(users, 'getProfile').mockResolvedValue({ ...user });

    harness = await RouterTestingHarness.create();
    component = await harness.navigateByUrl('/dashboard/profile', ProfileComponent);
    await harness.fixture.whenStable();
    harness.detectChanges();
  });

  const changePassword = async (currentPassword: string, password: string, confirmPassword: string) => {
    await clickButtonLabelled(harness.fixture, 'Change password');
    await typeInto(harness.fixture, 'input[name="current-password"]', currentPassword);
    await typeInto(harness.fixture, 'input[name="password"]', password);
    await typeInto(harness.fixture, 'input[name="confirm-password"]', confirmPassword);
    await clickButtonLabelled(harness.fixture, 'Change password', 'last');
  };

  it('shows the profile and refreshes the stored user', () => {
    expect(harness.routeNativeElement?.textContent).toContain('ada@example.com');
    expect(auth.getUser()).toEqual(user);
  });

  it('heads the profile with the name and initials', () => {
    expect(text(harness.fixture, '.profile-name')).toBe('Ada Lovelace');
    expect(text(harness.fixture, '.profile-avatar')).toBe('AL');
  });

  it('does not show the internal user identifier', () => {
    expect(harness.routeNativeElement?.textContent).not.toContain('u1');
  });

  it('offers to retry when the profile cannot be loaded', async () => {
    vi.spyOn(users, 'getProfile').mockRejectedValueOnce('Server error');
    await component.load();
    harness.detectChanges();
    expect(harness.routeNativeElement?.textContent).toContain('Server error');

    await clickButtonLabelled(harness.fixture, 'Try again');
    await harness.fixture.whenStable();
    harness.detectChanges();

    expect(harness.routeNativeElement?.textContent).toContain('ada@example.com');
  });

  describe('updating the profile', () => {
    it('fills the form from the current user', async () => {
      await clickButtonLabelled(harness.fixture, 'Update profile');

      expect(component.updateProfilePayload).toEqual({
        firstName: 'Ada', lastName: 'Lovelace', emailAddress: 'ada@example.com', phoneNumber: '+2348000000000'
      });
    });

    it('saves the profile, refreshes the stored user and closes the form', async () => {
      const updated = { ...user, firstName: 'Augusta' };
      vi.spyOn(users, 'updateProfile').mockResolvedValue(updated);
      const showSuccess = vi.spyOn(notifications, 'showSuccess');
      await clickButtonLabelled(harness.fixture, 'Update profile');
      await typeInto(harness.fixture, 'input[name="first-name"]', 'Augusta');

      await clickButtonLabelled(harness.fixture, 'Save changes');

      expect(users.updateProfile).toHaveBeenCalledWith(expect.objectContaining({ firstName: 'Augusta' }));
      expect(auth.getUser()).toEqual(updated);
      expect(showSuccess).toHaveBeenCalledWith('Profile updated successfully');
      expect(component.isUpdateProfileModalVisible).toBe(false);
    });

    it('shows the error and stops saving when the update fails', async () => {
      vi.spyOn(users, 'updateProfile').mockRejectedValue('Email address already in use');
      const showError = vi.spyOn(notifications, 'showError');
      component.showUpdateProfileModal();

      await component.updateProfile();

      expect(component.isUpdatingProfile).toBe(false);
      expect(showError).toHaveBeenCalledWith('Email address already in use');
    });
  });

  describe('changing the password', () => {
    it.each([
      [ '', 'New1!pass', 'New1!pass', 'Your current password is required' ],
      [ 'Old1!pass', '', 'New1!pass', 'A new password is required' ],
      [ 'Old1!pass', 'New1!pass', '', 'A password confirmation is required' ],
      [ 'Old1!pass', 'weakpass', 'weakpass', 'Use at least 8 characters, including a capital letter, a number and a special character.' ],
      [ 'Old1!pass', 'New1!pass', 'New2!pass', 'The new password and confirmation do not match' ],
    ])('shows a validation message for "%s" / "%s" / "%s"', async (current, password, confirm, message) => {
      const updatePassword = vi.spyOn(users, 'updatePassword');

      await changePassword(current, password, confirm);

      expect(text(harness.fixture, '.fh-alert')).toBe(message);
      expect(updatePassword).not.toHaveBeenCalled();
    });

    it('updates the password and closes the form', async () => {
      const updatePassword = vi.spyOn(users, 'updatePassword').mockResolvedValue({});
      const showSuccess = vi.spyOn(notifications, 'showSuccess');

      await changePassword('Old1!pass', 'New1!pass', 'New1!pass');

      expect(updatePassword).toHaveBeenCalledWith({ currentPassword: 'Old1!pass', password: 'New1!pass', confirmPassword: 'New1!pass' });
      expect(showSuccess).toHaveBeenCalledWith('Password updated successfully');
      expect(component.isUpdatePasswordModalVisible).toBe(false);
    });

    it('shows the API error when the update fails', async () => {
      vi.spyOn(users, 'updatePassword').mockRejectedValue('Current password is incorrect');

      await changePassword('Old1!pass', 'New1!pass', 'New1!pass');

      expect(text(harness.fixture, '.fh-alert')).toBe('Current password is incorrect');
    });
  });
});
