import { AfterViewInit, Component, inject, signal, OnDestroy, DestroyRef } from '@angular/core';
import { ActiveTruckLocationService } from '../../../core/services/active-truck-location.service';
import { ActiveTruckLocation } from '../../../core/models/active-truck-location.model';
import { HttpErrorResponse } from '@angular/common/http';
import { SignalRService } from '../../../core/services/signalr.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import * as L from 'leaflet';
import { AlertService } from '../../../core/services/alert.service';
import { ZonesService } from '../../../core/services/zone.service';
import { Alert } from '../../../core/models/alert.model';
import { DatePipe } from '@angular/common';


@Component({
  selector: 'app-live-map',
  imports: [DatePipe],
  templateUrl: './live-map.component.html',
  styleUrl: './live-map.component.css',
})
export class LiveMapComponent implements AfterViewInit, OnDestroy {
  private map!: L.Map;
  private markers = new Map<number, L.Marker>();
  private zoneCircles = new Map<number, L.Circle>();

  private routes = new Map<number, L.Polyline>(); // enhance

  private readonly activeTruckLocationService = inject(ActiveTruckLocationService);
  private readonly signalRService = inject(SignalRService);

  readonly truckLocations = signal<ActiveTruckLocation[]>([]);
  readonly tripsWithOpenAlerts = signal<Set<number>>(new Set());
  readonly openAlerts = signal<Alert[]>([]);

  private readonly destroyRef = inject(DestroyRef);
  readonly errorMessage = signal<string | null>(null);

  private readonly alertService = inject(AlertService);
  private readonly zonesService = inject(ZonesService);


  ngAfterViewInit(): void {
    this.map = L.map('live-map', {
      center: [31.9539, 35.9106],
      zoom: 12
    });

    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {attribution: '© OpenStreetMap contributors'}).addTo(this.map);
    
    this.zonesService.loadZones({ pageNumber: 1, pageSize: 50 },
      (zones) => {
        this.zoneCircles.forEach(circle => circle.remove());
        this.zoneCircles.clear();

        zones.forEach(zone => {
          const circle = L.circle(
            [zone.latitude, zone.longitude],
            {
              radius: zone.radiusMeters,
              color: zone.type === 'Restricted' ? 'red' : 'blue',
              fillColor: zone.type === 'Restricted' ? 'red' : 'blue',
              fillOpacity: 0.15,
              weight: 2
            }
          ).addTo(this.map);

          circle.bindPopup(`
            <strong>${zone.name}</strong><br>
            Type: ${zone.type}<br>
            Radius: ${zone.radiusMeters} m
          `);

          this.zoneCircles.set(zone.id, circle);
        });
      }
    );

