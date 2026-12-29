import { Component, DestroyRef, OnInit, computed, effect, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router'; // [FR-14] Added ActivatedRoute & Router to persist pagination in URL
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, finalize, forkJoin, of, switchMap, tap } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { TripService } from '../../../core/services/trip.service';
import { CustomerDto } from '../../../core/models/customer.model';
import {
  AvailableTruckOption,
  DriverOption,
  TripFilterParams,
  TripLifecycleResponseDto,
  TripResponse,
  TripStatus,
  TripStopResponse,
} from '../../../core/models/trip.model';
import { AssignTripModalComponent } from '../components/assign-trip-modal/assign-trip-modal.component';

@Component({
  selector: 'app-trip-list',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, DatePipe, AssignTripModalComponent],
  templateUrl: './trip-list.component.html',
  styleUrl: './trip-list.component.css',
  host: {
    '(document:keydown.escape)': 'onEscapeKey()',
  },
})
export class TripListComponent implements OnInit {
  private readonly tripService = inject(TripService);
  private readonly route = inject(ActivatedRoute); // [FR-14] Read query params for back-navigation state
  private readonly router = inject(Router); // [FR-14] Sync page/pageSize query params
  private readonly destroyRef = inject(DestroyRef);

  // Table & pagination state signals
  readonly trips = signal<TripResponse[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);

  // Filter & sorting state signals (FR-13)
  readonly searchTerm = signal('');
  readonly selectedStatus = signal<TripStatus | ''>('');
  readonly selectedCustomerId = signal<number | null>(null);
  readonly selectedDriverId = signal<number | null>(null);
  readonly selectedTruckId = signal<number | null>(null);
  readonly fromDate = signal('');
  readonly toDate = signal('');
  readonly sortBy = signal<string>('plannedStart');
  readonly sortDescending = signal<boolean>(true);

  private readonly appliedFilters = signal<
    Omit<TripFilterParams, 'pageNumber' | 'pageSize' | 'sortBy' | 'sortDescending'>
  >({
    search: '',
    status: '',
    customerId: null,
    driverId: null,
    truckId: null,
    fromDate: '',
    toDate: '',
  });

  readonly pageNumber = signal(1);
  readonly pageSize = signal(10);
  readonly totalCount = signal(0);
  readonly totalPages = signal(0);

  // Dropdown options signals
  readonly customers = signal<CustomerDto[]>([]);
  readonly drivers = signal<DriverOption[]>([]);
  readonly trucks = signal<AvailableTruckOption[]>([]);

  readonly statuses: TripStatus[] = [
    'Planned',
    'Dispatched',
    'InTransit',
    'Delivered',
    'Completed',
    'Cancelled',
  ];

  // Action & modal signals
  readonly selectedTripForAssign = signal<TripResponse | null>(null);
  readonly dispatchingTripId = signal<number | null>(null);
  readonly actionSuccess = signal<string | null>(null);
  readonly actionError = signal<string | null>(null);

  // FR-12 Close Trip modal state
  readonly selectedTripForClose = signal<TripResponse | null>(null);
  readonly closingTripId = signal<number | null>(null);
  readonly isSubmittingClose = signal(false);
  readonly closeModalError = signal<string | null>(null);
  readonly brokenPodStopIds = signal<Set<number>>(new Set());

  // FR-12 Cancel Trip modal state
  readonly selectedTripForCancel = signal<TripResponse | null>(null);
  readonly cancellingTripId = signal<number | null>(null);
  readonly isSubmittingCancel = signal(false);
  readonly cancelReason = signal('');
  readonly cancelReasonError = signal<string | null>(null);
  readonly cancelModalError = signal<string | null>(null);

  // Export report state
  readonly isExporting = signal(false);
  readonly exportError = signal<string | null>(null);

  // Computed signals for UI state
  readonly hasActiveFilters = computed(() => {
    const applied = this.appliedFilters();
    return Boolean(
      this.searchTerm().trim() ||
      this.selectedStatus() ||
      this.selectedCustomerId() !== null ||
      this.selectedDriverId() !== null ||
      this.selectedTruckId() !== null ||
      this.fromDate() ||
      this.toDate() ||
      applied.search ||
      applied.status ||
      applied.customerId !== null ||
      applied.driverId !== null ||
      applied.truckId !== null ||
      applied.fromDate ||
      applied.toDate,
    );
  });

