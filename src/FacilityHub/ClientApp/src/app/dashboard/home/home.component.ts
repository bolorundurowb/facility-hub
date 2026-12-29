import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { AuthService, IssuesService, StatisticsService } from '../../services';
import { FhIconName } from '../../components';
import { IssueRes, IssueStatus } from '../../models';
import { DashboardInsightsRes } from '../../models/dashboard-insights';
import { getUserDisplayName, mapIssueStatusToBadgeClass, mapIssueStatusToText } from '../../utils';

interface StatsRes {
  facilitiesRented?: number;
  facilitiesOwned?: number;
  facilitiesManaged?: number;
  issuesFiled?: number;
  issuesManaged?: number;
  issuesResolved?: number;
}

interface DashboardCard {
  title: string;
  label: string;
  value: number;
  link: string;
  icon: FhIconName;
  isMark?: boolean;
}

@Component({
    selector: 'fh-dashboard-home',
    templateUrl: './home.component.html',
    styleUrl: './home.component.scss',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class HomeComponent implements OnInit {
  readonly recentIssueCount = 5;

  isLoading = true;
  loadError: string | undefined;
  userName: string | undefined;
  stats: StatsRes = {};
  facilityCards: DashboardCard[] = [];
  issueCards: DashboardCard[] = [];

  isLoadingRecentIssues = true;
  recentIssuesError: string | undefined;
  recentIssues: IssueRes[] = [];

  isLoadingInsights = true;
  insightsError: string | undefined;
  insights?: DashboardInsightsRes;

  protected readonly issueStatus = IssueStatus;
  protected readonly getIssueBadgeClass = mapIssueStatusToBadgeClass;
  protected readonly mapIssueStatusToText = mapIssueStatusToText;

  constructor(title: Title, private authService: AuthService, private statService: StatisticsService,
    private issuesService: IssuesService) {
    title.setTitle('Dashboard | Facility Hub');
  }

  async ngOnInit() {
    this.userName = getUserDisplayName(this.authService.getUser());
    await Promise.all([ this.load(), this.loadRecentIssues(), this.loadInsights() ]);
  }

  async load() {
    this.isLoading = true;
    this.loadError = undefined;

    try {
      this.stats = await this.statService.get();
      this.buildCards();
    } catch (e: any) {
      this.loadError = typeof e === 'string' ? e : 'The dashboard figures could not be loaded.';
    } finally {
      this.isLoading = false;
    }
  }

  async loadRecentIssues() {
    this.isLoadingRecentIssues = true;
    this.recentIssuesError = undefined;

    try {
      const result = await this.issuesService.getAll({ page: 1, pageSize: this.recentIssueCount });
      this.recentIssues = result.items;
    } catch (e: any) {
      this.recentIssues = [];
      this.recentIssuesError = typeof e === 'string' ? e : 'Recent issues could not be loaded.';
    } finally {
      this.isLoadingRecentIssues = false;
    }
  }

  async loadInsights() {
    this.isLoadingInsights = true;
    this.insightsError = undefined;

    try {
      this.insights = await this.statService.getInsights();
    } catch (e: any) {
      this.insights = undefined;
      this.insightsError = typeof e === 'string' ? e : 'The dashboard insights could not be loaded.';
    } finally {
      this.isLoadingInsights = false;
    }
  }

  daysText(days: number): string {
    return `${days} ${days === 1 ? 'day' : 'days'}`;
  }

  private buildCards() {
    const facilities = '/dashboard/facilities';
    const issues = '/dashboard/issues';

    this.facilityCards = this.withFiguresFirst([
      { title: 'You own', label: 'Facilities you own', value: this.stats.facilitiesOwned ?? 0, link: facilities, icon: 'building' },
      { title: 'You rent', label: 'Facilities you rent', value: this.stats.facilitiesRented ?? 0, link: facilities, icon: 'building' },
      { title: 'You manage', label: 'Facilities you manage', value: this.stats.facilitiesManaged ?? 0, link: facilities, icon: 'building' },
    ]);
    this.issueCards = this.withFiguresFirst([
      { title: 'You reported', label: 'Issues you reported', value: this.stats.issuesFiled ?? 0, link: issues, icon: 'alert' },
      { title: 'You manage', label: 'Issues you manage', value: this.stats.issuesManaged ?? 0, link: issues, icon: 'alert' },
      { title: 'Resolved', label: 'Issues resolved', value: this.stats.issuesResolved ?? 0, link: issues, icon: 'check', isMark: true },
    ]);
  }

  private withFiguresFirst(cards: DashboardCard[]): DashboardCard[] {
    return [
      ...cards.filter(card => card.value > 0),
      ...cards.filter(card => card.value === 0),
    ];
  }
}
