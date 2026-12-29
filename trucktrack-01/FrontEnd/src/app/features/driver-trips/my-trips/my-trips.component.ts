import {
  Component,
  DestroyRef,
  OnDestroy,
  OnInit,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, finalize, of, switchMap, tap } from 'rxjs';
import { TripService } from '../../../core/services/trip.service';
import {
  PodVerificationStatus,
  TripResponse,
  TripStatus,
  TripStopResponse,
} from '../../../core/models/trip.model';
import {
  PodModalMode,
  RecordPodModalComponent,
} from './components/record-pod-modal/record-pod-modal.component';
import { extractApiErrorMessage } from '../../../core/utils/http-error.util';
import { resolveBackendAssetUrl } from '../../../core/utils/media-url.util';

type DriverFilterTab = 'ALL' | 'Dispatched' | 'InTransit' | 'Planned' | 'Delivered' | 'Completed';

interface PodModalTarget {
  trip: TripResponse;
  stop: TripStopResponse;
  mode: PodModalMode;
}

@Component({
  selector: 'app-my-trips',
  standalone: true,
  imports: [CommonModule, RouterLink, DatePipe, RecordPodModalComponent],
  templateUrl: './my-trips.component.html',
  styleUrl: './my-trips.component.css',
  host: {
    '(document:keydown.escape)': 'closeLightbox()',
  },
})
export class MyTripsComponent implements OnInit, OnDestroy {
  private readonly tripService = inject(TripService);
  private readonly destroyRef = inject(DestroyRef);

