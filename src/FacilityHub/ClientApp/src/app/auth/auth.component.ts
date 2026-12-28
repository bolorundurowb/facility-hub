import { Component, ChangeDetectionStrategy } from '@angular/core';

@Component({
    selector: 'fh-auth',
    template: `
    <div class="container">
      <div class="box">
        <div class="logo">
          <img src="/assets/logo/main-transparent.svg" alt="Facility Hub"/>
        </div>
        <router-outlet></router-outlet>
      </div>
    </div>
  `,
    styleUrl: './auth.component.scss',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class AuthComponent {
}