  readonly closeDeliveryStops = computed<TripStopResponse[]>(() => {
    const trip = this.selectedTripForClose();
    if (!trip?.stops || trip.stops.length === 0) return [];
    return [...trip.stops]
      .filter((stop) => stop.zoneType === 'Delivery')
      .sort((a, b) => a.sequence - b.sequence);
  });

  readonly showingStart = computed(() => {
    if (this.totalCount() === 0) return 0;
    return (this.pageNumber() - 1) * this.pageSize() + 1;
  });

  readonly showingEnd = computed(() =>
    Math.min(this.pageNumber() * this.pageSize(), this.totalCount()),
  );

  readonly visiblePages = computed(() => {
    const total = this.totalPages();
    const current = this.pageNumber();
    const delta = 2;
    const pages: number[] = [];

    for (let i = Math.max(1, current - delta); i <= Math.min(total, current + delta); i++) {
      pages.push(i);
    }
    return pages;
  });

  private readonly loadTrigger$ = new Subject<TripFilterParams>();

  constructor() {
    // Cancel stale HTTP requests automatically with switchMap
    this.loadTrigger$
      .pipe(
        tap(() => {
          this.isLoading.set(true);
          this.errorMessage.set(null);
        }),
        switchMap((params) =>
          this.tripService.getTrips(params).pipe(
            catchError((err: HttpErrorResponse) => {
              this.errorMessage.set(
                err.error?.detail ||
                  err.error?.message ||
                  `Failed to load trips (Status: ${err.status}).`,
              );
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((res) => {
        if (res) {
          this.trips.set(res.items ?? []);
          this.totalCount.set(res.totalCount);
          this.totalPages.set(res.totalPages);
        }
        this.isLoading.set(false);
      });

    let lastHandledTripUpdateKey: string | null = null;

    // React to centralized real-time trip updates via NotificationService
    effect(() => {
      const update = this.tripService.realtimeTripUpdate();
      if (!update) return;

      const key = `${update.tripId}`;
      if (key === lastHandledTripUpdateKey) return;
      lastHandledTripUpdateKey = key;

      const existsInCurrentPage = this.trips().some((trip) => trip.id === update.tripId);
      if (existsInCurrentPage) {
        this.triggerLoad();
      }
    });
  }

  ngOnInit(): void {
    // [FR-14] Restore pagination state from URL query params when returning from Trip Details
    const queryPage = Number(this.route.snapshot.queryParamMap.get('page'));
    if (Number.isInteger(queryPage) && queryPage > 0) {
      this.pageNumber.set(queryPage);
    }

    const querySize = Number(this.route.snapshot.queryParamMap.get('pageSize'));
    if (Number.isInteger(querySize) && querySize > 0) {
      this.pageSize.set(querySize);
    }

    this.tripService.startRealtimeUpdates();
    this.loadFilterOptions();
    this.triggerLoad();
  }

  loadTrips(): void {
    this.triggerLoad();
  }

  onEscapeKey(): void {
    if (this.selectedTripForClose()) {
      this.dismissCloseModal();
    } else if (this.selectedTripForCancel()) {
      this.dismissCancelModal();
    }
  }

  private triggerLoad(): void {
    const filters = this.appliedFilters();
    this.loadTrigger$.next({
      pageNumber: this.pageNumber(),
      pageSize: this.pageSize(),
      search: filters.search,
      status: filters.status,
      customerId: filters.customerId,
      driverId: filters.driverId,
      truckId: filters.truckId,
      fromDate: filters.fromDate,
      toDate: filters.toDate,
      sortBy: this.sortBy(),
      sortDescending: this.sortDescending(),
    });
  }

  private loadFilterOptions(): void {
    forkJoin({
      customers: this.tripService.getCustomersForFilter().pipe(catchError(() => of(null))),
      trucks: this.tripService.getTrucksForFilter().pipe(catchError(() => of(null))),
      drivers: this.tripService.getDriversForFilter().pipe(catchError(() => of([]))),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(({ customers, trucks, drivers }) => {
        if (customers?.items) {
          this.customers.set(customers.items);
        }
        if (trucks?.items) {
          this.trucks.set(trucks.items);
        }
        if (Array.isArray(drivers)) {
          this.drivers.set(drivers);
        }
      });
  }

  onSearchInput(value: string): void {
    this.searchTerm.set(value);
  }

  onStatusChange(value: TripStatus | ''): void {
    this.selectedStatus.set(value);
  }

  onCustomerChange(value: number | null): void {
    this.selectedCustomerId.set(value);
  }

  onDriverChange(value: number | null): void {
    this.selectedDriverId.set(value);
  }

  onTruckChange(value: number | null): void {
    this.selectedTruckId.set(value);
  }

  onFromDateChange(value: string): void {
    this.fromDate.set(value);
  }

  onToDateChange(value: string): void {
    this.toDate.set(value);
  }

  applyFilters(): void {
    this.appliedFilters.set({
      search: this.searchTerm().trim(),
      status: this.selectedStatus(),
      customerId: this.selectedCustomerId(),
      driverId: this.selectedDriverId(),
      truckId: this.selectedTruckId(),
      fromDate: this.fromDate(),
      toDate: this.toDate(),
    });
    this.pageNumber.set(1);
    this.persistPaginationInUrl(); // [FR-14] Reset page param to 1 on filter apply
    this.triggerLoad();
  }

  resetFilters(): void {
    this.searchTerm.set('');
    this.selectedStatus.set('');
    this.selectedCustomerId.set(null);
    this.selectedDriverId.set(null);
    this.selectedTruckId.set(null);
    this.fromDate.set('');
    this.toDate.set('');
    this.appliedFilters.set({
      search: '',
      status: '',
      customerId: null,
      driverId: null,
      truckId: null,
      fromDate: '',
      toDate: '',
    });
    this.pageNumber.set(1);
    this.persistPaginationInUrl(); // [FR-14] Reset page param to 1 on filter reset
    this.triggerLoad();
  }

  onSort(column: string): void {
    if (this.sortBy() === column) {
      this.sortDescending.update((desc) => !desc);
    } else {
      this.sortBy.set(column);
      this.sortDescending.set(false);
    }
    this.pageNumber.set(1);
    this.persistPaginationInUrl(); // [FR-14] Reset page param to 1 on sort change
    this.triggerLoad();
  }

  changePage(newPage: number): void {
    if (newPage < 1 || newPage > this.totalPages() || newPage === this.pageNumber()) return;
    this.pageNumber.set(newPage);
    this.persistPaginationInUrl(); // [FR-14] Keep current page in URL
    this.triggerLoad();
  }

  onPageSizeChange(newSize: number): void {
    this.pageSize.set(Number(newSize));
    this.pageNumber.set(1);
    this.persistPaginationInUrl(); // [FR-14] Keep updated pageSize in URL
    this.triggerLoad();
  }

  // [FR-14] Persist pagination params without adding extra browser history entries
  private persistPaginationInUrl(): void {
    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        page: this.pageNumber(),
        pageSize: this.pageSize(),
      },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  getOriginZone(trip: TripResponse): string {
    if (!trip.stops || trip.stops.length === 0) return '—';
    const sorted = [...trip.stops].sort((a, b) => a.sequence - b.sequence);
    return sorted[0].zoneName;
  }

  getDestinationZone(trip: TripResponse): string {
    if (!trip.stops || trip.stops.length === 0) return '—';
    const sorted = [...trip.stops].sort((a, b) => a.sequence - b.sequence);
    return sorted[sorted.length - 1].zoneName;
  }

  openAssignModal(trip: TripResponse): void {
    this.selectedTripForAssign.set(trip);
  }

  closeAssignModal(): void {
    this.selectedTripForAssign.set(null);
  }

  onTripAssigned(updatedTrip: TripResponse): void {
    this.trips.update((list) => list.map((t) => (t.id === updatedTrip.id ? updatedTrip : t)));
    this.selectedTripForAssign.set(null);
  }

  getStatusBadgeClass(status: string): string {
    switch (status) {
      case 'Planned':
        return 'bg-secondary';
      case 'Dispatched':
        return 'bg-info text-dark';
      case 'InTransit':
      case 'InProgress':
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

  canDispatch(trip: TripResponse): boolean {
    return (
      trip.status === 'Planned' &&
      trip.truckId !== null &&
      trip.truckId !== undefined &&
      trip.driverId !== null &&
      trip.driverId !== undefined
    );
  }

  canClose(trip: TripResponse): boolean {
    return trip.status === 'Delivered';
  }

  canCancel(trip: TripResponse): boolean {
    return trip.status === 'Planned' || trip.status === 'Dispatched';
  }

  onDispatchTrip(trip: TripResponse): void {
    if (this.dispatchingTripId() !== null || !this.canDispatch(trip)) {
      return;
    }

    this.dispatchingTripId.set(trip.id);
    this.actionSuccess.set(null);
    this.actionError.set(null);

    this.tripService
      .dispatchTrip(trip.id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.dispatchingTripId.set(null)),
      )
      .subscribe({
        next: (res: TripLifecycleResponseDto) => {
          this.trips.update((currentTrips) =>
            currentTrips.map((item) =>
              item.id === trip.id
                ? {
                    ...item,
                    status: res?.status ?? 'Dispatched',
                  }
                : item,
            ),
          );

          const label = trip.reference || `#${trip.id}`;
          this.actionSuccess.set(res?.message || `Trip ${label} has been dispatched successfully.`);
          if (this.appliedFilters().status) {
            this.triggerLoad();
          }
        },
        error: (err: HttpErrorResponse) => {
          this.actionError.set(
            this.extractErrorMessage(
              err,
              'Unable to dispatch trip. Verify truck/driver availability and try again.',
            ),
          );
        },
      });
  }

  // FR-12 Close Trip actions
  openCloseModal(trip: TripResponse): void {
    if (!this.canClose(trip)) return;
    this.closeModalError.set(null);
    this.brokenPodStopIds.set(new Set());
    this.selectedTripForClose.set(trip);
  }

  dismissCloseModal(): void {
    if (this.isSubmittingClose()) return;
    this.resetCloseModal();
  }

  onCloseBackdropClick(event: MouseEvent): void {
    if (event.target === event.currentTarget) {
      this.dismissCloseModal();
    }
  }

  confirmCloseTrip(): void {
    const trip = this.selectedTripForClose();
    if (!trip || this.isSubmittingClose()) return;

    this.isSubmittingClose.set(true);
    this.closingTripId.set(trip.id);
    this.closeModalError.set(null);
    this.actionSuccess.set(null);
    this.actionError.set(null);

    this.tripService
      .closeTrip(trip.id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.isSubmittingClose.set(false);
          this.closingTripId.set(null);
        }),
      )
      .subscribe({
        next: (updatedTrip) => {
          this.trips.update((currentTrips) =>
            currentTrips.map((item) => (item.id === updatedTrip.id ? updatedTrip : item)),
          );
          this.resetCloseModal();

          const label = updatedTrip.reference || trip.reference || `#${trip.id}`;
          const truckNote = updatedTrip.truckPlateNumber
            ? ` Truck ${updatedTrip.truckPlateNumber} is now available.`
            : '';
          this.actionSuccess.set(
            `Trip ${label} has been closed and marked as Completed.${truckNote}`,
          );

          if (this.appliedFilters().status) {
            this.triggerLoad();
          }
        },
        error: (err: HttpErrorResponse) => {
          this.closeModalError.set(
            this.extractErrorMessage(
              err,
              'Unable to close this trip. Only Delivered trips can be closed.',
            ),
          );
        },
      });
  }

  getPhotoUrl(photoUrl?: string | null): string | null {
    if (!photoUrl) return null;
    if (photoUrl.startsWith('http://') || photoUrl.startsWith('https://')) {
      return photoUrl;
    }
    const backendOrigin = environment.apiUrl.replace(/\/api\/?$/, '');
    const normalizedPath = photoUrl.startsWith('/') ? photoUrl : `/${photoUrl}`;
    return `${backendOrigin}${normalizedPath}`;
  }

  markPodPhotoBroken(stopId: number): void {
    this.brokenPodStopIds.update((prev) => {
      const next = new Set(prev);
      next.add(stopId);
      return next;
    });
  }

  isPodPhotoBroken(stopId: number): boolean {
    return this.brokenPodStopIds().has(stopId);
  }

  // FR-12 Cancel Trip actions
  openCancelModal(trip: TripResponse): void {
    if (!this.canCancel(trip)) return;
    this.cancelReason.set('');
    this.cancelReasonError.set(null);
    this.cancelModalError.set(null);
    this.selectedTripForCancel.set(trip);
  }

  dismissCancelModal(): void {
    if (this.isSubmittingCancel()) return;
    this.resetCancelModal();
  }

  onCancelBackdropClick(event: MouseEvent): void {
    if (event.target === event.currentTarget) {
      this.dismissCancelModal();
    }
  }

  onCancelReasonChange(value: string): void {
    this.cancelReason.set(value);
    if (this.cancelReasonError() && value.trim()) {
      this.cancelReasonError.set(null);
    }
    if (this.cancelModalError()) {
      this.cancelModalError.set(null);
    }
  }

  confirmCancelTrip(): void {
    const trip = this.selectedTripForCancel();
    if (!trip || this.isSubmittingCancel()) return;

    const reason = this.cancelReason().trim();
    if (!reason) {
      this.cancelReasonError.set('Cancellation reason is required.');
      return;
    }

    this.isSubmittingCancel.set(true);
    this.cancellingTripId.set(trip.id);
    this.cancelReasonError.set(null);
    this.cancelModalError.set(null);
    this.actionSuccess.set(null);
    this.actionError.set(null);

    this.tripService
      .cancelTrip(trip.id, reason)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.isSubmittingCancel.set(false);
          this.cancellingTripId.set(null);
        }),
      )
      .subscribe({
        next: (updatedTrip) => {
          this.trips.update((currentTrips) =>
            currentTrips.map((item) => (item.id === updatedTrip.id ? updatedTrip : item)),
          );
          this.resetCancelModal();

          const label = updatedTrip.reference || trip.reference || `#${trip.id}`;
          this.actionSuccess.set(`Trip ${label} has been cancelled.`);

          if (this.appliedFilters().status) {
            this.triggerLoad();
          }
        },
        error: (err: HttpErrorResponse) => {
          this.cancelModalError.set(
            this.extractErrorMessage(
              err,
              'Unable to cancel this trip. Please check the trip status and reason.',
            ),
          );
        },
      });
  }

  exportTripsReport(): void {
    if (this.fromDate() && !this.toDate()) {
      this.exportError.set('Please select an end date.');
      return;
    }

    if (!this.fromDate() && this.toDate()) {
      this.exportError.set('Please select a start date.');
      return;
    }

    if (this.fromDate() > this.toDate()) {
      this.exportError.set('Start date cannot be later than end date.');
      return;
    }
    this.isExporting.set(true);
    this.exportError.set(null);

    this.tripService
      .exportTripsReport(this.fromDate(), this.toDate())
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isExporting.set(false)),
      )
      .subscribe({
        next: (blob: Blob) => {
          const url = URL.createObjectURL(blob);
          const link = document.createElement('a');
          link.href = url;
          link.download = 'Trips-Report.xlsx';
          link.click();
          setTimeout(() => URL.revokeObjectURL(url), 1000);
        },
        error: (err: HttpErrorResponse) => {
          this.exportError.set(
            err.error?.message || err.error?.detail || 'Failed to export trips report.',
          );
        },
      });
  }

  private resetCloseModal(): void {
    this.selectedTripForClose.set(null);
    this.closeModalError.set(null);
    this.brokenPodStopIds.set(new Set());
  }

  private resetCancelModal(): void {
    this.selectedTripForCancel.set(null);
    this.cancelReason.set('');
    this.cancelReasonError.set(null);
    this.cancelModalError.set(null);
  }

  private extractErrorMessage(err: HttpErrorResponse, fallback: string): string {
    const body = err.error;

    if (typeof body === 'string' && body.trim()) {
      return body;
    }

    if (Array.isArray(body?.errors) && body.errors.length > 0) {
      const messages = body.errors
        .map((e: { error?: string; message?: string }) => e.error ?? e.message)
        .filter(Boolean);
      if (messages.length > 0) {
        return messages.join(' | ');
      }
    }

    if (body?.detail) {
      return body.detail;
    }

    if (body?.errors && typeof body.errors === 'object') {
      const messages = Object.values(body.errors).flat().filter(Boolean);
      if (messages.length > 0) {
        return messages.join(' | ');
      }
    }

    if (body?.message) {
      return body.message;
    }

    if (body?.title) {
      return body.title;
    }

    return fallback;
  }
}
