import * as Leaflet from 'leaflet';

export const getLayers = (): Leaflet.Layer[] => {
  return [
    new Leaflet.TileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution: '&copy; OpenStreetMap'
    } as Leaflet.TileLayerOptions),
  ] as Leaflet.Layer[];
};

const MAP_PIN = '<svg aria-hidden="true" width="32" height="32" viewBox="0 0 24 24" fill="var(--fh-surface)" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M12 21s7-6.2 7-11a7 7 0 10-14 0c0 4.8 7 11 7 11zM12 12a2 2 0 100-4 2 2 0 000 4z"/></svg>';

export const createMarkerIcon = (): Leaflet.DivIcon => {
  return new Leaflet.DivIcon({
    className: 'fh-map-pin',
    html: MAP_PIN,
    iconSize: [ 32, 32 ],
    iconAnchor: [ 16, 30 ],
    popupAnchor: [ 0, -30 ],
  });
};

// Drops Leaflet's default prefix flag so the attribution matches the design.
export const styleMap = (map: Leaflet.Map) => {
  map.attributionControl?.setPrefix('<a href="https://leafletjs.com">Leaflet</a>');
};

export const createMarker = (latitude: number, longitude: number, draggable = false): Leaflet.Marker => {
  return new Leaflet.Marker(
    new Leaflet.LatLng(latitude, longitude),
    {
      draggable,
      icon: createMarkerIcon(),
    });
};
