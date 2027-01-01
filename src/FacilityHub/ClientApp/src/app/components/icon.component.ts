import { ChangeDetectionStrategy, Component, Input } from '@angular/core';

// Outline icons drawn for the redesign, on a 24 by 24 grid.
export const FH_ICONS = {
  'alert': 'M12 9v4M12 17v0M10.3 3.9L2.5 18a2 2 0 001.7 3h15.6a2 2 0 001.7-3L13.7 3.9a2 2 0 00-3.4 0z',
  'arrow-left': 'M19 12H5M11 6l-6 6 6 6',
  'arrow-right': 'M5 12h14M13 6l6 6-6 6',
  'building': 'M4 21V5l8-2v18M12 9h8v12M8 8v0M8 12v0M8 16v0M16 13v0M16 17v0M3 21h18',
  'check': 'M5 12l5 5 9-10',
  'close': 'M6 6l12 12M18 6L6 18',
  'copy': 'M9 9h11v11H9zM5 15H4V4h11v1',
  'download': 'M12 4v12M7 11l5 5 5-5M4 20h16',
  'file': 'M14 3H6v18h12V7zM14 3v4h4M9 13h6M9 17h6',
  'home': 'M3 12l9-8 9 8M5 10v10h14V10',
  'info': 'M12 21a9 9 0 100-18 9 9 0 000 18zM12 11v5M12 8v0',
  'map-pin': 'M12 21s7-6.2 7-11a7 7 0 10-14 0c0 4.8 7 11 7 11zM12 12a2 2 0 100-4 2 2 0 000 4z',
  'minus': 'M5 12h14',
  'monitor': 'M4 4h16a1 1 0 011 1v10a1 1 0 01-1 1H4a1 1 0 01-1-1V5a1 1 0 011-1zM8 20h8M12 16v4',
  'moon': 'M21 12.8A9 9 0 1111.2 3a7 7 0 009.8 9.8z',
  'plus': 'M12 5v14M5 12h14',
  'sign-out': 'M9 21H5V3h4M16 17l5-5-5-5M21 12H9',
  'sun': 'M12 16a4 4 0 100-8 4 4 0 000 8zM12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4',
  'tools': 'M14 6a5 5 0 01-6 6L3 17l4 4 5-5a5 5 0 006-6l-3 3-4-4 3-3z',
  'trash': 'M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13',
  'upload': 'M12 16V4M7 9l5-5 5 5M4 20h16',
  'user': 'M20 21a8 8 0 00-16 0M12 11a4 4 0 100-8 4 4 0 000 8z',
} as const;

export type FhIconName = keyof typeof FH_ICONS;

@Component({
  selector: 'fh-icon',
  template: `
    <svg aria-hidden="true" [attr.width]="size" [attr.height]="size" viewBox="0 0 24 24" fill="none"
         stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">
      <path [attr.d]="path"></path>
    </svg>
  `,
  styles: [ ':host { display: inline-flex; flex: none; }' ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: false
})
export class IconComponent {
  @Input({ required: true }) name!: FhIconName;
  @Input() size = 20;

  get path() {
    return FH_ICONS[this.name];
  }
}
