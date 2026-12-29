import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { AuthService, StatisticsService } from '../../services';
import { IssueStatus } from '../../models';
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
  value: number;
  link: string;
}

@Component({
    selector: 'fh-dashboard-home',
    templateUrl: './home.component.html',
    styleUrl: './home.component.scss',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class HomeComponent implements OnInit {
  isLoading = true;
  loadError: string | undefined;
  insightsError: string | undefined;
  userName: string | undefined;
  stats: StatsRes = {};
  cards: DashboardCard[] = [];
  insights?: DashboardInsightsRes;

  readonly issueStatus = IssueStatus;
  readonly getIssueBadgeClass = mapIssueStatusToBadgeClass;
  readonly mapIssueStatusToText = mapIssueStatusToText;

  constructor(title: Title, private authService: AuthService, private statService: StatisticsService) {
    title.setTitle('Dashboard | Facility Hub');
  }

  async ngOnInit() {
    this.userName = getUserDisplayName(this.authService.getUser());
    await this.load();
  }

  async load() {
    this.isLoading = true;
    this.loadError = undefined;
    this.insightsError = undefined;
    this.insights = undefined;

    const [statistics, insights] = await Promise.allSettled([this.statService.get(), this.statService.getInsights()]);
    if (statistics.status === 'fulfilled') {
      this.stats = statistics.value;
      this.cards = this.buildCards();
    } else {
      this.loadError = typeof statistics.reason === 'string' ? statistics.reason : 'The dashboard figures could not be loaded.';
    }

    if (insights.status === 'fulfilled') {
      this.insights = insights.value;
    } else {
      this.insightsError = typeof insights.reason === 'string' ? insights.reason : 'The dashboard insights could not be loaded.';
    }

    this.isLoading = false;
  }

  daysText(days: number): string {
    return `${days} ${days === 1 ? 'day' : 'days'}`;
  }

  private buildCards(): DashboardCard[] {
    const cards: DashboardCard[] = [
      { title: 'Facilities you own', value: this.stats.facilitiesOwned ?? 0, link: '/dashboard/facilities' },
      { title: 'Facilities you rent', value: this.stats.facilitiesRented ?? 0, link: '/dashboard/facilities' },
      { title: 'Facilities you manage', value: this.stats.facilitiesManaged ?? 0, link: '/dashboard/facilities' },
      { title: 'Issues you reported', value: this.stats.issuesFiled ?? 0, link: '/dashboard/issues' },
      { title: 'Issues you manage', value: this.stats.issuesManaged ?? 0, link: '/dashboard/issues' },
      { title: 'Issues resolved', value: this.stats.issuesResolved ?? 0, link: '/dashboard/issues' },
    ];

    return [
      ...cards.filter(card => card.value > 0),
      ...cards.filter(card => card.value === 0),
    ];
  }
}