  // State signals
  readonly trips = signal<TripResponse[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly selectedTab = signal<DriverFilterTab>('ALL');

  // Action state signals
  readonly startingTripId = signal<number | null>(null);
  readonly actionSuccess = signal<string | null>(null);
  readonly actionError = signal<string | null>(null);

  // FR-20 POD modal & photo lightbox state
  readonly selectedPodTarget = signal<PodModalTarget | null>(null);
  readonly lightboxPhotoUrl = signal<string | null>(null);

  private pendingPollTimer: ReturnType<typeof setInterval> | null = null;
  private pendingPollAttempts = 0;
  private readonly maxPendingPollAttempts = 15;

  readonly filterTabs: { label: string; value: DriverFilterTab }[] = [
    { label: 'All', value: 'ALL' },
    { label: 'In Transit', value: 'InTransit' },
    { label: 'Dispatched', value: 'Dispatched' },
    { label: 'Planned', value: 'Planned' },
    { label: 'Delivered', value: 'Delivered' },
    { label: 'Completed', value: 'Completed' },
  ];

  // Derived signals
  readonly activeInTransitTrip = computed(
    () => this.trips().find((t) => t.status === 'InTransit') ?? null,
  );

  readonly hasActiveInTransitTrip = computed(() => this.activeInTransitTrip() !== null);

  readonly hasPendingPodVerification = computed(() =>
    this.trips().some((trip) =>
      (trip.stops ?? []).some((stop) => stop.podVerificationStatus === 'Pending'),
    ),
  );

  private readonly loadTrigger$ = new Subject<{ status: TripStatus | ''; silent: boolean }>();
  readonly brokenPhotoStopIds = signal<Set<number>>(new Set());

  constructor() {
    this.loadTrigger$
      .pipe(
        tap(({ silent }) => {
          if (!silent) {
            this.isLoading.set(true);
            this.errorMessage.set(null);
          }
        }),
        switchMap(({ status, silent }) =>
          this.tripService.getMyTrips(status).pipe(
            catchError((err: HttpErrorResponse) => {
              if (!silent) {
                this.errorMessage.set(
                  extractApiErrorMessage(err, `Failed to load your trips (Status: ${err.status}).`),
                );
              }
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((res) => {
        if (res) {
          this.trips.set(res);
        }
        this.isLoading.set(false);
      });

    let lastHandledTripUpdateKey: string | null = null;

    // React to centralized real-time trip updates via NotificationService
    effect(() => {
      const update = this.tripService.realtimeTripUpdate();
      if (!update) return;

      const key = `${update.tripId}:${update.receivedAt ?? ''}:${update.title ?? ''}`;
      if (key === lastHandledTripUpdateKey) return;
      lastHandledTripUpdateKey = key;

      const existsInList = this.trips().some((trip) => trip.id === update.tripId);
      if (existsInList) {
        this.pendingPollAttempts = 0;
        this.refreshTrips(true);
      }
    });

    // Poll silently while any loaded trip has a Pending POD verification
    effect(() => {
      if (this.hasPendingPodVerification()) {
        this.startPendingPolling();
      } else {
        this.stopPendingPolling();
      }
    });
  }

  ngOnInit(): void {
    this.tripService.startRealtimeUpdates();
    this.refreshTrips();
  }

  ngOnDestroy(): void {
    this.stopPendingPolling();
  }

  selectTab(tab: DriverFilterTab): void {
    if (this.selectedTab() === tab) return;
    this.selectedTab.set(tab);
    this.refreshTrips();
  }

  refreshTrips(silent = false): void {
    const tab = this.selectedTab();
    this.loadTrigger$.next({ status: tab === 'ALL' ? '' : tab, silent });
  }

  getSortedStops(trip: TripResponse): TripStopResponse[] {
    if (!trip.stops || trip.stops.length === 0) return [];
    return [...trip.stops].sort((a, b) => a.sequence - b.sequence);
  }

  canStartTrip(trip: TripResponse): boolean {
    return (
      trip.status === 'Dispatched' &&
      !this.hasActiveInTransitTrip() &&
      this.startingTripId() === null
    );
  }

  hasPod(stop: TripStopResponse): boolean {
    return Boolean(stop.receiverName?.trim() || stop.podPhotoUrl);
  }

  canRecordPod(trip: TripResponse, stop: TripStopResponse): boolean {
    return (
      (trip.status === 'InTransit' || trip.status === 'Delivered') &&
      stop.zoneType === 'Delivery' &&
      !this.hasPod(stop)
    );
  }

  canReuploadPod(trip: TripResponse, stop: TripStopResponse): boolean {
    return (
      stop.zoneType === 'Delivery' &&
      stop.podReuploadRequestedAt !== null &&
      trip.status !== 'Completed' &&
      trip.status !== 'Cancelled'
    );
  }

  openPodModal(trip: TripResponse, stop: TripStopResponse, mode: PodModalMode = 'record'): void {
    if (mode === 'reupload') {
      if (!this.canReuploadPod(trip, stop)) return;
    } else if (!this.canRecordPod(trip, stop)) {
      return;
    }

    this.actionError.set(null);
    this.selectedPodTarget.set({ trip, stop, mode });
  }

  closePodModal(): void {
    this.selectedPodTarget.set(null);
  }

  onPodRecorded(updatedTrip: TripResponse): void {
    const target = this.selectedPodTarget();
    const previousStatus = target?.trip.status;
    const isReupload = target?.mode === 'reupload';
    this.selectedPodTarget.set(null);
    this.actionError.set(null);
    this.pendingPollAttempts = 0;

    this.trips.update((current) =>
      current.map((trip) => (trip.id === updatedTrip.id ? updatedTrip : trip)),
    );

    if (isReupload) {
      this.actionSuccess.set(
        `Proof of delivery re-uploaded for trip ${updatedTrip.reference}. Verification is in progress.`,
      );
    } else if (updatedTrip.status === 'Delivered' && previousStatus !== 'Delivered') {
      this.actionSuccess.set(
        `Proof of delivery recorded. All delivery stops are complete — trip ${updatedTrip.reference} is now Delivered!`,
      );
    } else {
      this.actionSuccess.set(
        `Proof of delivery recorded successfully for trip ${updatedTrip.reference}.`,
      );
    }

    this.refreshTrips(true);
  }

  getPhotoUrl(photoUrl?: string | null): string | null {
    return resolveBackendAssetUrl(photoUrl);
  }

  openLightbox(photoUrl?: string | null): void {
    const fullUrl = this.getPhotoUrl(photoUrl);
    if (fullUrl) {
      this.lightboxPhotoUrl.set(fullUrl);
    }
  }

  closeLightbox(): void {
    this.lightboxPhotoUrl.set(null);
  }

  onStartTrip(trip: TripResponse): void {
    if (!this.canStartTrip(trip)) return;

    this.startingTripId.set(trip.id);
    this.actionSuccess.set(null);
    this.actionError.set(null);

    this.tripService
      .startTrip(trip.id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.startingTripId.set(null)),
      )
      .subscribe({
        next: (updatedTrip) => {
          this.actionSuccess.set(`Trip ${updatedTrip.reference} is now In Transit. Drive safely!`);
          this.refreshTrips();
        },
        error: (err: HttpErrorResponse) => {
          this.actionError.set(
            extractApiErrorMessage(
              err,
              'Unable to start this trip. Please check your truck/licence status or active trips.',
            ),
          );
        },
      });
  }

  getStatusBadgeClass(status: string): string {
    switch (status) {
      case 'Planned':
        return 'bg-secondary';
      case 'Dispatched':
        return 'bg-info text-dark';
      case 'InTransit':
        return 'bg-primary';
      case 'Delivered':
      case 'Completed':
        return 'bg-success';
      case 'Cancelled':
        return 'bg-danger';
      default:
        return 'bg-secondary';
    }
  }

  getPodVerificationBadgeClass(status: PodVerificationStatus | null | undefined): string {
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

  markPhotoBroken(stopId: number): void {
    this.brokenPhotoStopIds.update((prev) => {
      const next = new Set(prev);
      next.add(stopId);
      return next;
    });
  }

  isPhotoBroken(stopId: number): boolean {
    return this.brokenPhotoStopIds().has(stopId);
  }

  private startPendingPolling(): void {
    if (this.pendingPollTimer !== null) return;
    this.pendingPollTimer = setInterval(() => {
      if (
        !this.hasPendingPodVerification() ||
        this.pendingPollAttempts >= this.maxPendingPollAttempts
      ) {
        this.stopPendingPolling();
        return;
      }
      this.pendingPollAttempts++;
      this.refreshTrips(true);
    }, 4000);
  }

  private stopPendingPolling(): void {
    if (this.pendingPollTimer !== null) {
      clearInterval(this.pendingPollTimer);
      this.pendingPollTimer = null;
    }
  }
}
