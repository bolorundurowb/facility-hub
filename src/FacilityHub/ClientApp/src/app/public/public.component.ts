import { Component, ChangeDetectionStrategy } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { AuthService } from '../services';
import { getUserDisplayName } from '../utils';

@Component({
    selector: 'fh-public',
    template: `
    <header class="site-header">
      <div class="bar">
        <a class="brand" routerLink="/">
          <fh-logo [size]="36" [textSize]="20"></fh-logo>
        </a>
        <nav class="sections" aria-label="Sections">
          <a href="#roles">Who it is for</a>
          <a href="#how">How it works</a>
          <a href="#features">Features</a>
        </nav>
        <div class="actions">
          <fh-theme-switcher></fh-theme-switcher>
          @if (isLoggedIn) {
            <a class="fh-btn account" routerLink="/dashboard/profile" title="Profile">
              <fh-icon name="user" [size]="18"></fh-icon>
              <span class="account-name">{{ displayName }}</span>
            </a>
            <a class="fh-btn fh-btn-primary" routerLink="/dashboard">Dashboard</a>
            <button class="fh-icon-btn" type="button" aria-label="Sign out" title="Sign out" (click)="signOut()">
              <fh-icon name="sign-out"></fh-icon>
            </button>
          } @else {
            <a class="fh-btn" routerLink="/auth/login">Sign in</a>
            <a class="fh-btn fh-btn-primary" routerLink="/auth/register">Get started</a>
          }
        </div>
      </div>
    </header>

    <router-outlet></router-outlet>

    <footer class="site-footer">
      <div class="bar">
        <span>Facility Hub</span>
        <span>Open source under AGPL-3.0</span>
      </div>
    </footer>
    `,
    styles: `
    :host {
      display: block;
      min-height: 100vh;
      background: var(--fh-surface);
      color: var(--fh-text);
      font-family: var(--fh-font-family-landing);
      --fh-font-family: var(--fh-font-family-landing);
      --fh-font-family-heading: var(--fh-font-family-landing);
    }

    .site-header {
      background: var(--fh-hero);
    }

    .bar {
      max-width: 1160px;
      margin: 0 auto;
      box-sizing: border-box;
      padding: var(--fh-space-3) clamp(16px, 4vw, 32px);
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
    }

    .brand {
      color: var(--fh-text);
      text-decoration: none;
    }

    .sections {
      display: flex;
      flex-wrap: wrap;
      gap: var(--fh-space-1);

      a {
        display: inline-flex;
        align-items: center;
        min-height: var(--fh-control-height);
        padding: 0 12px;
        font-size: var(--fh-font-size-body);
        font-weight: 500;
        color: var(--fh-text-2);
        text-decoration: none;

        &:hover {
          color: var(--fh-accent);
        }
      }
    }

    .actions {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 10px;
    }

    .account {
      max-width: 220px;
    }

    .account-name {
      overflow: hidden;
      text-overflow: ellipsis;
    }

    .fh-icon-btn {
      color: var(--fh-text-2);
    }

    .site-footer {
      border-top: 1px solid var(--fh-border);

      .bar {
        padding-top: var(--fh-space-4);
        padding-bottom: var(--fh-space-4);
        font-size: var(--fh-font-size-control);
        color: var(--fh-muted);
      }
    }
    `,
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class PublicComponent {
  isLoggedIn = false;
  user: any;
  displayName = '';

  constructor(title: Title, private authService: AuthService) {
    title.setTitle('Home | Facility Hub');

    this.isLoggedIn = authService.isLoggedIn();
    this.user = authService.getUser();
    this.displayName = getUserDisplayName(this.user) || 'Account';
  }

  signOut() {
    this.authService.logout();
    location.reload();
  }
}
