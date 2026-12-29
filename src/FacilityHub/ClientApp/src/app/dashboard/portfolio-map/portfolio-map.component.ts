import { ChangeDetectionStrategy, ChangeDetectorRef, Component, NgZone, OnInit, ViewEncapsulation } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { ButtonDirective, CalloutComponent, ContainerComponent, HeaderComponent, SpinnerComponent } from '@coreui/angular';
import { LeafletModule } from '@bluehalo/ngx-leaflet';
import * as Leaflet from 'leaflet';
import { FacilityPortfolioEntry } from '../../models';
import { FacilitiesService } from '../../services';
import { getLayers } from '../../utils';

@Component({
  selector: 'fh-portfolio-map',
  templateUrl: './portfolio-map.component.html',
  styleUrl: './portfolio-map.component.scss',
  imports: [RouterLink, LeafletModule, ButtonDirective, CalloutComponent, ContainerComponent, HeaderComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  encapsulation: ViewEncapsulation.None
})
export class PortfolioMapComponent implements OnInit {
  isLoading = true;
  loadError: string | undefined;
  locatedFacilities: FacilityPortfolioEntry[] = [];
  missingLocations: FacilityPortfolioEntry[] = [];
  selectedFacility: FacilityPortfolioEntry | undefined;
  mapLayers: Leaflet.Layer[] = [];
  mapOptions: Leaflet.MapOptions = { center: [7.2, 5.55], zoom: 5, maxZoom: 18 };
  private map?: Leaflet.Map;

  constructor(title: Title, private facilitiesService: FacilitiesService, private zone: NgZone,
              private changeDetector: ChangeDetectorRef) {
    title.setTitle('Portfolio map | Facility Hub');
  }

  async ngOnInit() {
    await this.load();
  }

  async load() {
    this.isLoading = true;
    this.loadError = undefined;
    this.selectedFacility = undefined;
    this.locatedFacilities = [];
    this.missingLocations = [];
    this.mapLayers = [];
    this.map = undefined;

    try {
      const facilities = await this.facilitiesService.getPortfolio();
      this.locatedFacilities = facilities.filter(facility => !!facility.location);
      this.missingLocations = facilities.filter(facility => !facility.location);
      this.mapLayers = [...getLayers(), ...this.locatedFacilities.map(facility => this.createPin(facility))];
    } catch (e: any) {
      this.loadError = typeof e === 'string' ? e : 'The portfolio map could not be loaded.';
    } finally {
      this.isLoading = false;
    }
  }

  onMapReady(map: Leaflet.Map) {
    this.map = map;
    const bounds = Leaflet.latLngBounds(this.locatedFacilities.map(facility => this.coordinates(facility)));
    map.fitBounds(bounds, { padding: [32, 32], maxZoom: 15 });
  }

  selectFacility(facility: FacilityPortfolioEntry, centreMap = false) {
    this.selectedFacility = facility;
    if (centreMap) {
      this.map?.panTo(this.coordinates(facility));
    }
  }

  issueCountLabel(facility: FacilityPortfolioEntry): string {
    return `${facility.openIssueCount} open ${facility.openIssueCount === 1 ? 'issue' : 'issues'}`;
  }

  private createPin(facility: FacilityPortfolioEntry): Leaflet.Marker {
    const count = facility.openIssueCount;
    const label = `${facility.name}, ${this.issueCountLabel(facility)}`;
    const icon = Leaflet.divIcon({
      className: `portfolio-pin ${count > 0 ? 'portfolio-pin-open' : 'portfolio-pin-clear'}`,
      html: String(count),
      iconSize: [44, 44],
      iconAnchor: [22, 22]
    });
    const marker = Leaflet.marker(this.coordinates(facility), { icon, title: label, alt: label });
    marker.on('click', () => this.zone.run(() => {
      this.selectFacility(facility);
      this.changeDetector.markForCheck();
    }));
    return marker;
  }

  private coordinates(facility: FacilityPortfolioEntry): Leaflet.LatLngTuple {
    return [facility.location!.latitude, facility.location!.longitude];
  }
}
