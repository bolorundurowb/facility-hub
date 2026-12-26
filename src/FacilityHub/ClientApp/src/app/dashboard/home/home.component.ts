import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { AuthService, StatisticsService } from '../../services';
import { getUserDisplayName } from '../../utils';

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
  userName: string | undefined;
  stats: StatsRes = {};
  cards: DashboardCard[] = [];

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

    try {
      this.stats = await this.statService.get();
      this.cards = this.buildCards();
    } catch (e: any) {
      this.loadError = typeof e === 'string' ? e : 'The dashboard figures could not be loaded.';
    } finally {
      this.isLoading = false;
    }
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
