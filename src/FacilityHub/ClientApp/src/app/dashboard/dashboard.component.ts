import { AfterViewInit, Component, HostListener, ViewChild, ChangeDetectionStrategy } from '@angular/core';
import { INavData, SidebarComponent } from '@coreui/angular';
import { Router } from '@angular/router';
import { AuthService } from '../services';
import { getUserDisplayName } from '../utils';
import { cilExitToApp, cilUser } from '@coreui/icons';

@Component({
    selector: 'fh-dashboard',
    templateUrl: './dashboard.component.html',
    styleUrl: './dashboard.component.scss',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class DashboardComponent implements AfterViewInit {
  sidebarLinks: INavData[] = [
    {
      name: 'Dashboard',
      url: '/dashboard/home',
      iconComponent: { name: 'cil-chart-line' }
    },
    {
      name: 'Facilities',
      url: '/dashboard/facilities',
      iconComponent: { name: 'cil-bank' }
    },
    {
      name: 'Issues',
      url: '/dashboard/issues',
      iconComponent: { name: 'cil-bell-exclamation' }
    },
    {
      name: 'Profile',
      url: '/dashboard/profile',
      iconComponent: { name: 'cil-user' }
    },
  ];
  icons = { cilExitToApp, cilUser };
  displayName = '';
  @ViewChild('sidebar') sidebar!: SidebarComponent;

  constructor(private authService: AuthService, private router: Router) {
    this.displayName = getUserDisplayName(this.authService.getUser()) || 'Account';
  }

  ngAfterViewInit() {
    this.updateSidebarVisibility();
  }

  @HostListener('window:resize')
  onResize() {
    this.updateSidebarVisibility();
  }

  async goToProfile() {
    await this.router.navigate([ 'dashboard', 'profile' ]);
  }

  signOut() {
    this.authService.logout();
    void this.router.navigate([ '/' ]);
  }

  private updateSidebarVisibility() {
    if (!this.sidebar) {
      return;
    }

    this.sidebar.sidebarState.visible = window.innerWidth >= 992;
  }
}
