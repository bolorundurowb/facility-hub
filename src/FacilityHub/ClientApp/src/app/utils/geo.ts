import * as Leaflet from 'leaflet';

export const getLayers = (): Leaflet.Layer[] => {
  return [
    new Leaflet.TileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution: '&copy; OpenStreetMap'
    } as Leaflet.TileLayerOptions),
  ] as Leaflet.Layer[];
};

export const createMarkerIcon = (): Leaflet.Icon => {
  return new Leaflet.Icon({
    iconSize: [ 50, 50 ],
    iconAnchor: [ 25, 50 ],
    popupAnchor: [ 0, -50 ],
    iconUrl: 'assets/icons/marker.png',
  });
};

export const createMarker = (latitude: number, longitude: number, draggable = false): Leaflet.Marker => {
  return new Leaflet.Marker(
    new Leaflet.LatLng(latitude, longitude),
    {
      draggable,
      icon: createMarkerIcon(),
    });
};
