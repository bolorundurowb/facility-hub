import { NotificationService } from './notification.service';
import { NotificationData, ToastType } from '../components';

describe('NotificationService', () => {
  let service: NotificationService;
  let emitted: NotificationData[];

  beforeEach(() => {
    service = new NotificationService();
    emitted = [];
    service.notificationEmitter.subscribe(n => emitted.push(n));
  });

  it('show emits a notification without a type', () => {
    service.show('Hello', 'Title');

    expect(emitted).toEqual([ { message: 'Hello', title: 'Title' } ]);
  });

  it('showSuccess emits a success notification', () => {
    service.showSuccess('Saved');

    expect(emitted).toEqual([ { message: 'Saved', title: undefined, type: ToastType.SUCCESS } ]);
  });

  it('showError emits a failure notification', () => {
    service.showError('Failed', 'Error');

    expect(emitted).toEqual([ { message: 'Failed', title: 'Error', type: ToastType.FAILURE } ]);
  });
});
