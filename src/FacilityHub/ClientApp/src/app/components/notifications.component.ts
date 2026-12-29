import { Component, OnDestroy, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { cilBell } from '@coreui/icons';
import { Colors } from '@coreui/angular';
import { Subscription } from 'rxjs';
import { NotificationService } from '../services/notification.service';

export enum ToastType {
  SUCCESS,
  FAILURE
}

export interface NotificationData {
  message: string;
  title?: string;
  type?: ToastType;
}

@Component({
    selector: 'fh-notifications',
    template: `
    <c-toaster placement="top-end" position="absolute" style="margin-right: 0.5rem; margin-top: 0.5rem;">
      @for (toast of toasts; track toast) {
        <c-toast [autohide]="true" [fade]="true" [visible]="true" [color]="getColorForType(toast.type)">
          <c-toast-header>
            <svg [cIcon]="icons.cilBell"></svg>
            &nbsp; {{ toast.title ?? 'Notification' }}
          </c-toast-header>
          <c-toast-body>{{ toast.message }}</c-toast-body>
        </c-toast>
      }
    </c-toaster>
    `,
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class NotificationsComponent implements OnInit, OnDestroy {
  icons = { cilBell };
  toasts: NotificationData[] = [];
  private subscription?: Subscription;

  constructor(private notificationService: NotificationService) {
  }

  ngOnInit() {
    this.subscription = this.notificationService.notificationEmitter.subscribe((notification) => {
      this.toasts.push(notification);
    });
  }

  getColorForType(type?: ToastType): Colors {
    if (type === ToastType.SUCCESS) {
      return 'success';
    }

    if (type === ToastType.FAILURE) {
      return 'danger';
    }

    return '';
  }

  ngOnDestroy() {
    this.subscription?.unsubscribe();
  }
}