    this.alertService.getAlerts('Open')
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (alerts) => {
          this.openAlerts.set(alerts);
          const tripIds = alerts.map(alert => alert.tripId);
          this.tripsWithOpenAlerts.set(new Set(tripIds));

          this.markers.forEach((marker, truckId) => {
            const truck = this.truckLocations().find(location => location.truckId === truckId);
            if (truck) {
              const hasOpenAlert = this.tripsWithOpenAlerts().has(truck.tripId);
              marker.setIcon(this.createTruckIcon(hasOpenAlert));
            }
          });
        },
        error: (err: HttpErrorResponse) => {
          console.error('Failed to load open alerts:', err);
        }
    });

    this.signalRService.truckLocation$
    .pipe(takeUntilDestroyed(this.destroyRef))
    .subscribe({
      next: (location) => {
        const popupContent = this.createTruckPopupContent(location);

        // enhance
        const existingRoute = this.routes.get(location.tripId);

        if (existingRoute) {
          existingRoute.addLatLng([location.latitude, location.longitude]);
        } else {
          const route = L.polyline(
            [[location.latitude, location.longitude]],
            {
              color: 'blue',
              weight: 4
            }
          ).addTo(this.map);

          this.routes.set(location.tripId, route);
        }

        const existingMarker = this.markers.get(location.truckId);
        if (existingMarker) {

          const hasOpenAlert = this.tripsWithOpenAlerts().has(location.tripId);
          existingMarker.setIcon(this.createTruckIcon(hasOpenAlert));
          this.animateMarker(existingMarker, location.latitude, location.longitude);
          existingMarker.setPopupContent(popupContent);
        } else {
          const hasOpenAlert = this.tripsWithOpenAlerts().has(location.tripId);
          const marker = L.marker([location.latitude, location.longitude], {icon: this.createTruckIcon(hasOpenAlert)}).addTo(this.map).bindPopup(popupContent);
          this.markers.set(location.truckId, marker);
        }
      }
    });
    this.signalRService.alert$
    .pipe(takeUntilDestroyed(this.destroyRef))
    .subscribe({
      next: (alert) => {
        if (alert.status !== 'Open') {
          return;
        }

        this.openAlerts.update(alerts => {
          if (alerts.some(item => item.alertId === alert.alertId)) {
            return alerts;
          }

          return [alert, ...alerts];
        });
        
        const updatedTrips = new Set(this.tripsWithOpenAlerts());
        updatedTrips.add(alert.tripId);
        this.tripsWithOpenAlerts.set(updatedTrips);

        const truck = this.truckLocations().find(location => location.tripId === alert.tripId);

        if (truck) {
          const marker = this.markers.get(truck.truckId);

          if (marker) {
            marker.setIcon(this.createTruckIcon(true));
          }
        }
      }
    });
    this.signalRService.startConnection();

    this.activeTruckLocationService.getActiveTruckLocations()
    .pipe(takeUntilDestroyed(this.destroyRef))
    .subscribe({
      next: (locations) => {
        this.truckLocations.set(locations);
        locations.forEach(location => {
          const popupContent = this.createTruckPopupContent(location);
          const existingMarker = this.markers.get(location.truckId);
          if(existingMarker){
            existingMarker.setLatLng([location.latitude,location.longitude]);

            existingMarker.setPopupContent(popupContent);
          }else{
            const hasOpenAlert = this.tripsWithOpenAlerts().has(location.tripId);
            const marker = L.marker([location.latitude, location.longitude], {icon: this.createTruckIcon(hasOpenAlert)}).addTo(this.map);
            marker.bindPopup(popupContent);
            this.markers.set(location.truckId, marker);
          }
        });
      },
      error: (err: HttpErrorResponse) => {
        const message = err.error?.detail || err.error?.message || err.error?.title || `Failed to load truck locations (Status: ${err.status}).`;  
        this.errorMessage.set(message);
      }
    })
  }

  ngOnDestroy(): void {
    this.signalRService.stopConnection();
    if (this.map) {
      this.map.remove();
    }
  }
  
private animateMarker(marker: L.Marker, latitude: number, longitude: number): void {
  const startPosition = marker.getLatLng();

  const startLat = startPosition.lat;
  const startLng = startPosition.lng;

  const endLat = latitude;
  const endLng = longitude;

  const duration = 1000;
  const startTime = performance.now();

  const animate = (currentTime: number) => {
    const elapsed = currentTime - startTime;
    const progress = Math.min(elapsed / duration, 1);

    const currentLat = startLat + (endLat - startLat) * progress;
    const currentLng = startLng + (endLng - startLng) * progress;

    marker.setLatLng([currentLat, currentLng]);

    if (progress < 1) {
      requestAnimationFrame(animate);
    }
  };

  requestAnimationFrame(animate);
}


  private formatDateTime(date: string): string {
    return new Date(date).toLocaleString('en-GB', {
      timeZone: 'Asia/Amman',
      day: '2-digit',
      month: 'short',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
      hour12: true
    });
  }

  private createTruckPopupContent(location: ActiveTruckLocation): HTMLElement {
    const popupContent = document.createElement('div');
    popupContent.className = 'truck-popup';

    const truckPlate = document.createElement('div');
    truckPlate.className = 'truck-popup__plate';
    truckPlate.textContent = `Truck Plate: ${location.truckPlateNumber}`;

    const driver = document.createElement('div');
    driver.className = 'truck-popup__row';
    driver.textContent = `Driver: ${location.driverName}`;

    const speed = document.createElement('div');
    speed.className = 'truck-popup__row';
    speed.textContent = `Speed (km/h): ${location.speedKmh}`;

    const lastUpdate = document.createElement('div');
    lastUpdate.className = 'truck-popup__row';
    lastUpdate.textContent = `Last Update: ${this.formatDateTime(location.lastUpdateTime)}`;

    popupContent.append(truckPlate, driver, speed, lastUpdate);

    return popupContent;
  }

  private createTruckIcon(hasOpenAlert: boolean): L.Icon {
    return L.icon({
      iconUrl: hasOpenAlert
        ? 'media/marker-icon-red.png'
        : 'media/marker-icon.png',
      shadowUrl: 'media/marker-shadow.png',
      iconSize: [25, 41],
      iconAnchor: [12, 41],
      popupAnchor: [1, -34],
      shadowSize: [41, 41]
    });
}
}
