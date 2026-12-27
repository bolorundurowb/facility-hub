import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { ToastModule } from '@coreui/angular';
import { IconModule, IconSetService } from '@coreui/icons-angular';
import { NotificationsComponent, ToastType } from './notifications.component';
import { NotificationService } from '../services';

describe('NotificationsComponent', () => {
  let fixture: ComponentFixture<NotificationsComponent>;
  let service: NotificationService;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      declarations: [ NotificationsComponent ],
      imports: [ ToastModule, IconModule ],
      providers: [ IconSetService, provideNoopAnimations() ],
    }).compileComponents();

    service = TestBed.inject(NotificationService);
    fixture = TestBed.createComponent(NotificationsComponent);
    fixture.detectChanges();
  });

  const toasts = () => Array.from(fixture.nativeElement.querySelectorAll('c-toast') as NodeListOf<HTMLElement>);

  it('shows each notification as a toast with its title and message', () => {
    service.showSuccess('Saved', 'Done');
    service.show('Heads up');
    fixture.detectChanges();

    expect(toasts().map(t => t.textContent?.replace(/\s+/g, ' ').trim())).toEqual([ 'Done Saved', 'Notification Heads up' ]);
  });

  it.each([
    [ ToastType.SUCCESS, 'success' ],
    [ ToastType.FAILURE, 'danger' ],
    [ undefined, '' ],
  ])('colours toast type %s as "%s"', (type, colour) => {
    expect(fixture.componentInstance.getColorForType(type)).toBe(colour);
  });

  it('leaves the shared notification service working after it is destroyed', () => {
    const received: string[] = [];
    service.notificationEmitter.subscribe(n => received.push(n.message));

    fixture.destroy();

    expect(() => service.show('Still here')).not.toThrow();
    expect(received).toEqual([ 'Still here' ]);
  });

  it('stops adding toasts after it is destroyed', () => {
    const component = fixture.componentInstance;

    fixture.destroy();
    service.show('After destroy');

    expect(component.toasts).toEqual([]);
  });
});
