import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { AuthService, NotificationService } from '../../services';
import { ActivatedRoute, Router } from '@angular/router';
import { getPasswordChecks, passwordHelpText, passwordMeetsRules, PasswordChecks, passwordRules } from '../../utils';

interface ResetPasswordPayload {
  userId?: string;
  resetCode?: string;
  password?: string;
  confirmPassword?: string;
}

@Component({
    selector: 'fh-auth-reset-password',
    templateUrl: './reset-password.component.html',
    styleUrls: [ '../auth-form.scss', './reset-password.component.scss' ],
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class ResetPasswordComponent implements OnInit {
  passwordHelpText = passwordHelpText;
  passwordRules = passwordRules;

  isBusy = false;
  hasError = false;
  errorMessage: string | undefined;
  payload: ResetPasswordPayload = {};

  constructor(title: Title, private authService: AuthService, private router: Router,
              private notificationService: NotificationService, private route: ActivatedRoute) {
    title.setTitle('Reset password | Facility Hub');
  }

  get passwordChecks(): PasswordChecks {
    return getPasswordChecks(this.payload.password);
  }

  ngOnInit() {
    this.payload.userId = this.route.snapshot.queryParams['user-ref'];
    this.payload.resetCode = this.route.snapshot.queryParams['reset-code'];
  }

  async resetPassword() {
    this.isBusy = true;

    try {
      const hasError = this.validatePayload();

      if (!hasError) {
        await this.authService.resetPassword(this.payload);

        this.notificationService.showSuccess('Your password has been reset successfully. You can proceed to sign in.');
        this.notificationService.show('You will be redirected in 3 seconds');

        this.payload = {};
        setTimeout(async () => {
          await this.router.navigate([ 'auth', 'login' ]);
        }, 3000);
      }
    } catch (e: any) {
      this.errorMessage = e;
      this.hasError = true;
    } finally {
      this.isBusy = false;
    }
  }

  dismissError(): void {
    this.hasError = false;
    this.errorMessage = undefined;
  }

  private validatePayload(): boolean {
    let message = null;
    if (!this.payload.password) {
      message = 'A password is required';
    } else if (!this.payload.confirmPassword) {
      message = 'A password confirmation is required';
    } else if (!passwordMeetsRules(this.payload.password)) {
      message = passwordHelpText;
    } else if (this.payload.password !== this.payload.confirmPassword) {
      message = 'Password and confirmation do not match';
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
