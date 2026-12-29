import { TestBed } from '@angular/core/testing';
import { RouterTestingHarness } from '@angular/router/testing';
import { HomeComponent } from './home.component';
import { AuthService, StatisticsService } from '../../services';
import { provideTestHttp } from '../../../testing/providers';
import { IssueStatus } from '../../models';
import { DashboardInsightsRes } from '../../models/dashboard-insights';

describe('HomeComponent', () => {
  let harness: RouterTestingHarness;
  const emptyInsights: DashboardInsightsRes = {
    leaseExpiryWindowDays: 60,
    overdueThresholdDays: 7,
    resolutionWindowDays: 90,
    upcomingLeaseExpiries: [],
    openIssuesByStatus: [IssueStatus.FILED, IssueStatus.VALIDATED, IssueStatus.REPAIR_SCHEDULED, IssueStatus.REPAIRED]
      .map(status => ({ status, issues: [] })),
    averageResolutionDays: null,
    closedIssueCount: 0
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    vi.spyOn(TestBed.inject(StatisticsService), 'get').mockResolvedValue({
      facilitiesOwned: 2, facilitiesRented: 1, facilitiesManaged: 3, issuesFiled: 4, issuesManaged: 5, issuesResolved: 6
    });
    vi.spyOn(TestBed.inject(StatisticsService), 'getInsights').mockResolvedValue(emptyInsights);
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

  it('shows neutral empty states for insights', async () => {
    const page = await open();

    expect(page).toContain('No tenancies are due to expire in this period.');
    expect(page).toContain('No issues were closed in this period.');
    expect(page).toContain('No issues are in this status.');
    expect(page).toContain('No issues are awaiting closure.');
  });

  it('shows lease expiry, issue age, overdue status and resolution time from the API', async () => {
    vi.mocked(TestBed.inject(StatisticsService).getInsights).mockResolvedValue({
      ...emptyInsights,
      upcomingLeaseExpiries: [{
        facilityId: 'facility-1', facilityName: 'Palm Court', tenantName: 'Grace Hopper',
        periodEnd: '2026-12-30', daysUntilExpiry: 0
      }],
      openIssuesByStatus: [
        {
          status: IssueStatus.FILED,
          issues: [{ issueId: 'issue-1', code: 'LEAK123', facilityName: 'Palm Court', ageDays: 9, daysInStatus: 8, isOverdue: true }]
        },
        {
          status: IssueStatus.REPAIRED,
          issues: [{ issueId: 'issue-2', code: 'SHOWER1', facilityName: 'Palm Court', ageDays: 3, daysInStatus: 1, isOverdue: false }]
        }
      ],
      averageResolutionDays: 4.5,
      closedIssueCount: 3
    });

    const page = await open();

    expect(page).toContain('Grace Hopper');
    expect(page).toContain('Due today');
    expect(page).toContain('9 days');
    expect(page).toContain('8 days');
    expect(page).toContain('Overdue');
    expect(page).toContain('Awaiting closure');
    expect(page).toContain('4.5 days');
    expect(page).toContain('Based on 3 closed issues.');
    expect(harness.routeNativeElement!.querySelector('a[href="/dashboard/facilities/facility-1"]')).not.toBeNull();
    expect(harness.routeNativeElement!.querySelector('a[href="/dashboard/issues/issue-1"]')).not.toBeNull();
    expect(harness.routeNativeElement!.querySelector('a[href="/dashboard/issues/issue-2"]')).not.toBeNull();
  });

  it('keeps the existing counts visible if insights fail and allows retrying', async () => {
    const getInsights = vi.mocked(TestBed.inject(StatisticsService).getInsights);
    getInsights.mockRejectedValueOnce('Insights unavailable');

    const page = await open();

    expect(page).toContain('Insights unavailable');
    expect(harness.routeNativeElement!.querySelectorAll('fh-widget .value').length).toBe(6);
    const retry = harness.routeNativeElement!.querySelector<HTMLButtonElement>('.page-error button')!;
    retry.click();
    await harness.fixture.whenStable();
    harness.detectChanges();

    expect(getInsights).toHaveBeenCalledTimes(2);
    expect(harness.routeNativeElement!.textContent).toContain('No issues were closed in this period.');
  });
});
