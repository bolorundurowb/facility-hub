import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ThemeMode, ThemeService } from '../services/theme.service';
import { FhIconName } from './icon.component';

const MODES: { mode: ThemeMode; icon: FhIconName; name: string }[] = [
  { mode: 'light', icon: 'sun', name: 'Light' },
  { mode: 'dark', icon: 'moon', name: 'Dark' },
  { mode: 'system', icon: 'monitor', name: 'System' },
];

@Component({
  selector: 'fh-theme-switcher',
  template: `
    <button class="fh-icon-btn" type="button" [attr.aria-label]="label" [title]="label" (click)="theme.nextMode()">
      <fh-icon [name]="current.icon"></fh-icon>
    </button>
  `,
  styles: [ `:host { display: inline-flex; }` ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: false
})
export class ThemeSwitcherComponent {
  constructor(public theme: ThemeService) {
  }

  get current() {
    return MODES.find(m => m.mode === this.theme.mode()) ?? MODES[2];
  }

  get label() {
    const next = MODES[(MODES.indexOf(this.current) + 1) % MODES.length];
    return `Theme: ${this.current.name}. Switch to ${next.name}`;
  }
}
