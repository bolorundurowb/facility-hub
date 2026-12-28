import { Component, ChangeDetectionStrategy } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { Router } from '@angular/router';
import { AuthService } from '../services';
import { getUserDisplayName } from '../utils';
import {
  cilChartLine,
  cilExitToApp,
  cilUser,
} from '@coreui/icons';

@Component({
    selector: 'fh-public',
    template: `
    <c-navbar colorScheme="light" expand="lg" class="bg-dark">
      <c-container fluid>
        <a cNavbarBrand routerLink="/">
          <img class="brand-logo public-logo" src="/assets/logo/white-transparent.svg" alt="Facility Hub"/>
          <span class="align-middle ms-2 text-light">Facility Hub</span>
        </a>
        <c-navbar-nav class="d-flex">
          @if (!isLoggedIn) {
            <c-nav-item>
              <div class="d-grid gap-2 d-md-flex justify-content-md-end">
                <button
                  cButton
                  color="light"
                  (click)="goToLogin()">
                  Sign in
                </button>
                <button
                  cButton
                  color="primary"
                  (click)="goToRegister()">
                  Get started
                </button>
              </div>
            </c-nav-item>
          }
          @if (isLoggedIn) {
            <c-dropdown variant="nav-item" [popper]="false">
              <a cDropdownToggle cNavLink class="text-light">
                {{ displayName }}
              </a>
              <ul cDropdownMenu>
                <li>
                  <button
                    cDropdownItem
                    (click)="goToDashboard()">
                    <svg [cIcon]="icons.cilChartLine" size="sm" aria-hidden="true"></svg>
                    Dashboard
                  </button>
                </li>
                <li>
                  <button
                    cDropdownItem
                    (click)="goToProfile()">
                    <svg [cIcon]="icons.cilUser" size="sm" aria-hidden="true"></svg>
                    Profile
                  </button>
                </li>
                <li>
                  <button
                    cDropdownItem
                    (click)="signOut()">
                    <svg [cIcon]="icons.cilExitToApp" size="sm" aria-hidden="true"></svg>
                    Sign out
                  </button>
                </li>
              </ul>
            </c-dropdown>
          }
        </c-navbar-nav>
      </c-container>
    </c-navbar>

    <router-outlet></router-outlet>
    `,
    styles: `
    .public-logo {
      margin-top: -1rem;
      margin-bottom: -1rem;
    }
    `,
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class PublicComponent {
  isLoggedIn = false;
  user: any;
  displayName = '';
  icons = { cilChartLine, cilUser, cilExitToApp };

  constructor(title: Title, private router: Router, private authService: AuthService) {
    title.setTitle('Home | Facility Hub');

    this.isLoggedIn = authService.isLoggedIn();
    this.user = authService.getUser();
    this.displayName = getUserDisplayName(this.user) || 'Account';
  }

  async goToLogin() {
    await this.router.navigate([ 'auth', 'login' ]);
  }

  async goToRegister() {
    await this.router.navigate([ 'auth', 'register' ]);
  }

  async goToDashboard() {
    await this.router.navigate([ 'dashboard' ]);
  }

  async goToProfile() {
    await this.router.navigate([ 'dashboard', 'profile' ]);
  }

  signOut() {
    this.authService.logout();
    location.reload();
  }
}
