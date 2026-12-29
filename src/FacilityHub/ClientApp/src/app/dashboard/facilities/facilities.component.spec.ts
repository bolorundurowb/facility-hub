import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import * as Leaflet from 'leaflet';
import { FacilitiesComponent } from './facilities.component';
import { FacilitiesService, NotificationService } from '../../services';
import { provideTestHttp } from '../../../testing/providers';
import { clickButtonLabelled, text, typeInto } from '../../../testing/dom';

describe('FacilitiesComponent', () => {
  const facility = { id: 'f1', name: 'Block A', address: '1 Main St', location: { longitude: 5.55, latitude: 7.2 } };
  const pageOf = (items: typeof facility[], totalCount = items.length) =>
    ({ items, page: 1, pageSize: 10, totalCount });
  let harness: RouterTestingHarness;
  let component: FacilitiesComponent;
  let facilities: FacilitiesService;

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: provideTestHttp() });
    facilities = TestBed.inject(FacilitiesService);
    vi.spyOn(facilities, 'getAll').mockResolvedValue(pageOf([ facility ]));

    harness = await RouterTestingHarness.create();
    component = await harness.navigateByUrl('/dashboard/facilities', FacilitiesComponent);
    await harness.fixture.whenStable();
    harness.detectChanges();
  });

  const page = () => harness.routeNativeElement?.textContent ?? '';

  it('lists the facilities', () => {
    expect(page()).toContain('Block A');
  });

  it('opens a facility from its View details link', async () => {
    const details = harness.routeNativeElement!.querySelector('a[href="/dashboard/facilities/f1"]') as HTMLAnchorElement;
    details.click();
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/dashboard/facilities/f1');
  });

  it('centres each map on its facility, with latitude first', () => {
    expect(component.getMapOptions(facility).center).toEqual(new Leaflet.LatLng(7.2, 5.55));
  });

  it('shows how many facilities there are', () => {
    expect(text(harness.fixture, '.result-count')).toBe('1 facility');
  });

  it('filters by search and role', async () => {
    const getAll = vi.mocked(facilities.getAll);
    await typeInto(harness.fixture, 'input[name="search"]', ' Block ');
    const role = harness.routeNativeElement!.querySelector('select[name="role"]') as HTMLSelectElement;
    role.value = 'owned';
    role.dispatchEvent(new Event('change'));
    await harness.fixture.whenStable();

    expect(getAll).toHaveBeenLastCalledWith({ page: 1, pageSize: 10, search: 'Block', role: 'owned' });
  });

  it('explains when no facility matches the filters', async () => {
    vi.spyOn(facilities, 'getAll').mockResolvedValue(pageOf([]));
    component.search = 'Nothing';
    await component.applyFilters();
    harness.detectChanges();

    expect(page()).toContain('No facilities match your search.');
  });

  it('offers to retry when the facilities cannot be loaded', async () => {
    vi.spyOn(facilities, 'getAll').mockRejectedValueOnce('Server error');
    await component.load();
    harness.detectChanges();
    expect(page()).toContain('Server error');

    await clickButtonLabelled(harness.fixture, 'Try again');
    await harness.fixture.whenStable();
    harness.detectChanges();

    expect(page()).toContain('Block A');
  });

  it('opens the new facility form when asked to by the link', async () => {
    await harness.navigateByUrl('/dashboard/home');
    component = await harness.navigateByUrl('/dashboard/facilities?new=true', FacilitiesComponent);
    await harness.fixture.whenStable();

    expect(component.isNewModalVisible).toBe(true);
    expect(TestBed.inject(Router).url).toBe('/dashboard/facilities');
  });

  describe('creating a facility', () => {
    beforeEach(() => {
      component.showNewFacilityModal();
      harness.detectChanges();
    });

    it('adds the new facility to the list and closes the form', async () => {
      const created = { id: 'f2', name: 'Block B', address: '2 Main St', location: { longitude: 3.4, latitude: 6.5 } };
      const create = vi.spyOn(facilities, 'create').mockResolvedValue(created);
      vi.spyOn(facilities, 'getAll').mockResolvedValue(pageOf([ facility, created ]));
      const showSuccess = vi.spyOn(TestBed.inject(NotificationService), 'showSuccess');
      await typeInto(harness.fixture, 'input[name="name"]', 'Block B');
      await typeInto(harness.fixture, 'input[name="address"]', '2 Main St');

      await clickButtonLabelled(harness.fixture, 'Create facility');

      expect(create).toHaveBeenCalledWith({ name: 'Block B', address: '2 Main St' });
      expect(page()).toContain('Block B');
      expect(component.isNewModalVisible).toBe(false);
      expect(showSuccess).toHaveBeenCalledWith('Facility created successfully');
    });

    it('shows the API error and keeps the form open when creating fails', async () => {
      vi.spyOn(facilities, 'create').mockRejectedValue('Name is required');

      await clickButtonLabelled(harness.fixture, 'Create facility');

      expect(text(harness.fixture, '.fh-alert')).toBe('Name is required');
      expect(component.isNewModalVisible).toBe(true);
    });

    it('cannot be closed while the facility is being saved', () => {
      component.newFacilityPayload = { name: 'Block B' };
      component.isCreatingFacility = true;

      component.dismissNewFacilityModal();

      expect(component.isNewModalVisible).toBe(true);
      expect(component.newFacilityPayload).toEqual({ name: 'Block B' });
    });

    it('adds only one marker to the map', () => {
      component.mapClicked({ latlng: new Leaflet.LatLng(7.2, 5.55) });
      component.mapClicked({ latlng: new Leaflet.LatLng(8, 6) });

      expect(component.newFacilityMapLayers.filter(l => l instanceof Leaflet.Marker)).toHaveLength(1);
    });

    it('stores longitude and latitude from where the marker is dropped', () => {
      component.mapClicked({ latlng: new Leaflet.LatLng(7.2, 5.55) });
      const marker = component.newFacilityMapLayers.find(l => l instanceof Leaflet.Marker) as Leaflet.Marker;

      marker.setLatLng(new Leaflet.LatLng(6.5, 3.4));
      marker.fire('dragend');

      expect(component.newFacilityPayload.location).toEqual({ longitude: 3.4, latitude: 6.5 });
    });
  });
});
