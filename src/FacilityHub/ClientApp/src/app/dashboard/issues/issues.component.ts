import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { FacilitiesService, IssuesService } from '../../services';
import { cilLightbulb } from '@coreui/icons';
import { FacilitySummary, IssueRes, IssueStatus } from '../../models';
import {
  mapIssueCategoryToText,
  mapIssuePriorityToColour,
  mapIssueStatusToBadgeClass,
  mapIssueStatusToText
} from '../../utils';

@Component({
    selector: 'fh-dashboard-issues',
    templateUrl: './issues.component.html',
    styleUrl: './issues.component.scss',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class IssuesComponent implements OnInit {
  isLoading = true;
  loadError: string | undefined;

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

  constructor(title: Title, private issueService: IssuesService, private facilitiesService: FacilitiesService) {
    title.setTitle('Issues | Facility Hub');
  }

  protected readonly getIssueBadgeClass = mapIssueStatusToBadgeClass;
  protected readonly mapIssueStatusToText = mapIssueStatusToText;
  protected readonly mapIssuePriorityToColour = mapIssuePriorityToColour;
  protected readonly mapIssueCategoryToText = mapIssueCategoryToText;

  get pageCount(): number {
    return Math.max(1, Math.ceil(this.totalCount / this.pageSize));
  }

  get hasFilters(): boolean {
    return !!this.search.trim() || !!this.status || !!this.facilityId || !!this.filedFrom || !!this.filedTo;
  }

  async ngOnInit() {
    try {
      await this.loadFacilityOptions();
    } catch {
      this.facilities = [];
    }

    await this.load();
  }

  async load() {
    this.isLoading = true;
    this.loadError = undefined;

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
    } catch (e: any) {
      this.issues = [];
      this.loadError = typeof e === 'string' ? e : 'Issues could not be loaded.';
    } finally {
      this.isLoading = false;
    }
  }

  async applyFilters() {
    this.page = 1;
    await this.load();
  }

  async clearFilters() {
    this.search = '';
    this.status = '';
    this.facilityId = '';
    this.filedFrom = '';
    this.filedTo = '';
    this.page = 1;
    await this.load();
  }

  async goToPage(page: number) {
    if (page < 1 || page > this.pageCount || page === this.page) {
      return;
    }

    this.page = page;
    await this.load();
  }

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
