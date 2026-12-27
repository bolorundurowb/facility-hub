import { TestBed } from '@angular/core/testing';
import { RouterTestingHarness } from '@angular/router/testing';
import { HomeComponent } from './home.component';
import { AuthService, StatisticsService } from '../../services';
import { provideTestHttp } from '../../../testing/providers';

describe('HomeComponent', () => {
  let harness: RouterTestingHarness;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    vi.spyOn(TestBed.inject(StatisticsService), 'get').mockResolvedValue({
      facilitiesOwned: 2, facilitiesRented: 1, facilitiesManaged: 3, issuesFiled: 4, issuesManaged: 5, issuesResolved: 6
    });
  });

  const open = async () => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/dashboard/home', HomeComponent);
    await harness.fixture.whenStable();
    harness.detectChanges();
    return harness.routeNativeElement!.textContent ?? '';
  };

  it('greets the user and shows their statistics', async () => {
    TestBed.inject(AuthService).updateUser({ firstName: 'Ada', lastName: 'Lovelace' });

    const page = await open();

    expect(page).toContain('Welcome, Ada Lovelace');
    expect(Array.from(harness.routeNativeElement!.querySelectorAll('fh-widget .value')).map(v => v.textContent?.trim()))
      .toEqual([ '2', '1', '3', '4', '5', '6' ]);
  });

  it('does not greet the user as "undefined" when no user is stored', async () => {
    const page = await open();

    expect(page).not.toContain('undefined');
  });
});
