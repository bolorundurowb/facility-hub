import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { IssuesComponent } from './issues.component';
import { FacilitiesService, IssuesService } from '../../services';
import { provideTestHttp } from '../../../testing/providers';
import { anIssue } from '../../../testing/data';
import { clickButtonLabelled, text, typeInto } from '../../../testing/dom';

describe('IssuesComponent', () => {
  let harness: RouterTestingHarness;

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    vi.spyOn(TestBed.inject(FacilitiesService), 'getAll').mockResolvedValue({
      items: [],
      page: 1,
      pageSize: 100,
      totalCount: 0
    });
    vi.spyOn(TestBed.inject(IssuesService), 'getAll').mockResolvedValue({
      items: [
        anIssue({ id: 'i1', facilityName: 'Block A' }),
        anIssue({ id: 'i2', facilityName: 'Block B' }),
      ],
      page: 1,
      pageSize: 10,
      totalCount: 2
    });

    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/dashboard/issues', IssuesComponent);
    await harness.fixture.whenStable();
    harness.detectChanges();
  });

  const issueLinks = () => Array.from(harness.routeNativeElement!.querySelectorAll('a.fh-code-link')) as HTMLAnchorElement[];

  it('lists the issues', () => {
    expect(issueLinks().map(link => link.closest('tr')?.textContent)).toEqual([
      expect.stringContaining('Block A'),
      expect.stringContaining('Block B'),
    ]);
  });

  it('shows how many issues there are', () => {
    expect(text(harness.fixture, '.result-count')).toBe('2 issues');
  });

  it('filters by search and status', async () => {
    const getAll = vi.mocked(TestBed.inject(IssuesService).getAll);
    await typeInto(harness.fixture, 'input[name="search"]', ' ISS ');
    const status = harness.routeNativeElement!.querySelector('select[name="status"]') as HTMLSelectElement;
    status.value = 'Filed';
    status.dispatchEvent(new Event('change'));
    await harness.fixture.whenStable();

    expect(getAll).toHaveBeenLastCalledWith(expect.objectContaining({ page: 1, search: 'ISS', status: 'Filed' }));
  });

  it('shows the facility and date filters on request', async () => {
    expect(harness.routeNativeElement!.querySelector('select[name="facilityId"]')).toBeNull();

    await clickButtonLabelled(harness.fixture, 'More filters');

    expect(harness.routeNativeElement!.querySelector('select[name="facilityId"]')).not.toBeNull();
    expect(harness.routeNativeElement!.querySelector('input[name="filedFrom"]')).not.toBeNull();
  });

  it('offers to retry when the issues cannot be loaded', async () => {
    const issues = TestBed.inject(IssuesService);
    vi.spyOn(issues, 'getAll').mockRejectedValueOnce('Server error');
    await harness.routeDebugElement!.componentInstance.load();
    harness.detectChanges();
    expect(harness.routeNativeElement!.textContent).toContain('Server error');

    await clickButtonLabelled(harness.fixture, 'Try again');
    await harness.fixture.whenStable();
    harness.detectChanges();

    expect(issueLinks()).toHaveLength(2);
  });

  it('opens an issue from its code link', async () => {
    issueLinks()[1].click();
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/dashboard/issues/i2');
  });
});
