import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'fh-auth',
  template: `
    <aside class="panel">
      <a class="brand" routerLink="/">
        <fh-logo [light]="true" [size]="36" [textSize]="20"></fh-logo>
      </a>
      <p class="tagline">Facilities, tenancies and maintenance issues in one place.</p>
    </aside>
    <main class="form-area">
      <div class="theme">
        <fh-theme-switcher></fh-theme-switcher>
      </div>
      <div class="form-box">
        <router-outlet></router-outlet>
      </div>
    </main>
  `,
  styleUrl: './auth.component.scss',
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false
})
export class AuthComponent {
}
