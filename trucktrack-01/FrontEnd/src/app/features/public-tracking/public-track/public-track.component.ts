import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  DestroyRef,
  ElementRef,
  computed,
  effect,
  inject,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import * as L from 'leaflet';
import { Subscription, distinctUntilChanged, interval, map } from 'rxjs';
import { PublicTripStopDto, PublicTripTrackingDto } from '../../../core/models/trip.model';
import { PublicTrackingService } from '../../../core/services/public-tracking.service';

type TrackingErrorState = 'not-found' | 'expired' | 'error' | null;

const POLL_INTERVAL_MS = 15_000;
const DEFAULT_MAP_CENTER: L.LatLngExpression = [31.9539, 35.9106];

@Component({
  selector: 'app-public-track',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './public-track.component.html',
  styleUrl: './public-track.component.css',
})
export class PublicTrackComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly trackingService = inject(PublicTrackingService);

  private readonly mapContainer = viewChild<ElementRef<HTMLDivElement>>('trackingMap');
  private readonly mapInstance = signal<L.Map | null>(null);

  private stopsLayer: L.LayerGroup | null = null;
  private routeLayer: L.LayerGroup | null = null;
  private truckMarker: L.Marker | null = null;

  private readonly routeCache = new Map<string, L.LatLngExpression[]>();
  private routeRenderSeq = 0;
  private lastStopsRouteKey = '';
  private hasInitialFit = false;
  private currentToken = '';
  private isDisposed = false;

  private pollSub: Subscription | null = null;
  private requestSub: Subscription | null = null;

  readonly trackingData = signal<PublicTripTrackingDto | null>(null);
  readonly isLoading = signal(false);
  readonly isRefreshing = signal(false);
  readonly errorState = signal<TrackingErrorState>(null);
  readonly errorMessage = signal('');
  readonly pollWarning = signal<string | null>(null);
  readonly lastRefreshedAt = signal<Date | null>(null);

  readonly sortedStops = computed<PublicTripStopDto[]>(() => {
    const stops = this.trackingData()?.stops ?? [];
    return [...stops].sort((a, b) => a.sequence - b.sequence);
  });

  readonly arrivedCount = computed(
    () => this.sortedStops().filter((stop) => Boolean(stop.arrivedAt)).length,
  );

  readonly progressPercent = computed(() => {
    const total = this.sortedStops().length;
    if (total === 0) return 0;
    return Math.round((this.arrivedCount() / total) * 100);
  });

  readonly nextPendingStop = computed<PublicTripStopDto | null>(() => {
    if (this.isTerminal()) return null;
    return this.sortedStops().find((stop) => !stop.arrivedAt) ?? null;
  });

  readonly isTerminal = computed(() => {
    const status = this.trackingData()?.status;
    return status === 'Completed' || status === 'Cancelled';
  });

  readonly isLivePolling = computed(
    () => Boolean(this.trackingData()) && !this.isTerminal() && !this.errorState(),
  );

  readonly hasValidTruckPosition = computed(() => {
    const pos = this.trackingData()?.lastPosition;
    return Boolean(pos && this.isValidCoord(pos.latitude, pos.longitude));
  });

  readonly hasAnyMapPoint = computed(() => {
    if (this.hasValidTruckPosition()) return true;
    return this.sortedStops().some((s) => this.isValidCoord(s.latitude, s.longitude));
  });

  private readonly onVisibilityChange = (): void => {
    if (document.visibilityState !== 'visible') return;
    if (this.isDisposed || !this.currentToken || this.errorState()) return;
    const data = this.trackingData();
    if (!data || this.isTerminalStatus(data.status)) return;
    if (!this.isLoading() && !this.isRefreshing()) {
      this.fetchTracking(true);
    }
  };

  constructor() {
    // Initialize or destroy Leaflet whenever the conditional map container mounts/unmounts
    effect(() => {
      const el = this.mapContainer()?.nativeElement;
      const existing = untracked(() => this.mapInstance());

      if (el && !existing) {
        const map = L.map(el, {
          center: DEFAULT_MAP_CENTER,
          zoom: 10,
        });

        L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
          attribution: '&copy; OpenStreetMap contributors',
        }).addTo(map);

        this.routeLayer = L.layerGroup().addTo(map);
        this.stopsLayer = L.layerGroup().addTo(map);
        this.mapInstance.set(map);

        requestAnimationFrame(() => map.invalidateSize());
      } else if (!el && existing) {
        untracked(() => this.destroyMap());
      }
    });

    // Reactively update markers and cached route geometry whenever trackingData updates
    effect(() => {
      const map = this.mapInstance();
      const data = this.trackingData();
      if (!map || !data) return;

      untracked(() => {
        this.updateMapContent(map, data);
      });
    });

    // React to route token changes (handles navigating between two tracking links directly)
    this.route.paramMap
      .pipe(
        map((params) => (params.get('token') ?? '').trim()),
        distinctUntilChanged(),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((token) => {
        this.resetForToken(token);
      });

    document.addEventListener('visibilitychange', this.onVisibilityChange);

    this.destroyRef.onDestroy(() => {
      this.isDisposed = true;
      document.removeEventListener('visibilitychange', this.onVisibilityChange);
      this.stopPolling();
      this.cancelActiveRequest();
      this.destroyMap();
    });
  }

  retry(): void {
    if (!this.currentToken) return;
    this.errorState.set(null);
    this.errorMessage.set('');
    this.fetchTracking(false);
  }

  manualRefresh(): void {
    if (!this.currentToken || this.isLoading() || this.isRefreshing()) return;
    this.fetchTracking(Boolean(this.trackingData()));
  }

  fitRouteView(): void {
    const map = this.mapInstance();
    const data = this.trackingData();
    if (!map || !data) return;

    const points = this.collectAllMapPoints(data);
    this.applyBounds(map, points);
  }

  focusTruck(): void {
    const map = this.mapInstance();
    const pos = this.trackingData()?.lastPosition;
    if (!map || !pos || !this.isValidCoord(pos.latitude, pos.longitude)) return;

    map.setView([pos.latitude, pos.longitude], Math.max(map.getZoom(), 14), {
      animate: true,
    });
    this.truckMarker?.openPopup();
  }

  getStatusBadgeClass(status: string | undefined): string {
    switch (status) {
      case 'Completed':
      case 'Delivered':
        return 'bg-success-subtle text-success-emphasis border border-success-subtle';
      case 'InTransit':
        return 'bg-primary-subtle text-primary-emphasis border border-primary-subtle';
      case 'Dispatched':
        return 'bg-info-subtle text-info-emphasis border border-info-subtle';
      case 'Cancelled':
        return 'bg-danger-subtle text-danger-emphasis border border-danger-subtle';
      default:
        return 'bg-secondary-subtle text-secondary-emphasis border border-secondary-subtle';
    }
  }

  getStatusLabel(status: string | undefined): string {
    switch (status) {
      case 'InTransit':
        return 'In Transit';
      default:
        return status || 'Unknown';
    }
  }

  private resetForToken(token: string): void {
    this.stopPolling();
    this.cancelActiveRequest();

    this.currentToken = token;
    this.trackingData.set(null);
    this.errorState.set(null);
    this.errorMessage.set('');
    this.pollWarning.set(null);
    this.lastRefreshedAt.set(null);
    this.hasInitialFit = false;
    this.lastStopsRouteKey = '';
    this.routeRenderSeq++;

    if (!token) {
      this.errorState.set('not-found');
      this.errorMessage.set('Tracking link is invalid or missing.');
      return;
    }

    this.fetchTracking(false);
  }

  private fetchTracking(isBackground: boolean): void {
    if (this.isDisposed || !this.currentToken) return;

    const requestedToken = this.currentToken;
    this.cancelActiveRequest();

    if (isBackground && this.trackingData()) {
      this.isRefreshing.set(true);
    } else {
      this.isLoading.set(true);
    }

    this.requestSub = this.trackingService.getTrackingByToken(requestedToken).subscribe({
      next: (data) => {
        if (this.isDisposed || requestedToken !== this.currentToken) return;

        this.trackingData.set(data);
        this.errorState.set(null);
        this.errorMessage.set('');
        this.pollWarning.set(null);
        this.lastRefreshedAt.set(new Date());
        this.isLoading.set(false);
        this.isRefreshing.set(false);

        if (this.isTerminalStatus(data.status)) {
          this.stopPolling();
        } else {
          this.startPolling();
        }
      },
      error: (err: HttpErrorResponse) => {
        if (this.isDisposed || requestedToken !== this.currentToken) return;

        this.isLoading.set(false);
        this.isRefreshing.set(false);

        if (err.status === 410) {
          this.stopPolling();
          this.trackingData.set(null);
          this.errorState.set('expired');
          this.errorMessage.set(
            this.extractErrorMessage(
              err,
              'This tracking link has expired (more than 24 hours since trip completion).',
            ),
          );
          return;
        }

        if (err.status === 404) {
          this.stopPolling();
          this.trackingData.set(null);
          this.errorState.set('not-found');
          this.errorMessage.set(
            this.extractErrorMessage(
              err,
              'Tracking link was not found. Please check the link you received.',
            ),
          );
          return;
        }

        // Preserve existing map and details during transient background polling failures
        if (isBackground && this.trackingData()) {
          this.pollWarning.set(
            'Unable to refresh live updates right now. Retrying automatically...',
          );
          this.startPolling();
          return;
        }

        this.stopPolling();
        this.errorState.set('error');
        this.errorMessage.set(
          this.extractErrorMessage(
            err,
            'Unable to load tracking information right now. Please try again.',
          ),
        );
      },
    });
  }

  private startPolling(): void {
    if (this.pollSub || this.isDisposed) return;

    this.pollSub = interval(POLL_INTERVAL_MS).subscribe(() => {
      if (this.isDisposed || document.visibilityState === 'hidden') return;

      const data = this.trackingData();
      if (!data || this.isTerminalStatus(data.status)) {
        this.stopPolling();
        return;
      }

      if (!this.isLoading() && !this.isRefreshing()) {
        this.fetchTracking(true);
      }
    });
  }

  private stopPolling(): void {
    if (this.pollSub) {
      this.pollSub.unsubscribe();
      this.pollSub = null;
    }
  }

  private cancelActiveRequest(): void {
    if (this.requestSub) {
      this.requestSub.unsubscribe();
      this.requestSub = null;
    }
  }

  private isTerminalStatus(status: string | undefined): boolean {
    return status === 'Completed' || status === 'Cancelled';
  }

  private updateMapContent(map: L.Map, data: PublicTripTrackingDto): void {
    if (!this.stopsLayer || !this.routeLayer) return;

    // 1. Rebuild stop markers cleanly
    this.stopsLayer.clearLayers();
    const stops = [...(data.stops ?? [])].sort((a, b) => a.sequence - b.sequence);
    const validStopCoords: L.LatLngExpression[] = [];

    for (const stop of stops) {
      if (!this.isValidCoord(stop.latitude, stop.longitude)) continue;

      const coord: L.LatLngExpression = [stop.latitude, stop.longitude];
      validStopCoords.push(coord);

      const isArrived = Boolean(stop.arrivedAt);
      const isWarehouse = stop.zoneType === 'Warehouse';
      const markerColor = isArrived ? '#198754' : isWarehouse ? '#0d6efd' : '#d97706';

      const icon = L.divIcon({
        className: 'public-stop-pin',
        html: `<div class="stop-pin-inner" style="background:${markerColor}">${stop.sequence}</div>`,
        iconSize: [28, 28],
        iconAnchor: [14, 14],
      });

      const arrivalText = isArrived
        ? `Arrived: ${new Date(stop.arrivedAt!).toLocaleString()}`
        : 'Pending arrival';

      L.marker(coord, { icon })
        .bindPopup(
          `<strong>#${stop.sequence} ${this.escapeHtml(stop.zoneName)}</strong><br/>` +
            `${this.escapeHtml(stop.zoneType)} &middot; ${this.escapeHtml(arrivalText)}`,
        )
        .addTo(this.stopsLayer);
    }

    // 2. Fetch and draw planned road route only when stop coordinates actually change
    const stopsKey = validStopCoords
      .map((pt) => {
        const [lat, lng] = pt as [number, number];
        return `${lat.toFixed(5)},${lng.toFixed(5)}`;
      })
      .join('|');

    if (stopsKey !== this.lastStopsRouteKey) {
      this.lastStopsRouteKey = stopsKey;
      void this.renderPlannedRoute(validStopCoords);
    }

    // 3. Move or create live truck marker without destroying it on every poll
    const pos = data.lastPosition;
    if (pos && this.isValidCoord(pos.latitude, pos.longitude)) {
      const truckLatLng: L.LatLngExpression = [pos.latitude, pos.longitude];
      const popupHtml =
        `<strong>Trip ${this.escapeHtml(data.reference)}</strong><br/>` +
        `Status: ${this.escapeHtml(this.getStatusLabel(data.status))}<br/>` +
        `Last update: ${this.escapeHtml(new Date(pos.recordedAt).toLocaleString())}`;

      if (this.truckMarker) {
        this.truckMarker.setLatLng(truckLatLng);
        this.truckMarker.setPopupContent(popupHtml);
      } else {
        const truckIcon = L.divIcon({
          className: 'public-truck-pin',
          html: `<div class="truck-pin-pulse"></div><div class="truck-pin-core"><i class="bi bi-truck"></i></div>`,
          iconSize: [36, 36],
          iconAnchor: [18, 18],
        });

        this.truckMarker = L.marker(truckLatLng, { icon: truckIcon, zIndexOffset: 1000 })
          .bindPopup(popupHtml)
          .addTo(map);
      }
    } else if (this.truckMarker) {
      map.removeLayer(this.truckMarker);
      this.truckMarker = null;
    }

    // 4. Auto-fit bounds only once per token so polling never overrides user panning/zooming
    if (!this.hasInitialFit) {
      const points = this.collectAllMapPoints(data);
      if (points.length > 0) {
        this.applyBounds(map, points);
        this.hasInitialFit = true;
      }
    }
  }

  private async renderPlannedRoute(stopCoords: L.LatLngExpression[]): Promise<void> {
    if (!this.routeLayer) return;

    const seq = ++this.routeRenderSeq;
    this.routeLayer.clearLayers();

    if (stopCoords.length < 2) return;

    const fallbackLine = L.polyline(stopCoords, {
      color: '#64748b',
      weight: 3.5,
      opacity: 0.65,
      dashArray: '7 7',
    }).addTo(this.routeLayer);

    const roadCoords = await this.fetchSegmentedRoute(stopCoords);
    if (this.isDisposed || seq !== this.routeRenderSeq || !this.routeLayer) return;

    this.routeLayer.removeLayer(fallbackLine);

    L.polyline(roadCoords, {
      color: '#2563eb',
      weight: 4,
      opacity: 0.78,
    }).addTo(this.routeLayer);
  }

  private async fetchSegmentedRoute(coords: L.LatLngExpression[]): Promise<L.LatLngExpression[]> {
    const merged: L.LatLngExpression[] = [];

    for (let i = 0; i < coords.length - 1; i++) {
      const [latA, lngA] = coords[i] as [number, number];
      const [latB, lngB] = coords[i + 1] as [number, number];
      const segKey = `${latA.toFixed(5)},${lngA.toFixed(5)}->${latB.toFixed(5)},${lngB.toFixed(5)}`;

      let segmentCoords = this.routeCache.get(segKey);
      if (!segmentCoords) {
        const url = `https://router.project-osrm.org/route/v1/driving/${lngA},${latA};${lngB},${latB}?overview=full&geometries=geojson`;
        try {
          const res = await fetch(url);
          if (res.ok) {
            const payload = (await res.json()) as {
              routes?: Array<{ geometry?: { coordinates?: Array<[number, number]> } }>;
            };
            const line = payload.routes?.[0]?.geometry?.coordinates;
            if (line && line.length >= 2) {
              segmentCoords = line.map(([lng, lat]) => [lat, lng] as L.LatLngExpression);
            }
          }
        } catch {
          // Fall back to straight segment if OSRM is unavailable
        }

        if (!segmentCoords) {
          segmentCoords = [
            [latA, lngA],
            [latB, lngB],
          ];
        }
        this.routeCache.set(segKey, segmentCoords);
      }

      for (const pt of segmentCoords) {
        const [lat, lng] = pt as [number, number];
        const last = merged[merged.length - 1] as [number, number] | undefined;
        if (!last || last[0] !== lat || last[1] !== lng) {
          merged.push([lat, lng]);
        }
      }
    }

    return merged.length >= 2 ? merged : coords;
  }

  private collectAllMapPoints(data: PublicTripTrackingDto): L.LatLngExpression[] {
    const points: L.LatLngExpression[] = [];

    for (const stop of data.stops ?? []) {
      if (this.isValidCoord(stop.latitude, stop.longitude)) {
        points.push([stop.latitude, stop.longitude]);
      }
    }

    if (
      data.lastPosition &&
      this.isValidCoord(data.lastPosition.latitude, data.lastPosition.longitude)
    ) {
      points.push([data.lastPosition.latitude, data.lastPosition.longitude]);
    }

    return points;
  }

  private applyBounds(map: L.Map, points: L.LatLngExpression[]): void {
    if (points.length === 1) {
      map.setView(points[0], 13, { animate: true });
    } else if (points.length > 1) {
      map.fitBounds(L.latLngBounds(points), { padding: [36, 36], maxZoom: 14 });
    }
  }

  private destroyMap(): void {
    this.routeRenderSeq++;
    const map = this.mapInstance();
    if (map) {
      map.remove();
      this.mapInstance.set(null);
    }
    this.stopsLayer = null;
    this.routeLayer = null;
    this.truckMarker = null;
  }

  private isValidCoord(lat: number, lng: number): boolean {
    return (
      Number.isFinite(lat) &&
      Number.isFinite(lng) &&
      lat >= -90 &&
      lat <= 90 &&
      lng >= -180 &&
      lng <= 180 &&
      !(lat === 0 && lng === 0)
    );
  }

  private escapeHtml(value: string): string {
    return value
      .replaceAll('&', '&amp;')
      .replaceAll('<', '&lt;')
      .replaceAll('>', '&gt;')
      .replaceAll('"', '&quot;')
      .replaceAll("'", '&#39;');
  }

  private extractErrorMessage(err: HttpErrorResponse, fallback: string): string {
    const body = err.error;
    if (typeof body === 'string' && body.trim()) {
      return body;
    }
    if (body?.detail) {
      return body.detail;
    }
    if (body?.message) {
      return body.message;
    }
    return fallback;
  }
}
