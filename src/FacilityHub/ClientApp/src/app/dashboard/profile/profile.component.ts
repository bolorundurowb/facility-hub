import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { AuthService, NotificationService, UsersService } from '../../services';
import { getPasswordChecks, getUserDisplayName, passwordHelpText, passwordMeetsRules, PasswordChecks } from '../../utils';

interface UpdateUserPayload {
  firstName?: string;
  lastName?: string;
  emailAddress?: string;
  phoneNumber?: string;
}

interface UpdatePasswordPayload {
  currentPassword?: string;
  password?: string;
  confirmPassword?: string;
}

@Component({
    selector: 'fh-dashboard-profile',
    templateUrl: './profile.component.html',
    styleUrl: './profile.component.scss',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class ProfileComponent implements OnInit {
  passwordHelpText = passwordHelpText;

  isLoading = true;
  loadError: string | undefined;
  user: any = {};

  hasError = false;
  errorMessage: string | undefined;

  isUpdateProfileModalVisible = false;
  isUpdatingProfile = false;
  updateProfilePayload: UpdateUserPayload = {};

  isUpdatingPassword = false;
  isUpdatePasswordModalVisible = false;
  updatePasswordPayload: UpdatePasswordPayload = {};

  constructor(title: Title, private userService: UsersService, private authService: AuthService
    , private notificationService: NotificationService) {
    title.setTitle('Profile | Facility Hub');
  }

  get displayName(): string {
    return getUserDisplayName(this.user) || 'Your account';
  }

  get initials(): string {
    const parts = [ this.user.firstName, this.user.lastName ]
      .map(part => (part ?? '').trim())
      .filter(part => part && part.toLowerCase() !== 'null');
    const source = parts.length ? parts : [ this.displayName ];
    return source.map(part => part[0]).join('').slice(0, 2).toUpperCase();
  }

  get passwordChecks(): PasswordChecks {
    return getPasswordChecks(this.updatePasswordPayload.password);
  }

  async ngOnInit() {
    await this.load();
  }

  async load() {
    this.isLoading = true;
    this.loadError = undefined;

    try {
      this.user = await this.userService.getProfile();
      this.authService.updateUser(this.user);
    } catch (e: any) {
      this.loadError = typeof e === 'string' ? e : 'Your profile could not be loaded.';
    } finally {
      this.isLoading = false;
    }
  }

  showUpdateProfileModal() {
    this.updateProfilePayload = {
      firstName: this.user.firstName,
      lastName: this.user.lastName,
      emailAddress: this.user.emailAddress,
      phoneNumber: this.user.phoneNumber,
    };
    this.isUpdateProfileModalVisible = true;
  }

  dismissUpdateProfileModal() {
    this.isUpdateProfileModalVisible = false;
    this.updateProfilePayload = {};
  }

  async updateProfile() {
    this.isUpdatingProfile = true;

    try {
      this.user = await this.userService.updateProfile(this.updateProfilePayload);
      this.authService.updateUser(this.user);
      this.notificationService.showSuccess('Profile updated successfully');
      this.dismissUpdateProfileModal();
    } catch (e: any) {
      this.notificationService.showError(typeof e === 'string' ? e : 'The profile could not be updated.');
    } finally {
      this.isUpdatingProfile = false;
    }
  }

  showUpdatePasswordModal() {
    this.hasError = false;
    this.errorMessage = undefined;
    this.updatePasswordPayload = {};
    this.isUpdatePasswordModalVisible = true;
  }

  dismissUpdatePasswordModal() {
    this.isUpdatePasswordModalVisible = false;
    this.updatePasswordPayload = {};
    this.hasError = false;
    this.errorMessage = undefined;
  }

  async updatePassword() {
    this.isUpdatingPassword = true;

    try {
      const hasError = this.validatePasswordPayload();

      if (!hasError) {
        await this.userService.updatePassword(this.updatePasswordPayload);
        this.notificationService.showSuccess('Password updated successfully');
        this.dismissUpdatePasswordModal();
      }
    } catch (e: any) {
      this.errorMessage = e;
      this.hasError = true;
    } finally {
      this.isUpdatingPassword = false;
    }
  }

  dismissError(): void {
    this.hasError = false;
    this.errorMessage = undefined;
  }

  private validatePasswordPayload(): boolean {
    let message = null;
    if (!this.updatePasswordPayload.currentPassword) {
      message = 'Your current password is required';
    } else if (!this.updatePasswordPayload.password) {
      message = 'A new password is required';
    } else if (!this.updatePasswordPayload.confirmPassword) {
      message = 'A password confirmation is required';
    } else if (!passwordMeetsRules(this.updatePasswordPayload.password)) {
      message = passwordHelpText;
    } else if (this.updatePasswordPayload.password !== this.updatePasswordPayload.confirmPassword) {
      message = 'The new password and confirmation do not match';
    }

    if (message) {
      this.errorMessage = message;
      this.hasError = true;
    } else {
      this.dismissError();
    }

    return this.hasError;
  }
}
