import { Component, OnDestroy, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { FacilitiesService, IssuesService, StatisticsService } from '../../services';
import { FacilitySummary, IssueRes, IssueStatus } from '../../models';
import { mapIssueCategoryToText, mapIssueStatusToBadgeClass, mapIssueStatusToText } from '../../utils';

@Component({
    selector: 'fh-dashboard-issues',
    templateUrl: './issues.component.html',
    styleUrl: './issues.component.scss',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class IssuesComponent implements OnInit, OnDestroy {
  isLoading = true;
  loadError: string | undefined;

  issues: Array<IssueRes> = [];
  facilities: FacilitySummary[] = [];
  statuses = Object.values(IssueStatus);

  search = '';
  status: IssueStatus | '' = '';
  facilityId = '';
  filedFrom = '';
  filedTo = '';
  page = 1;
  pageSize = 10;
  totalCount = 0;
  showMoreFilters = false;
  isTenant = false;

  private searchTimer?: ReturnType<typeof setTimeout>;

  constructor(
    title: Title,
    private issueService: IssuesService,
    private facilitiesService: FacilitiesService,
    private statisticsService: StatisticsService
  ) {
    title.setTitle('Issues | Facility Hub');
  }

  protected readonly getIssueBadgeClass = mapIssueStatusToBadgeClass;
  protected readonly mapIssueStatusToText = mapIssueStatusToText;
  protected readonly mapIssueCategoryToText = mapIssueCategoryToText;

  get pageCount(): number {
    return Math.max(1, Math.ceil(this.totalCount / this.pageSize));
  }

  get hasFilters(): boolean {
    return !!this.search.trim() || !!this.status || !!this.facilityId || !!this.filedFrom || !!this.filedTo;
  }

  async ngOnInit() {
    void this.loadTenancy();

    try {
      await this.loadFacilityOptions();
    } catch {
      this.facilities = [];
    }

    await this.load();
  }

  ngOnDestroy() {
    clearTimeout(this.searchTimer);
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

  onSearchChange() {
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => this.applyFilters(), 400);
  }

  async applyFilters() {
    clearTimeout(this.searchTimer);
    this.page = 1;
    await this.load();
  }

  async clearFilters() {
    clearTimeout(this.searchTimer);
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

  // Only tenants report issues, so the hint is shown to people who rent a facility.
  private async loadTenancy() {
    try {
      const stats = await this.statisticsService.get();
      this.isTenant = (stats?.facilitiesRented ?? 0) > 0;
    } catch {
      this.isTenant = false;
    }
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
