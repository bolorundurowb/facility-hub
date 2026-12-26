import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { FacilitiesService, IssuesService } from '../../services';
import { cilLightbulb } from '@coreui/icons';
import { FacilitySummary, IssueRes, IssueStatus } from '../../models';
import { Router } from '@angular/router';
import { mapIssueStatusToColour, mapIssueStatusToText } from '../../utils';

@Component({
    selector: 'fh-dashboard-issues',
    templateUrl: './issues.component.html',
    styleUrl: './issues.component.scss',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class IssuesComponent implements OnInit {
  isLoading = true;

  issues: Array<IssueRes> = [];
  facilities: FacilitySummary[] = [];
  icons = { cilLightbulb };
  statuses = Object.values(IssueStatus);

  search = '';
  status: IssueStatus | '' = '';
  facilityId = '';
  filedFrom = '';
  filedTo = '';
  page = 1;
  pageSize = 10;
  totalCount = 0;

  constructor(title: Title, private issueService: IssuesService, private facilitiesService: FacilitiesService,
              private router: Router) {
    title.setTitle('Issues | Facility Hub');
  }

  protected readonly getIssueColour = mapIssueStatusToColour;

  get pageCount(): number {
    return Math.max(1, Math.ceil(this.totalCount / this.pageSize));
  }

  get hasFilters(): boolean {
    return !!this.search.trim() || !!this.status || !!this.facilityId || !!this.filedFrom || !!this.filedTo;
  }

  async ngOnInit() {
    await this.loadFacilityOptions();
    await this.loadIssues();
  }

  async loadIssues() {
    this.isLoading = true;

    try {
      const result = await this.issueService.getAll({
        page: this.page,
        pageSize: this.pageSize,
        search: this.search.trim() || undefined,
        status: this.status || undefined,
        facilityId: this.facilityId || undefined,
        filedFrom: this.filedFrom || undefined,
        filedTo: this.filedTo || undefined
      });

      this.issues = result.items;
      this.totalCount = result.totalCount;
      this.page = result.page;
    } finally {
      this.isLoading = false;
    }
  }

  async applyFilters() {
    this.page = 1;
    await this.loadIssues();
  }

  async clearFilters() {
    this.search = '';
    this.status = '';
    this.facilityId = '';
    this.filedFrom = '';
    this.filedTo = '';
    this.page = 1;
    await this.loadIssues();
  }

  async goToPage(page: number) {
    if (page < 1 || page > this.pageCount || page === this.page) {
      return;
    }

    this.page = page;
    await this.loadIssues();
  }

  async goToDetails(issue: IssueRes) {
    await this.router.navigate([ 'dashboard', 'issues', issue.id ]);
  }

  protected readonly mapIssueStatusToText = mapIssueStatusToText;

  private async loadFacilityOptions() {
    const pageSize = 100;
    let page = 1;
    const facilities: FacilitySummary[] = [];

    while (true) {
      const result = await this.facilitiesService.getAll({ page, pageSize });
      facilities.push(...result.items);

      if (facilities.length >= result.totalCount || result.items.length === 0) {
        break;
      }

      page++;
    }

    this.facilities = facilities;
  }
}
