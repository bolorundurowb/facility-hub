import { ChangeDetectionStrategy, Component, Input } from '@angular/core';
import { ThemeMode, ThemeService } from '../services/theme.service';
import { FhIconName } from './icon.component';

interface ThemeOption {
  mode: ThemeMode;
  icon: FhIconName;
  label: string;
  title: string;
}

@Component({
  selector: 'fh-theme-switcher',
  template: `
    @if (compact) {
      <button class="fh-icon-btn" type="button" [attr.aria-label]="compactLabel" (click)="theme.nextMode()">
        <fh-icon [name]="current.icon"></fh-icon>
      </button>
    } @else {
      <div class="group" role="radiogroup" aria-label="Theme">
        @for (option of options; track option.mode) {
          <button class="option" type="button" role="radio" [attr.aria-checked]="theme.mode() === option.mode"
                  [attr.aria-label]="option.label" [title]="option.title" (click)="theme.setMode(option.mode)">
            <fh-icon [name]="option.icon" [size]="18"></fh-icon>
          </button>
        }
      </div>
    }
  `,
  styles: [ `
    :host { display: inline-flex; }
    .group {
      display: flex;
      box-sizing: border-box;
      height: var(--fh-control-height);
      border: 1px solid var(--fh-border-strong);
      border-radius: var(--fh-radius-control);
      background: var(--fh-field);
    }
    .option {
      width: 44px;
      height: 42px;
      padding: 0;
      border: 0;
      border-radius: var(--fh-radius-control);
      background: none;
      color: var(--fh-muted);
      cursor: pointer;
      display: flex;
      align-items: center;
      justify-content: center;
    }
    .option:hover { background: var(--fh-raised); }
    .option[aria-checked='true'] { background: var(--fh-tint); color: var(--fh-accent); }
  ` ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: false
})
export class ThemeSwitcherComponent {
  // A single button that cycles through the modes, for narrow headers.
  @Input() compact = false;

  readonly options: ThemeOption[] = [
    { mode: 'light', icon: 'sun', label: 'Light theme', title: 'Light' },
    { mode: 'dark', icon: 'moon', label: 'Dark theme', title: 'Dark' },
    { mode: 'system', icon: 'monitor', label: 'Match system theme', title: 'System' },
  ];

  constructor(public theme: ThemeService) {
  }

  get current() {
    return this.options.find(o => o.mode === this.theme.mode()) ?? this.options[2];
  }

  get compactLabel() {
    return `Theme: ${this.current.title}. Change theme`;
  }
}
