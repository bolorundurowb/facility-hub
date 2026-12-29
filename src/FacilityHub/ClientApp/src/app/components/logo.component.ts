import { ChangeDetectionStrategy, Component, Input } from '@angular/core';
import { ThemeService } from '../services/theme.service';

@Component({
  selector: 'fh-logo',
  template: `
    <img [src]="light || theme.isDark() ? '/assets/logo/white-transparent.svg' : '/assets/logo/main-transparent.svg'"
         alt="" [style.height.px]="size">
    <span class="name" [style.font-size.px]="textSize">Facility Hub</span>
  `,
  styles: [ `
    :host { display: inline-flex; align-items: center; gap: 10px; }
    /* The mark is taller than it is wide, so size sets the height and the width follows. */
    img { display: block; width: auto; }
    .name { font-family: var(--fh-font-family-heading); font-weight: 600; }
  ` ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: false
})
export class LogoComponent {
  @Input() size = 32;
  @Input() textSize = 18;
  // Use the white logo whatever the theme, for dark panels.
  @Input() light = false;

  constructor(public theme: ThemeService) {
  }
}
