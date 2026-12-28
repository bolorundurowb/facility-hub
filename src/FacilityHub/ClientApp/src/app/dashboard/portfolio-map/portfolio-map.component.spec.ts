import { TestBed } from '@angular/core/testing';
import { RouterTestingHarness } from '@angular/router/testing';
import * as Leaflet from 'leaflet';
import { FacilitiesService } from '../../services';
import { FacilityPortfolioEntry } from '../../models';
import { provideTestHttp } from '../../../testing/providers';
import { PortfolioMapComponent } from './portfolio-map.component';

describe('PortfolioMapComponent', () => {
  const mapped: FacilityPortfolioEntry = {
    id: 'f1', name: 'Palm Court', address: '1 Marina Road',
    location: { longitude: 5.5, latitude: 7.2 }, openIssueCount: 3, canEditLocation: true
  };
  const missing: FacilityPortfolioEntry = {
    id: 'f2', name: 'Annex', address: '2 Marina Road', openIssueCount: 0, canEditLocation: true
  };
  const rented: FacilityPortfolioEntry = { ...missing, id: 'f3', name: 'Rented unit', canEditLocation: false };
  let facilities: FacilitiesService;
  let harness: RouterTestingHarness;
  let component: PortfolioMapComponent;

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    facilities = TestBed.inject(FacilitiesService);
    vi.spyOn(facilities, 'getPortfolio').mockResolvedValue([mapped, missing, rented]);
    harness = await RouterTestingHarness.create();
  });

  async function navigateToMap() {
    component = await harness.navigateByUrl('/dashboard/facilities/map', PortfolioMapComponent);
    await harness.fixture.whenStable();
    harness.detectChanges();
  }

  const page = () => harness.routeNativeElement?.textContent ?? '';

  it('creates labelled pins with the issue count and latitude first', async () => {
    await navigateToMap();
    const markers = component.mapLayers.filter(layer => layer instanceof Leaflet.Marker) as Leaflet.Marker[];
    expect(markers).toHaveLength(1);
    expect(markers[0].getLatLng()).toEqual(new Leaflet.LatLng(7.2, 5.5));
    expect(markers[0].options.title).toBe('Palm Court, 3 open issues');
    expect((markers[0].options.icon as Leaflet.DivIcon).options.html).toBe('3');
    expect((markers[0].options.icon as Leaflet.DivIcon).options.className).toContain('portfolio-pin-open');
  });

  it('shows a selected pin summary with a real link to the facility', async () => {
    await navigateToMap();
    const marker = component.mapLayers.find(layer => layer instanceof Leaflet.Marker) as Leaflet.Marker;
    marker.fire('click');
    harness.detectChanges();

    const summary = harness.routeNativeElement!.querySelector('.portfolio-summary')!;
    expect(summary.textContent).toContain('Palm Court');
    expect(summary.textContent).toContain('1 Marina Road');
    expect(summary.textContent).toContain('3 open issues');
    expect(summary.querySelector('a')?.getAttribute('href')).toBe('/dashboard/facilities/f1');
  });

  it('lists missing locations separately and explains how to add them for each role', async () => {
    await navigateToMap();
    const section = harness.routeNativeElement!.querySelector('.portfolio-missing')!;
    expect(section.textContent).toContain('Facilities without a location (2)');
    expect(section.textContent).toContain('Add a location using Edit facility');
    expect(section.textContent).toContain('Ask the facility owner or manager to add a location.');
    expect(section.querySelector('a[href="/dashboard/facilities/f2"]')?.textContent).toBe('Annex');
    expect(component.locatedFacilities).toEqual([mapped]);
  });

  it('shows a clear pin for zero open issues', async () => {
    vi.spyOn(facilities, 'getPortfolio').mockResolvedValue([{ ...mapped, openIssueCount: 0 }]);
    await navigateToMap();
    const marker = component.mapLayers.find(layer => layer instanceof Leaflet.Marker) as Leaflet.Marker;
    expect((marker.options.icon as Leaflet.DivIcon).options.className).toContain('portfolio-pin-clear');
    expect((marker.options.icon as Leaflet.DivIcon).options.html).toBe('0');
  });

  it('shows a neutral empty state without creating a map', async () => {
    vi.spyOn(facilities, 'getPortfolio').mockResolvedValue([]);
    await navigateToMap();
    expect(page()).toContain('You have no facilities to display');
    expect(harness.routeNativeElement!.querySelector('.portfolio-map-canvas')).toBeNull();
  });

  it('stops loading after a failure and can retry', async () => {
    vi.spyOn(facilities, 'getPortfolio').mockRejectedValueOnce('Could not load facilities');
    await navigateToMap();
    expect(page()).toContain('Could not load facilities');
    expect(component.isLoading).toBe(false);
    await component.load();
    harness.detectChanges();
    expect(page()).toContain('Palm Court');
  });
});
