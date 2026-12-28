import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { FacilitiesService, NotificationService } from '../../services';
import { Title } from '@angular/platform-browser';
import { createMarker, getLayers } from '../../utils';
import * as Leaflet from 'leaflet';
import { cilPlus } from '@coreui/icons';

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
  loadError: string | undefined;
  facilities: any[] = [];
  icons = { cilPlus };

  isNewModalVisible = false;
  isCreatingFacility = false;
  newFacilityPayload: NewFacilityPayload = {};
  newFacilityMapLayers: Leaflet.Layer[] = [];
  newFacilityMap?: Leaflet.Map;
  newFacilityMarker?: Leaflet.Marker;

  hasError = false;
  errorMessage: string | undefined;

  constructor(title: Title, private facilitiesService: FacilitiesService, private notificationService: NotificationService) {
    title.setTitle('Facilities | Facility Hub');
  }

  async ngOnInit() {
    await this.load();
  }

  async load() {
    this.isLoading = true;
    this.loadError = undefined;

    try {
      this.facilities = await this.facilitiesService.getAll();
    } catch (e: any) {
      this.loadError = typeof e === 'string' ? e : 'Facilities could not be loaded.';
    } finally {
      this.isLoading = false;
    }
  }

  getMapOptions(facility: any): Leaflet.MapOptions {
    return {
      layers: [
        ...getLayers(),
        createMarker(facility.location.latitude, facility.location.longitude)
      ],
      zoom: 15,
      center: new Leaflet.LatLng(facility.location.latitude, facility.location.longitude)
    };
  }

  onPreviewMapReady(map: Leaflet.Map, facility: any) {
    setTimeout(() => {
      if (!map.getContainer()?.isConnected) {
        return;
      }

      map.invalidateSize();
      map.setView([ facility.location.latitude, facility.location.longitude ], 15);
    });
  }

  showNewFacilityModal() {
    this.hasError = false;
    this.errorMessage = undefined;
    this.newFacilityPayload = {};
    this.newFacilityMarker = undefined;
    this.newFacilityMapLayers = getLayers();
    this.isNewModalVisible = true;
  }

  onAddFacilityModalVisibleChange(visible: boolean) {
    if (visible) {
      setTimeout(() => this.newFacilityMap?.invalidateSize(), 300);
    }
  }

  onNewFacilityMapReady(map: Leaflet.Map) {
    this.newFacilityMap = map;
    setTimeout(() => map.invalidateSize(), 300);
  }

  dismissNewFacilityModal() {
    if (this.isCreatingFacility) {
      return;
    }

    this.isNewModalVisible = false;
    this.newFacilityPayload = {};
    this.newFacilityMarker = undefined;
    this.newFacilityMapLayers = [];
    this.hasError = false;
    this.errorMessage = undefined;
  }

  async createFacility() {
    this.isCreatingFacility = true;

    try {
      const response = await this.facilitiesService.create(this.newFacilityPayload);
      this.facilities.push(response);

      this.isNewModalVisible = false;
      this.newFacilityPayload = {};
      this.newFacilityMarker = undefined;
      this.newFacilityMapLayers = [];

      this.notificationService.showSuccess('Facility created successfully');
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
      center: new Leaflet.LatLng(7.2008237, 5.5532686)
    };
  }

  mapClicked(event: any) {
    const latLng: Leaflet.LatLng = event.latlng;
    this.storeLocation(latLng);

    if (this.newFacilityMarker) {
      this.newFacilityMarker.setLatLng(latLng);
      return;
    }

    const marker = createMarker(latLng.lat, latLng.lng, true);
    marker.on('dragend', (dragEvent) => {
      this.storeLocation(dragEvent.target.getLatLng());
    });
    this.newFacilityMarker = marker;
    this.newFacilityMapLayers = [ ...this.newFacilityMapLayers, marker ];
  }

  private storeLocation(latLng: Leaflet.LatLng) {
    this.newFacilityPayload.location = {
      longitude: latLng.lng,
      latitude: latLng.lat
    };
  }
}
