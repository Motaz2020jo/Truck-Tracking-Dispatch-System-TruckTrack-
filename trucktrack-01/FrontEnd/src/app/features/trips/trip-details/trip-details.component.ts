import {
  Component,
  DestroyRef,
  ElementRef,
  OnDestroy,
  OnInit,
  ViewChild,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { CommonModule, Location } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import * as L from 'leaflet';
import { environment } from '../../../../environments/environment';
import { AuthService } from '../../../core/services/auth.service';
import { TripService } from '../../../core/services/trip.service';
import { resolveBackendAssetUrl } from '../../../core/utils/media-url.util';
import {
  PodVerificationStatus,
  TripAlertDto,
  TripReplayAlert,
  TripReplayPing,
  TripReplayResponse,
  TripStopResponse,
} from '../../../core/models/trip.model';
import { PodVerificationPanelComponent } from '../components/pod-verification-panel/pod-verification-panel.component';

@Component({
  selector: 'app-trip-details',
  standalone: true,
  imports: [CommonModule, PodVerificationPanelComponent],
  templateUrl: './trip-details.component.html',
  styleUrl: './trip-details.component.css',
})
export class TripDetailsComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly location = inject(Location);
  private readonly authService = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);
  readonly tripService = inject(TripService);

  private lastMapSignature: string | null = null;
  private lastHandledRealtimeKey: string | null = null;
  private pendingPollTimer: ReturnType<typeof setInterval> | null = null;
  private pendingPollAttempts = 0;
  private readonly maxPendingPollAttempts = 15;

  readonly canManagePod = computed(() => {
    const role = this.authService.getUserRole();
    return role === 'Admin' || role === 'Dispatcher';
  });

  private readonly hasPendingPod = computed(() =>
    (this.tripService.tripDetails()?.stops ?? []).some(
      (s) => s.podVerificationStatus === 'Pending',
    ),
  );

  private readonly serverOrigin = environment.apiUrl.replace(/\/api\/?$/, '');

  @ViewChild('tripMapContainer') private mapContainer?: ElementRef<HTMLDivElement>;

  private map: L.Map | null = null;
  private routeLayer: L.LayerGroup | null = null;
  private replayLayer: L.LayerGroup | null = null;
  private replayMarker: L.CircleMarker | null = null;
  private replayTimer: ReturnType<typeof setInterval> | null = null;

  // [FR-14] Cache road geometries and guard async OSRM renders against stale trips
  private readonly routeCache = new Map<string, L.LatLngExpression[]>();
  private renderSeq = 0;
  private loadedReplayTripId: number | null = null;

  readonly tripId = signal<number | null>(null);
  readonly invalidIdError = signal<string | null>(null);

  // Proof of Delivery (POD) lightbox modal state
  readonly selectedPodStop = signal<TripStopResponse | null>(null);
  readonly brokenPodStopIds = signal<Set<number>>(new Set());

  // Trip Replay state
  readonly replayData = signal<TripReplayResponse | null>(null);
  readonly isLoadingReplay = signal<boolean>(false);
  readonly replayError = signal<string | null>(null);
  readonly isPlaying = signal<boolean>(false);
  readonly replayIndex = signal<number>(0);
  readonly playbackSpeed = signal<1 | 2 | 4>(1);

  readonly canReplay = computed(() => {
    const role = this.authService.getUserRole();
    return role === 'Admin' || role === 'Dispatcher';
  });

  readonly replayPings = computed<TripReplayPing[]>(() => this.replayData()?.pings ?? []);
  readonly replayAlerts = computed<TripReplayAlert[]>(() => this.replayData()?.alerts ?? []);

  readonly currentReplayPing = computed<TripReplayPing | null>(() => {
    const pings = this.replayPings();
    const idx = this.replayIndex();
    return pings[idx] ?? null;
  });

  readonly visibleReplayAlerts = computed<TripReplayAlert[]>(() => {
    const current = this.currentReplayPing();
    const alerts = this.replayAlerts();
    if (!current) return [];
    const currentTime = new Date(current.recordedAt).getTime();
    return alerts.filter((a) => new Date(a.timestamp).getTime() <= currentTime);
  });

  constructor() {
    // Re-render map only when trip, GPS count, or stop arrivals change (prevents flicker on POD updates)
    effect(() => {
      const trip = this.tripService.tripDetails();
      if (!trip) {
        this.destroyMap();
        this.resetReplayState();
        return;
      }

      if (trip.status === 'Completed' && this.canReplay() && this.loadedReplayTripId !== trip.id) {
        this.loadReplay(trip.id);
      }

      const signature = `${trip.id}|${(trip.routePoints ?? []).length}|${this.getSortedStops(
        trip.stops,
      )
        .map((s) => `${s.id}:${s.arrivedAt ?? ''}`)
        .join(',')}`;

      if (signature === this.lastMapSignature) {
        return;
      }
      this.lastMapSignature = signature;

      setTimeout(() => void this.renderRouteMap(trip), 0); // [FR-14] Await async road snapping cleanly
    });

    // Refresh silently when SignalR sends a new update for the open trip
    effect(() => {
      const update = this.tripService.realtimeTripUpdate();
      const currentTripId = this.tripId();
      if (!update || !currentTripId || update.tripId !== currentTripId) return;

      const key = `${update.tripId}:${update.receivedAt ?? ''}:${update.title ?? ''}`;
      if (key === this.lastHandledRealtimeKey) return;
      this.lastHandledRealtimeKey = key;

      this.pendingPollAttempts = 0;
      setTimeout(() => this.tripService.loadTripDetails(currentTripId, true), 0);
    });

    // Poll silently (max 15 x 4s) while any stop is still Pending verification
    effect(() => {
      if (this.hasPendingPod()) {
        this.startPendingPolling();
      } else {
        this.stopPendingPolling();
      }
    });
  }

  ngOnInit(): void {
    this.tripService.startRealtimeUpdates();

    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const rawId = params.get('id');
      const parsedId = rawId ? Number(rawId) : NaN;

      this.stopPendingPolling();
      this.pendingPollAttempts = 0;

      if (!Number.isInteger(parsedId) || parsedId <= 0) {
        this.tripId.set(null);
        this.invalidIdError.set('Invalid trip identifier.');
        return;
      }

      const existingUpdate = this.tripService.realtimeTripUpdate();
      this.lastHandledRealtimeKey = existingUpdate
        ? `${existingUpdate.tripId}:${existingUpdate.receivedAt ?? ''}:${existingUpdate.title ?? ''}`
        : null;

      this.invalidIdError.set(null);
      this.lastMapSignature = null;
      this.tripId.set(parsedId);
      this.tripService.loadTripDetails(parsedId);
    });
  }

  ngOnDestroy(): void {
    this.stopPendingPolling();
    this.selectedPodStop.set(null);
    this.stopReplayTimer();
    this.destroyMap();
    this.tripService.clearTripDetails();
  }

  openPodModal(stop: TripStopResponse): void {
    this.selectedPodStop.set(stop);
  }

  closePodModal(): void {
    this.selectedPodStop.set(null);
  }

  getPodPhotoUrl(url: string | null | undefined): string | null {
    if (!url) return null;
    if (/^https?:\/\//i.test(url)) return url;
    return `${this.serverOrigin}/${url.replace(/^\/+/, '')}`;
  }

  isPodPhotoBroken(stopId: number): boolean {
    return this.brokenPodStopIds().has(stopId);
  }

  markPodPhotoBroken(stopId: number): void {
    this.brokenPodStopIds.update((prev) => {
      const next = new Set(prev);
      next.add(stopId);
      return next;
    });
  }

  loadReplay(tripId: number): void {
    this.loadedReplayTripId = tripId;
    this.isLoadingReplay.set(true);
    this.replayError.set(null);
    this.stopReplayTimer();
    this.replayIndex.set(0);

    this.tripService.getTripReplay(tripId).subscribe({
      next: (data) => {
        this.replayData.set(data);
        this.isLoadingReplay.set(false);
        this.syncReplayMarker();
      },
      error: () => {
        this.replayData.set(null);
        this.isLoadingReplay.set(false);
        this.replayError.set('Failed to load replay data for this completed trip.');
      },
    });
  }

  togglePlay(): void {
    if (this.replayPings().length === 0) return;

    if (this.isPlaying()) {
      this.stopReplayTimer();
      return;
    }

    if (this.replayIndex() >= this.replayPings().length - 1) {
      this.replayIndex.set(0);
    }

    this.isPlaying.set(true);
    this.startReplayTimer();
  }

  setPlaybackSpeed(speed: 1 | 2 | 4): void {
    this.playbackSpeed.set(speed);
    if (this.isPlaying()) {
      this.startReplayTimer();
    }
  }

  onReplaySliderChange(event: Event): void {
    const target = event.target as HTMLInputElement;
    const nextIndex = Number(target.value);
    if (Number.isNaN(nextIndex)) return;

    this.stopReplayTimer();
    this.replayIndex.set(Math.max(0, Math.min(nextIndex, this.replayPings().length - 1)));
    this.syncReplayMarker(true);
  }

  getAlertTimelinePercent(alert: TripReplayAlert): number {
    const pings = this.replayPings();
    if (pings.length < 2) return 0;

    const start = new Date(pings[0].recordedAt).getTime();
    const end = new Date(pings[pings.length - 1].recordedAt).getTime();
    const time = new Date(alert.timestamp).getTime();
    if (end <= start) return 0;

    const pct = ((time - start) / (end - start)) * 100;
    return Math.max(0, Math.min(100, pct));
  }

  jumpToAlert(alert: TripReplayAlert): void {
    const pings = this.replayPings();
    if (pings.length === 0) return;

    const targetTime = new Date(alert.timestamp).getTime();
    let bestIndex = 0;
    let bestDiff = Math.abs(new Date(pings[0].recordedAt).getTime() - targetTime);

    for (let i = 1; i < pings.length; i++) {
      const diff = Math.abs(new Date(pings[i].recordedAt).getTime() - targetTime);
      if (diff < bestDiff) {
        bestDiff = diff;
        bestIndex = i;
      }
    }

    this.stopReplayTimer();
    this.replayIndex.set(bestIndex);
    this.syncReplayMarker(true);
  }

  private startReplayTimer(): void {
    this.stopReplayTimer();
    const intervalMs = Math.round(900 / this.playbackSpeed());

    this.replayTimer = setInterval(() => {
      const total = this.replayPings().length;
      const next = this.replayIndex() + 1;

      if (next >= total) {
        this.stopReplayTimer();
        return;
      }

      this.replayIndex.set(next);
      this.syncReplayMarker(true);
    }, intervalMs);
  }

  private stopReplayTimer(): void {
    if (this.replayTimer) {
      clearInterval(this.replayTimer);
      this.replayTimer = null;
    }
    this.isPlaying.set(false);
  }

  private resetReplayState(): void {
    this.stopReplayTimer();
    this.loadedReplayTripId = null;
    this.replayData.set(null);
    this.replayError.set(null);
    this.replayIndex.set(0);
    this.replayMarker = null;
  }

  private syncReplayMarker(panToMarker = false): void {
    const ping = this.currentReplayPing();
    if (!this.map || !this.replayLayer || !ping) return;

    const latLng: L.LatLngExpression = [ping.latitude, ping.longitude];

    if (!this.replayMarker) {
      this.replayMarker = L.circleMarker(latLng, {
        radius: 9,
        color: '#ffffff',
        fillColor: '#dc2626',
        fillOpacity: 1,
        weight: 3,
      }).addTo(this.replayLayer);
    } else {
      this.replayMarker.setLatLng(latLng);
    }

    this.replayMarker.bindTooltip(`Speed: ${ping.speedKmh.toFixed(1)} km/h`, { direction: 'top' });

    if (panToMarker) {
      this.map.panTo(latLng, { animate: true, duration: 0.25 });
    }
  }

  private async renderRouteMap(
    trip: NonNullable<ReturnType<TripService['tripDetails']>>,
  ): Promise<void> {
    if (!this.mapContainer?.nativeElement) return;

    const seq = ++this.renderSeq; // [FR-14] Track latest render pass to ignore outdated responses

    if (!this.map) {
      this.map = L.map(this.mapContainer.nativeElement).setView([32.5568, 35.8469], 10);
      L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
        attribution: '&copy; OpenStreetMap contributors',
      }).addTo(this.map);
      this.routeLayer = L.layerGroup().addTo(this.map);
      this.replayLayer = L.layerGroup().addTo(this.map);
    }

    this.routeLayer?.clearLayers();
    this.replayLayer?.clearLayers();
    this.replayMarker = null;
    const boundsPoints: L.LatLngExpression[] = [];

    // 1. Travelled polyline (supports lat/lng or latitude/longitude)
    const rawPoints = (trip.routePoints ?? []) as Array<{
      lat?: number;
      lng?: number;
      latitude?: number;
      longitude?: number;
    }>;

    const polylineCoords: L.LatLngExpression[] = rawPoints
      .map((p) => {
        const lat = p.lat ?? p.latitude;
        const lng = p.lng ?? p.longitude;
        return typeof lat === 'number' && typeof lng === 'number'
          ? ([lat, lng] as L.LatLngExpression)
          : null;
      })
      .filter((pt): pt is L.LatLngExpression => pt !== null);

    let fallbackPolyline: L.Polyline | null = null;

    if (polylineCoords.length > 0) {
      // [FR-14] Draw dashed fallback line immediately, then replace with road-snapped route
      fallbackPolyline = L.polyline(polylineCoords, {
        color: '#2563eb',
        weight: 4,
        opacity: 0.55,
        dashArray: '6 6',
      }).addTo(this.routeLayer!);
      boundsPoints.push(...polylineCoords);
    }

    // 2. Sorted stops markers (if lat/lng exist on TripStopResponse)
    const sortedStops = this.getSortedStops(trip.stops) as Array<
      TripStopResponse & { lat?: number; lng?: number; latitude?: number; longitude?: number }
    >;

    const stopCoords: L.LatLngExpression[] = [];

    for (const stop of sortedStops) {
      const lat = stop.lat ?? stop.latitude;
      const lng = stop.lng ?? stop.longitude;
      if (typeof lat !== 'number' || typeof lng !== 'number') continue;

      const isArrived = Boolean(stop.arrivedAt);
      const marker = L.circleMarker([lat, lng], {
        radius: 7,
        color: isArrived ? '#16a34a' : '#d97706',
        fillColor: isArrived ? '#22c55e' : '#f59e0b',
        fillOpacity: 0.9,
        weight: 2,
      }).bindPopup(
        `<strong>#${stop.sequence} ${stop.zoneName}</strong><br/>${stop.zoneType} · ${
          isArrived ? 'Arrived' : 'Pending'
        }`,
      );

      marker.addTo(this.routeLayer!);
      stopCoords.push([lat, lng]);
      boundsPoints.push([lat, lng]);
    }

    if (boundsPoints.length > 0) {
      this.map.fitBounds(L.latLngBounds(boundsPoints), { padding: [28, 28] });
    }

    setTimeout(() => this.map?.invalidateSize(), 0);
    this.syncReplayMarker();

    // [FR-14] Match GPS points to roads with quality checks & segment-by-segment routing fallback
    if (polylineCoords.length >= 2) {
      const snappedCoords = await this.fetchRoadGeometry(polylineCoords);
      if (seq !== this.renderSeq || !this.routeLayer) return;

      if (fallbackPolyline) {
        this.routeLayer.removeLayer(fallbackPolyline);
      }

      L.polyline(snappedCoords, {
        color: '#1d4ed8',
        weight: 5,
        opacity: 0.92,
      }).addTo(this.routeLayer);

      // [FR-14] Include snapped & stop coordinates in bounds so full path stays visible
      const updatedBounds = [...boundsPoints, ...snappedCoords];
      if (updatedBounds.length > 0) {
        this.map.fitBounds(L.latLngBounds(updatedBounds), { padding: [28, 28] });
      }

      // [FR-14] Draw a subtle dashed connector if the last stop is far from the final snapped point
      const lastStop = stopCoords[stopCoords.length - 1] as [number, number] | undefined;
      const lastSnapped = snappedCoords[snappedCoords.length - 1] as [number, number] | undefined;
      if (lastStop && lastSnapped) {
        const dist = Math.hypot(lastStop[0] - lastSnapped[0], lastStop[1] - lastSnapped[1]);
        if (dist > 0.003) {
          L.polyline([lastSnapped, lastStop], {
            color: '#16a34a',
            weight: 3,
            opacity: 0.75,
            dashArray: '5 6',
          }).addTo(this.routeLayer);
        }
      }
    } else if (stopCoords.length >= 2) {
      // [FR-14] Planned road fallback when GPS breadcrumbs are insufficient (< 2 points)
      const plannedCoords = await this.fetchSegmentedRoute(stopCoords);
      if (seq !== this.renderSeq || !this.routeLayer) return;

      L.polyline(plannedCoords, {
        color: '#64748b',
        weight: 4,
        opacity: 0.8,
        dashArray: '8 8',
      }).addTo(this.routeLayer);

      const stopBounds = [...boundsPoints, ...plannedCoords];
      if (stopBounds.length > 0) {
        this.map.fitBounds(L.latLngBounds(stopBounds), { padding: [28, 28] });
      }
    }
  }

  // [FR-14] Validate OSRM match quality; fall back to segment-by-segment routing on low confidence or nulls
  private async fetchRoadGeometry(coords: L.LatLngExpression[]): Promise<L.LatLngExpression[]> {
    if (coords.length < 2) return coords;

    const key = `match:${coords
      .map((pt) => {
        const [lat, lng] = pt as [number, number];
        return `${lat.toFixed(5)},${lng.toFixed(5)}`;
      })
      .join(';')}`;

    const cached = this.routeCache.get(key);
    if (cached) return cached;

    const lonLatPath = coords
      .map((pt) => {
        const [lat, lng] = pt as [number, number];
        return `${lng},${lat}`;
      })
      .join(';');

    const matchUrl = `https://router.project-osrm.org/match/v1/driving/${lonLatPath}?overview=full&geometries=geojson&tidy=true`;

    try {
      const res = await fetch(matchUrl);
      if (res.ok) {
        const data = (await res.json()) as {
          code?: string;
          matchings?: Array<{
            confidence?: number;
            geometry?: { coordinates?: Array<[number, number]> };
          }>;
          tracepoints?: Array<unknown>;
        };

        const matching = data.matchings?.[0];
        const confidence = matching?.confidence ?? 0;
        const tracepoints = data.tracepoints ?? [];
        const nullRatio =
          tracepoints.length > 0
            ? tracepoints.filter((tp) => tp === null || tp === undefined).length /
              tracepoints.length
            : 1; // [FR-14] Treat missing tracepoints as unreliable match quality

        const parts = (data.matchings ?? [])
          .map((m) => m.geometry?.coordinates ?? [])
          .filter((g) => g.length >= 2);

        // [FR-14] Accept map matching only when confidence and tracepoint coverage are reasonable
        if (data.code === 'Ok' && parts.length > 0 && confidence >= 0.05 && nullRatio <= 0.35) {
          const merged: L.LatLngExpression[] = [];
          for (const g of parts) {
            for (const [lng, lat] of g) {
              const pt: L.LatLngExpression = [lat, lng];
              const last = merged[merged.length - 1] as [number, number] | undefined;
              if (!last || last[0] !== lat || last[1] !== lng) {
                merged.push(pt);
              }
            }
          }

          const lastCoord = coords[coords.length - 1] as [number, number];
          const lastMerged = merged[merged.length - 1] as [number, number] | undefined;
          if (lastMerged) {
            const dist = Math.hypot(lastMerged[0] - lastCoord[0], lastMerged[1] - lastCoord[1]);
            if (dist > 0.002) {
              merged.push(lastCoord);
            }
          }

          if (merged.length >= 2) {
            this.routeCache.set(key, merged);
            return merged;
          }
        }
      }
    } catch {
      // Fall through to segment-by-segment routing
    }

    // [FR-14] Segment-by-segment routing handles sparse or inter-city GPS traces better than one match call
    const segmented = await this.fetchSegmentedRoute(coords);
    this.routeCache.set(key, segmented);
    return segmented;
  }

  // [FR-14] Route each consecutive coordinate pair separately to avoid cross-city match dropouts
  private async fetchSegmentedRoute(coords: L.LatLngExpression[]): Promise<L.LatLngExpression[]> {
    if (coords.length < 2) return coords;

    const merged: L.LatLngExpression[] = [];

    for (let i = 0; i < coords.length - 1; i++) {
      const [latA, lngA] = coords[i] as [number, number];
      const [latB, lngB] = coords[i + 1] as [number, number];
      const segKey = `seg:${latA.toFixed(5)},${lngA.toFixed(5)}->${latB.toFixed(5)},${lngB.toFixed(5)}`;

      let segmentCoords = this.routeCache.get(segKey);
      if (!segmentCoords) {
        const url = `https://router.project-osrm.org/route/v1/driving/${lngA},${latA};${lngB},${latB}?overview=full&geometries=geojson`;
        try {
          const res = await fetch(url);
          if (res.ok) {
            const data = (await res.json()) as {
              routes?: Array<{ geometry?: { coordinates?: Array<[number, number]> } }>;
            };
            const line = data.routes?.[0]?.geometry?.coordinates;
            if (line && line.length >= 2) {
              segmentCoords = line.map(([lng, lat]) => [lat, lng] as L.LatLngExpression);
            }
          }
        } catch {
          // Ignore per-segment network errors and fall back to straight segment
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

  private destroyMap(): void {
    this.renderSeq++; // [FR-14] Invalidate any in-flight OSRM road fetch on teardown
    this.lastMapSignature = null;
    if (this.map) {
      this.map.remove();
      this.map = null;
      this.routeLayer = null;
      this.replayLayer = null;
      this.replayMarker = null;
    }
  }

  private startPendingPolling(): void {
    if (this.pendingPollTimer !== null) return;
    this.pendingPollTimer = setInterval(() => {
      const id = this.tripId();
      if (!id || !this.hasPendingPod() || this.pendingPollAttempts >= this.maxPendingPollAttempts) {
        this.stopPendingPolling();
        return;
      }
      this.pendingPollAttempts++;
      this.tripService.loadTripDetails(id, true);
    }, 4000);
  }

  private stopPendingPolling(): void {
    if (this.pendingPollTimer !== null) {
      clearInterval(this.pendingPollTimer);
      this.pendingPollTimer = null;
    }
  }

  onPodUpdated(): void {
    const id = this.tripId();
    if (!id) return;
    this.pendingPollAttempts = 0;
    this.tripService.loadTripDetails(id, true);
  }

  getPhotoUrl(photoUrl?: string | null): string | null {
    return resolveBackendAssetUrl(photoUrl);
  }

  getPodBadgeClass(status: PodVerificationStatus | null | undefined): string {
    switch (status) {
      case 'Verified':
        return 'bg-success-subtle text-success-emphasis border border-success-subtle';
      case 'Flagged':
        return 'bg-danger-subtle text-danger-emphasis border border-danger-subtle';
      case 'Pending':
        return 'bg-warning-subtle text-warning-emphasis border border-warning-subtle';
      case 'Unavailable':
        return 'bg-secondary-subtle text-secondary-emphasis border border-secondary-subtle';
      default:
        return 'bg-light text-secondary border';
    }
  }

  goBack(): void {
    const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
    if (returnUrl) {
      this.router.navigateByUrl(returnUrl);
      return;
    }

    if (window.history.length > 1) {
      this.location.back();
    } else {
      const fallback = this.authService.getUserRole() === 'Driver' ? '/my-trips' : '/trips';
      this.router.navigate([fallback]);
    }
  }

  retry(): void {
    const id = this.tripId();
    if (id) {
      this.tripService.loadTripDetails(id);
    }
  }

  getSortedStops(stops: TripStopResponse[] | undefined): TripStopResponse[] {
    return [...(stops ?? [])].sort((a, b) => a.sequence - b.sequence);
  }

  getSortedAlerts(alerts: TripAlertDto[] | undefined): TripAlertDto[] {
    return [...(alerts ?? [])].sort(
      (a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime(),
    );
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

  getAlertBadgeClass(status: string | undefined): string {
    switch (status?.toLowerCase()) {
      case 'resolved':
        return 'bg-success-subtle text-success-emphasis';
      case 'acknowledged':
        return 'bg-warning-subtle text-warning-emphasis';
      default:
        return 'bg-danger-subtle text-danger-emphasis';
    }
  }
}