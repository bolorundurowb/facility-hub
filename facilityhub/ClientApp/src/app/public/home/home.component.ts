import { Component, ChangeDetectionStrategy } from '@angular/core';

@Component({
    selector: 'fh-home',
    templateUrl: './home.component.html',
    styleUrl: './home.component.scss',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class HomeComponent {
}
