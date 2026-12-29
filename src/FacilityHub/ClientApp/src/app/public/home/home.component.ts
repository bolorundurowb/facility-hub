import { Component, ChangeDetectionStrategy } from '@angular/core';
import { FhIconName } from '../../components';

interface Role {
  icon: FhIconName;
  title: string;
  summary: string;
  points: string[];
}

interface Feature {
  icon: FhIconName;
  title: string;
  text: string;
}

@Component({
    selector: 'fh-home',
    templateUrl: './home.component.html',
    styleUrl: './home.component.scss',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class HomeComponent {
  readonly roles: Role[] = [
    {
      icon: 'building',
      title: 'Owners',
      summary: 'See everything you own at a glance.',
      points: [
        'Add each property with its address and map location',
        'Keep affidavits and agreements with the property',
        'Know who rents what, and until when',
      ],
    },
    {
      icon: 'user',
      title: 'Managers',
      summary: 'Stay on top of the properties you look after.',
      points: [
        'Invite tenants by email',
        'Validate issues and schedule repairs',
        'Record the repairer and notes for every step',
      ],
    },
    {
      icon: 'alert',
      title: 'Tenants',
      summary: 'Get problems fixed without the back-and-forth.',
      points: [
        'Report an issue in a minute',
        'Attach photos or video as evidence',
        'Confirm when the repair is done',
      ],
    },
  ];

  readonly steps = [
    { title: 'Filed', text: 'The tenant reports what happened, where and when.' },
    { title: 'Validated', text: 'The manager confirms the problem, or marks it as a duplicate.' },
    { title: 'Repair scheduled', text: 'A repairer is assigned, with a name and phone number.' },
    { title: 'Repaired', text: 'The manager records that the work is done.' },
    { title: 'Closed', text: 'The tenant confirms it is fixed to their satisfaction.' },
  ];

  readonly features: Feature[] = [
    {
      icon: 'map-pin',
      title: 'Properties on the map',
      text: 'Drop a pin when you add a facility and find it again by name, address or location.',
    },
    {
      icon: 'upload',
      title: 'Documents where you need them',
      text: 'Store tenancy agreements, affidavits and tenant information sheets against the facility they belong to.',
    },
    {
      icon: 'user',
      title: 'Tenancy records',
      text: 'Start and end dates, rent payment date and contact details for every tenant.',
    },
    {
      icon: 'info',
      title: 'A full activity log',
      text: 'Every status change on an issue is logged with the time and the manager\u2019s notes.',
    },
    {
      icon: 'copy',
      title: 'Evidence on every issue',
      text: 'Photos, video and proof of refund sit with the issue they relate to.',
    },
    {
      icon: 'check',
      title: 'Open source',
      text: 'Facility Hub is open source under AGPL-3.0, so you can inspect it and host it yourself.',
    },
  ];
}
