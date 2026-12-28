import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { IssuesComponent } from './issues.component';
import { FacilitiesService, IssuesService } from '../../services';
import { provideTestHttp } from '../../../testing/providers';
import { anIssue } from '../../../testing/data';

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

  const issueLinks = () => Array.from(harness.routeNativeElement!.querySelectorAll('a.issue-code-link')) as HTMLAnchorElement[];

  it('lists the issues', () => {
    expect(issueLinks().map(link => link.closest('tr')?.textContent)).toEqual([
      expect.stringContaining('Block A'),
      expect.stringContaining('Block B'),
    ]);
  });

  it('opens an issue from its code link', async () => {
    issueLinks()[1].click();
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/dashboard/issues/i2');
  });
});
