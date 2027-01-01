import { ChangeDetectionStrategy, Component } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../services';
import { getUserDisplayName } from '../utils';
import { FhIconName } from '../components/icon.component';

interface NavLink {
  name: string;
  url: string;
  icon: FhIconName;
}

@Component({
  selector: 'fh-dashboard',
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class DashboardComponent {
  readonly links: NavLink[] = [
    { name: 'Dashboard', url: '/dashboard/home', icon: 'home' },
    { name: 'Facilities', url: '/dashboard/facilities', icon: 'building' },
    { name: 'Issues', url: '/dashboard/issues', icon: 'alert' },
    { name: 'Contractors', url: '/dashboard/contractors', icon: 'tools' },
    { name: 'Profile', url: '/dashboard/profile', icon: 'user' },
  ];

  constructor(private authService: AuthService, private router: Router) {
  }

  get displayName() {
    return getUserDisplayName(this.authService.getUser()) || 'Account';
  }

  get emailAddress(): string {
    return (this.authService.getUser()?.emailAddress ?? '').trim();
  }

  get initials() {
    const user = this.authService.getUser();
    const parts = [ user?.firstName, user?.lastName ]
      .map(part => (part ?? '').trim())
      .filter(part => part && part.toLowerCase() !== 'null');
    const source = parts.length ? parts : [ this.displayName ];
    return source.map(part => part[0]).join('').slice(0, 2).toUpperCase();
  }

  signOut() {
    this.authService.logout();
    void this.router.navigate([ '/' ]);
  }
}
