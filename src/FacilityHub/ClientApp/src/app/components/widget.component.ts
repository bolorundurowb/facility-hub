import { Component, Input, ChangeDetectionStrategy } from '@angular/core';

@Component({
    selector: 'fh-widget',
    template: `
    <a class="widget" [routerLink]="link">
      <div class="title">
        {{ title }}
      </div>
      <div class="value">
        {{ value }}
      </div>
    </a>
  `,
    styles: `
    .widget {
      display: block;
      height: 8.75rem;
      width: 100%;
      border-radius: var(--fh-radius-card);
      padding: var(--fh-space-3);
      margin: var(--fh-space-3) 0;
      background-color: var(--fh-colour-surface);
      border: 1px solid var(--fh-colour-border);
      color: var(--fh-colour-text);
      text-decoration: none;
    }

    .widget:hover,
    .widget:focus-visible {
      border-color: var(--fh-colour-primary);
    }

    .widget .title {
      font-size: var(--fh-font-size-section-title);
    }

    .widget .value {
      font-weight: bolder;
      text-align: end;
      margin-top: var(--fh-space-1);
      font-size: 3rem;
      color: var(--fh-colour-primary);
    }
  `,
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class WidgetComponent {
  @Input() title?: string;
  @Input() value: any;
  @Input() link = '/dashboard';
}
