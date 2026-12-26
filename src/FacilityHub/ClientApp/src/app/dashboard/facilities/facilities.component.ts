import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { FacilitiesService, NotificationService } from '../../services';
import { Router } from '@angular/router';
import { Title } from '@angular/platform-browser';
import { getLayers } from '../../utils';
import * as Leaflet from 'leaflet';
import { cilPlus } from '@coreui/icons';
import { FacilityRole, FacilitySummary } from '../../models';

interface NewFacilityPayload {
  name?: string;
  address?: string;
  location?: {
    longitude?: number;
    latitude?: number;
  };
}

@Component({
    selector: 'fh-dashboard-facilities',
    templateUrl: './facilities.component.html',
    styleUrl: './facilities.component.scss',
    changeDetection: ChangeDetectionStrategy.Eager,
    standalone: false
})
export class FacilitiesComponent implements OnInit {
  isLoading = true;
  facilities: FacilitySummary[] = [];
  icons = { cilPlus };

  search = '';
  role: FacilityRole | '' = '';
  page = 1;
  pageSize = 10;
  totalCount = 0;

  isNewModalVisible = false;
  isCreatingFacility = false;
  newFacilityPayload: NewFacilityPayload = {};
  newFacilityMapLayers: Leaflet.Layer[] = [];

  hasError = false;
  errorMessage: string | undefined;

  constructor(title: Title, private facilitiesService: FacilitiesService, private router: Router, private notificationService: NotificationService) {
    title.setTitle('Facilities | Facility Hub');
  }

  get pageCount(): number {
    return Math.max(1, Math.ceil(this.totalCount / this.pageSize));
  }

  get hasFilters(): boolean {
    return !!this.search.trim() || !!this.role;
  }

  async ngOnInit() {
    await this.loadFacilities();
  }

  async loadFacilities() {
    this.isLoading = true;

    try {
      const result = await this.facilitiesService.getAll({
        page: this.page,
        pageSize: this.pageSize,
        search: this.search.trim() || undefined,
        role: this.role || undefined
      });

      this.facilities = result.items;
      this.totalCount = result.totalCount;
      this.page = result.page;
    } finally {
      this.isLoading = false;
    }
  }

  async applyFilters() {
    this.page = 1;
    await this.loadFacilities();
  }

  async clearFilters() {
    this.search = '';
    this.role = '';
    this.page = 1;
    await this.loadFacilities();
  }

  async goToPage(page: number) {
    if (page < 1 || page > this.pageCount || page === this.page) {
      return;
    }

    this.page = page;
    await this.loadFacilities();
  }

  async goToDetails(facilityId: string) {
    await this.router.navigate([ 'dashboard', 'facilities', facilityId ]);
  }

  getMapOptions(facility: FacilitySummary): Leaflet.MapOptions {
    return {
      layers: [
        ...getLayers(),
        new Leaflet.Marker(
          new Leaflet.LatLng(facility.location!.latitude, facility.location!.longitude),
          {
            icon: new Leaflet.Icon({
              iconSize: [ 50, 50 ],
              iconAnchor: [ 0, 0 ],
              iconUrl: 'assets/icons/marker.png',
            })
          })
      ],
      zoom: 10,
      center: new Leaflet.LatLng(facility.location!.latitude, facility.location!.longitude)
    };
  }

  showNewFacilityModal() {
    this.isNewModalVisible = true;
    this.newFacilityMapLayers = getLayers();
  }

  dismissNewFacilityModal() {
    if (this.isCreatingFacility) {
      return;
    }

    this.isNewModalVisible = false;
    this.newFacilityPayload = {};
  }

  async createFacility() {
    this.isCreatingFacility = true;

    try {
      await this.facilitiesService.create(this.newFacilityPayload);

      this.isNewModalVisible = false;
      this.newFacilityPayload = {};
      this.page = 1;

      this.notificationService.showSuccess('Facility successfully created');
      await this.loadFacilities();
    } catch (e: any) {
      this.errorMessage = e;
      this.hasError = true;
    } finally {
      this.isCreatingFacility = false;
    }
  }

  getNewFacilityMapOptions(): Leaflet.MapOptions {
    return {
      maxZoom: 18,
      minZoom: 3,
      zoom: 15,
      center: new Leaflet.LatLng(7.2008237, 5.5532686) // my hometown
    };
  };

  mapClicked(event: any) {
    const alreadyHasMarker = this.newFacilityMapLayers.some(x => x instanceof Leaflet.Marker);

    if (alreadyHasMarker) {
      return;
    }

    const marker = new Leaflet.Marker(
      event.latlng,
      {
        draggable: true,
        icon: new Leaflet.Icon({
          iconSize: [ 50, 50 ],
          iconAnchor: [ 0, 0 ],
          iconUrl: 'assets/icons/marker.png',
        })
      });
    marker.on('dragend', (dragEvent) => {
      const latLng: Leaflet.LatLng = dragEvent.target._latlng;
      this.newFacilityPayload.location = {
        longitude: latLng.lng,
        latitude: latLng.lat
      };
    });
    this.newFacilityMapLayers = [ ...this.newFacilityMapLayers, marker ];
  }
}
