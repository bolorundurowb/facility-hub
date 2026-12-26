import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { AuthService, IssuesService, StatisticsService } from '../../services';
import { cilLightbulb } from '@coreui/icons';
import { IssueRes } from '../../models';
import { mapIssueStatusToBadgeClass, mapIssueStatusToText } from '../../utils';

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
  isTenant = false;

  issues: Array<IssueRes> = [];
  icons = { cilLightbulb };

  constructor(
    title: Title,
    private issueService: IssuesService,
    private statisticsService: StatisticsService,
    private authService: AuthService) {
    title.setTitle('Issues | Facility Hub');
  }

  protected readonly getIssueBadgeClass = mapIssueStatusToBadgeClass;
  protected readonly mapIssueStatusToText = mapIssueStatusToText;

  async ngOnInit() {
    await this.load();
  }

  async load() {
    this.isLoading = true;
    this.loadError = undefined;

    try {
      this.issues = await this.issueService.getAll();
      this.isTenant = await this.resolveIsTenant();
    } catch (e: any) {
      this.loadError = typeof e === 'string' ? e : 'Issues could not be loaded.';
    } finally {
      this.isLoading = false;
    }
  }

  private async resolveIsTenant(): Promise<boolean> {
    const userId = this.authService.getUser()?.id;

    if (this.issues.some(issue => issue.filerUserId === userId)) {
      return true;
    }

    try {
      const stats = await this.statisticsService.get();
      return (stats.facilitiesRented ?? 0) > 0;
    } catch {
      return false;
    }
  }
}
