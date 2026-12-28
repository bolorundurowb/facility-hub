import { Component, OnDestroy, OnInit, ChangeDetectionStrategy } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { FacilitiesService, NotificationService } from '../../services';
import { Title } from '@angular/platform-browser';
import { createMarker, getLayers, styleMap } from '../../utils';
import * as Leaflet from 'leaflet';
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
export class FacilitiesComponent implements OnInit, OnDestroy {
  isLoading = true;
  loadError: string | undefined;
  facilities: FacilitySummary[] = [];

  search = '';
  role: FacilityRole | '' = '';
  page = 1;
  pageSize = 10;
  totalCount = 0;

  isNewModalVisible = false;
  isCreatingFacility = false;
  newFacilityPayload: NewFacilityPayload = {};
  newFacilityMapLayers: Leaflet.Layer[] = [];
  newFacilityMap?: Leaflet.Map;
  newFacilityMarker?: Leaflet.Marker;

  hasError = false;
  errorMessage: string | undefined;

  private searchTimer?: ReturnType<typeof setTimeout>;

  constructor(title: Title, private facilitiesService: FacilitiesService, private notificationService: NotificationService,
    private route: ActivatedRoute, private router: Router) {
    title.setTitle('Facilities | Facility Hub');
  }

  get pageCount(): number {
    return Math.max(1, Math.ceil(this.totalCount / this.pageSize));
  }

  get hasFilters(): boolean {
    return !!this.search.trim() || !!this.role;
  }

  async ngOnInit() {
    // The dashboard's New facility action links here with ?new=true so the form opens straight away.
    if (this.route.snapshot.queryParamMap.get('new') === 'true') {
      this.showNewFacilityModal();
      void this.router.navigate([], { relativeTo: this.route, queryParams: {}, replaceUrl: true });
    }

    await this.load();
  }

  ngOnDestroy() {
    clearTimeout(this.searchTimer);
  }

  async load() {
    this.isLoading = true;
    this.loadError = undefined;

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
    } catch (e: any) {
      this.facilities = [];
      this.loadError = typeof e === 'string' ? e : 'Facilities could not be loaded.';
    } finally {
      this.isLoading = false;
    }
  }

  onSearchChange() {
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => this.applyFilters(), 400);
  }

  async applyFilters() {
    clearTimeout(this.searchTimer);
    this.page = 1;
    await this.load();
  }

  async clearFilters() {
    clearTimeout(this.searchTimer);
    this.search = '';
    this.role = '';
    this.page = 1;
    await this.load();
  }

  async goToPage(page: number) {
    if (page < 1 || page > this.pageCount || page === this.page) {
      return;
    }

    this.page = page;
    await this.load();
  }

  getMapOptions(facility: FacilitySummary): Leaflet.MapOptions {
    return {
      layers: [
        ...getLayers(),
        createMarker(facility.location!.latitude, facility.location!.longitude)
      ],
      zoom: 15,
      center: new Leaflet.LatLng(facility.location!.latitude, facility.location!.longitude)
    };
  }

  onPreviewMapReady(map: Leaflet.Map, facility: FacilitySummary) {
    styleMap(map);
    setTimeout(() => {
      if (!map.getContainer()?.isConnected) {
        return;
      }

      map.invalidateSize();
      map.setView([ facility.location!.latitude, facility.location!.longitude ], 15);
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
    styleMap(map);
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
      await this.facilitiesService.create(this.newFacilityPayload);

      this.isNewModalVisible = false;
      this.newFacilityPayload = {};
      this.newFacilityMarker = undefined;
      this.newFacilityMapLayers = [];
      this.page = 1;

      this.notificationService.showSuccess('Facility created successfully');
      await this.load();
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
