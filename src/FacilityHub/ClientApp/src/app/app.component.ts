import { Component, ChangeDetectionStrategy } from '@angular/core';
import { IconSetService } from '@coreui/icons-angular';
import { freeSet, brandSet } from '@coreui/icons';

@Component({
    selector: 'fh-root',
    template: `
    <fh-notifications></fh-notifications>
    <router-outlet></router-outlet>
  `,
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class AppComponent {
  constructor(public iconSet: IconSetService) {
    iconSet.icons = { ...freeSet, ...brandSet };
  }
}
