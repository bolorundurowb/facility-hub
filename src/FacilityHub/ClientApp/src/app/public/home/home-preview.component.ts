import { Component, ChangeDetectionStrategy } from '@angular/core';

// A static picture of a facility and an issue for the landing page hero, not live data.
@Component({
    selector: 'fh-home-preview',
    templateUrl: './home-preview.component.html',
    styleUrl: './home-preview.component.scss',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class HomePreviewComponent {
  readonly progress = [ true, true, true, false, false ];

  readonly timeline = [
    { label: 'Repair scheduled with Musa Ibrahim', time: 'Today, 2:10 pm' },
    { label: 'Validated by Ada Okafor', time: 'Today, 9:21 am' },
    { label: 'Reported by Tunde Bello', time: 'Today, 9:20 am' },
  ];
}
