import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { IssuesComponent } from './issues.component';
import { IssuesService } from '../../services';
import { provideTestHttp } from '../../../testing/providers';
import { anIssue } from '../../../testing/data';

describe('IssuesComponent', () => {
  let harness: RouterTestingHarness;

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    vi.spyOn(TestBed.inject(IssuesService), 'getAll').mockResolvedValue([
      anIssue({ id: 'i1', facilityName: 'Block A' }),
      anIssue({ id: 'i2', facilityName: 'Block B' }),
    ]);

    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/dashboard/issues', IssuesComponent);
    await harness.fixture.whenStable();
    harness.detectChanges();
  });

  const rows = () => Array.from(harness.routeNativeElement!.querySelectorAll('tr.issue-table-row')) as HTMLElement[];

  it('lists the issues', () => {
    expect(rows().map(r => r.textContent)).toEqual([ expect.stringContaining('Block A'), expect.stringContaining('Block B') ]);
  });

  it('opens an issue when its row is clicked', async () => {
    rows()[1].click();
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/dashboard/issues/i2');
  });
});
