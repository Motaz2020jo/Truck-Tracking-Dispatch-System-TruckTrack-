import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { forkJoin, Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { PagedResult } from '../models/common.model';
import { CustomerDto } from '../models/customer.model';
import { ZoneDto } from '../models/zone.model';
import {
  AssignTripRequest,
  AvailableTruckOption,
  CreateTripRequest,
  DriverOption,
  RealtimeTripUpdate,
  RequestPodReuploadRequest,
  TripDetailsResponse,
  TripFilterParams,
  TripLifecycleResponseDto,
  TripReplayResponse,
  TripResponse,
  TripStatus,
} from '../models/trip.model';
import { AuthService } from './auth.service';
import { NotificationService } from './notification.service';

@Injectable({
  providedIn: 'root',
})
export class TripService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = signal(environment.apiUrl);
  private readonly authService = inject(AuthService);
  private readonly notificationService = inject(NotificationService);

  private readonly _activeCustomers = signal<CustomerDto[]>([]);
  private readonly _eligibleZones = signal<ZoneDto[]>([]);
  private readonly _lastCreatedTrip = signal<TripResponse | null>(null);
  private readonly _realtimeTripUpdate = signal<RealtimeTripUpdate | null>(null);

  private readonly _tripDetails = signal<TripDetailsResponse | null>(null);
  private readonly _isLoadingDetails = signal<boolean>(false);
  private readonly _detailsError = signal<string | null>(null);

  private readonly _isLoadingCustomers = signal<boolean>(false);
  private readonly _isLoadingZones = signal<boolean>(false);
  private readonly _isSubmitting = signal<boolean>(false);
  private readonly _error = signal<string | null>(null);

  private readonly _zonesRequestSequence = signal<number>(0);

  readonly activeCustomers = this._activeCustomers.asReadonly();
  readonly eligibleZones = this._eligibleZones.asReadonly();
  readonly lastCreatedTrip = this._lastCreatedTrip.asReadonly();
  readonly realtimeTripUpdate = this._realtimeTripUpdate.asReadonly();

  readonly tripDetails = this._tripDetails.asReadonly();
  readonly isLoadingDetails = this._isLoadingDetails.asReadonly();
  readonly detailsError = this._detailsError.asReadonly();

  readonly isLoadingCustomers = this._isLoadingCustomers.asReadonly();
  readonly isLoadingZones = this._isLoadingZones.asReadonly();
  readonly isSubmitting = this._isSubmitting.asReadonly();
  readonly error = this._error.asReadonly();

  readonly warehouseZones = computed(() =>
    this._eligibleZones().filter((zone) => zone.type === 'Warehouse'),
  );

  readonly deliveryZones = computed(() =>
    this._eligibleZones().filter((zone) => zone.type === 'Delivery'),
  );

  constructor() {
    effect(() => {
      const update = this.notificationService.latestTripUpdate();
      if (!update) {
        return;
      }

      this._realtimeTripUpdate.set({
        tripId: update.tripId,
        title: update.title,
        link: update.link,
        receivedAt: update.receivedAt,
      });
    });
  }

  startRealtimeUpdates(): void {
    const token = this.authService.getToken();
    if (!token) {
      return;
    }

    this.notificationService.startRealtime(token);
  }

  stopRealtimeUpdates(): void {}

  loadActiveCustomers(): void {
    this._isLoadingCustomers.set(true);
    this._error.set(null);

    const params = new HttpParams()
      .set('isActive', 'true')
      .set('pageNumber', '1')
      .set('pageSize', '50')
      .set('sortBy', 'name')
      .set('sortDescending', 'false');

    this.http.get<PagedResult<CustomerDto>>(`${this.apiUrl()}/Customers`, { params }).subscribe({
      next: (response) => {
        this._activeCustomers.set(response.items);
        this._isLoadingCustomers.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this._isLoadingCustomers.set(false);
        this._error.set(this.extractErrorMessage(err));
      },
    });
  }

  loadEligibleZonesForCustomer(customerId: number): void {
    const requestSequence = this._zonesRequestSequence() + 1;
    this._zonesRequestSequence.set(requestSequence);

    this._isLoadingZones.set(true);
    this._error.set(null);

    const deliveryParams = new HttpParams()
      .set('type', 'Delivery')
      .set('customerId', customerId.toString())
      .set('pageNumber', '1')
      .set('pageSize', '50')
      .set('sortBy', 'name');

    const warehouseParams = new HttpParams()
      .set('type', 'Warehouse')
      .set('pageNumber', '1')
      .set('pageSize', '50')
      .set('sortBy', 'name');

    forkJoin({
      delivery: this.http.get<PagedResult<ZoneDto>>(`${this.apiUrl()}/Zones`, {
        params: deliveryParams,
      }),
      warehouse: this.http.get<PagedResult<ZoneDto>>(`${this.apiUrl()}/Zones`, {
        params: warehouseParams,
      }),
    }).subscribe({
      next: ({ delivery, warehouse }) => {
        if (requestSequence !== this._zonesRequestSequence()) {
          return;
        }
        this._eligibleZones.set([...warehouse.items, ...delivery.items]);
        this._isLoadingZones.set(false);
      },
      error: (err: HttpErrorResponse) => {
        if (requestSequence !== this._zonesRequestSequence()) {
          return;
        }
        this._isLoadingZones.set(false);
        this._error.set(this.extractErrorMessage(err));
      },
    });
  }

  clearEligibleZones(): void {
    this._zonesRequestSequence.update((seq) => seq + 1);
    this._eligibleZones.set([]);
  }

  createTrip(payload: CreateTripRequest, onSuccess?: (createdTrip: TripResponse) => void): void {
    this._isSubmitting.set(true);
    this._error.set(null);

    this.http.post<TripResponse>(`${this.apiUrl()}/Trips`, payload).subscribe({
      next: (createdTrip) => {
        this._lastCreatedTrip.set(createdTrip);
        this._isSubmitting.set(false);
        onSuccess?.(createdTrip);
      },
      error: (err: HttpErrorResponse) => {
        this._isSubmitting.set(false);
        this._error.set(this.extractErrorMessage(err));
      },
    });
  }

  /**
   * Loads full details, stops, alerts, and route points for a trip.
   */
  loadTripDetails(tripId: number, silent = false): void {
    if (!silent) {
      this._isLoadingDetails.set(true);
      this._detailsError.set(null);
    }

    this.http.get<TripDetailsResponse>(`${this.apiUrl()}/Trips/${tripId}/details`).subscribe({
      next: (details) => {
        this._tripDetails.set(details);
        if (!silent) {
          this._isLoadingDetails.set(false);
        }
      },
      error: (err: HttpErrorResponse) => {
        if (!silent) {
          this._isLoadingDetails.set(false);
          this._tripDetails.set(null);
          this._detailsError.set(this.extractErrorMessage(err));
        }
      },
    });
  }

  clearTripDetails(): void {
    this._tripDetails.set(null);
    this._detailsError.set(null);
  }

  clearError(): void {
    this._error.set(null);
  }

  private extractErrorMessage(err: HttpErrorResponse): string {
    if (err.error?.detail) {
      return err.error.detail;
    }
    if (Array.isArray(err.error?.errors) && err.error.errors.length > 0) {
      return err.error.errors.map((e: { error: string }) => e.error).join(' | ');
    }
    if (err.error?.message) {
      return err.error.message;
    }
    return 'Failed to process the trip request. Please verify your inputs and try again.';
  }

  private toUtcStartOfDay(dateStr: string): string {
    return /^\d{4}-\d{2}-\d{2}$/.test(dateStr) ? `${dateStr}T00:00:00.000Z` : dateStr;
  }

  private toUtcEndOfDay(dateStr: string): string {
    return /^\d{4}-\d{2}-\d{2}$/.test(dateStr) ? `${dateStr}T23:59:59.999Z` : dateStr;
  }

  getAvailableTrucks(): Observable<PagedResult<AvailableTruckOption>> {
    const params = new HttpParams()
      .set('status', 'Available')
      .set('pageNumber', 1)
      .set('pageSize', 50)
      .set('sortBy', 'plateNumber');

    return this.http.get<PagedResult<AvailableTruckOption>>(`${this.apiUrl()}/Trucks`, { params });
  }

  getActiveDrivers(): Observable<DriverOption[]> {
    const params = new HttpParams().set('isActive', true);
    return this.http.get<DriverOption[]>(`${this.apiUrl()}/Users/drivers`, { params });
  }

  getCustomersForFilter(): Observable<PagedResult<CustomerDto>> {
    const params = new HttpParams()
      .set('pageNumber', '1')
      .set('pageSize', '100')
      .set('sortBy', 'name')
      .set('sortDescending', 'false');

    return this.http.get<PagedResult<CustomerDto>>(`${this.apiUrl()}/Customers`, { params });
  }

  getTrucksForFilter(): Observable<PagedResult<AvailableTruckOption>> {
    const params = new HttpParams()
      .set('pageNumber', '1')
      .set('pageSize', '100')
      .set('sortBy', 'plateNumber')
      .set('sortDescending', 'false');

    return this.http.get<PagedResult<AvailableTruckOption>>(`${this.apiUrl()}/Trucks`, { params });
  }

  getDriversForFilter(): Observable<DriverOption[]> {
    return this.http.get<DriverOption[]>(`${this.apiUrl()}/Users/drivers`);
  }

  assignTrip(tripId: number, payload: AssignTripRequest): Observable<TripResponse> {
    return this.http.patch<TripResponse>(`${this.apiUrl()}/Trips/${tripId}/assign`, payload);
  }

  getTrips(params?: TripFilterParams): Observable<PagedResult<TripResponse>> {
    let httpParams = new HttpParams()
      .set('pageNumber', (params?.pageNumber ?? 1).toString())
      .set('pageSize', (params?.pageSize ?? 10).toString());

    if (params?.search?.trim()) {
      httpParams = httpParams.set('search', params.search.trim());
    }
    if (params?.status) {
      httpParams = httpParams.set('status', params.status);
    }
    if (params?.customerId !== null && params?.customerId !== undefined) {
      httpParams = httpParams.set('customerId', params.customerId.toString());
    }
    if (params?.driverId !== null && params?.driverId !== undefined) {
      httpParams = httpParams.set('driverId', params.driverId.toString());
    }
    if (params?.truckId !== null && params?.truckId !== undefined) {
      httpParams = httpParams.set('truckId', params.truckId.toString());
    }
    if (params?.fromDate) {
      httpParams = httpParams.set('fromDate', this.toUtcStartOfDay(params.fromDate));
    }
    if (params?.toDate) {
      httpParams = httpParams.set('toDate', this.toUtcEndOfDay(params.toDate));
    }
    if (params?.sortBy) {
      httpParams = httpParams.set('sortBy', params.sortBy);
      httpParams = httpParams.set('sortDirection', params.sortDescending ? 'desc' : 'asc');
    }

    return this.http.get<PagedResult<TripResponse>>(`${this.apiUrl()}/Trips`, {
      params: httpParams,
    });
  }

  dispatchTrip(tripId: number): Observable<TripLifecycleResponseDto> {
    return this.http.patch<TripLifecycleResponseDto>(
      `${this.apiUrl()}/trips/${tripId}/dispatch`,
      {},
    );
  }

  getMyTrips(status?: TripStatus | ''): Observable<TripResponse[]> {
    let httpParams = new HttpParams();
    if (status) {
      httpParams = httpParams.set('status', status);
    }
    return this.http.get<TripResponse[]>(`${this.apiUrl()}/trips/my-trips`, { params: httpParams });
  }

  startTrip(tripId: number): Observable<TripResponse> {
    return this.http.patch<TripResponse>(`${this.apiUrl()}/trips/${tripId}/start`, {});
  }

  exportTripsReport(fromDate?: string, toDate?: string): Observable<Blob> {
    let httpParams = new HttpParams();

    if (fromDate && toDate) {
      httpParams = httpParams
        .set('fromDate', this.toUtcStartOfDay(fromDate))
        .set('toDate', this.toUtcEndOfDay(toDate));
    }
    return this.http.get(`${this.apiUrl()}/Trips/report/excel`, {
      params: httpParams,
      responseType: 'blob',
    });
  }

  recordProofOfDelivery(
    tripId: number,
    stopId: number,
    receiverName: string,
    photo: File,
  ): Observable<TripResponse> {
    const formData = new FormData();
    formData.append('ReceiverName', receiverName.trim());
    formData.append('Photo', photo, photo.name);

    return this.http.patch<TripResponse>(
      `${this.apiUrl()}/trips/${tripId}/stops/${stopId}/pod`,
      formData,
    );
  }

  closeTrip(tripId: number): Observable<TripResponse> {
    return this.http.patch<TripResponse>(`${this.apiUrl()}/trips/${tripId}/close`, {});
  }

  cancelTrip(tripId: number, cancelReason: string): Observable<TripResponse> {
    return this.http.patch<TripResponse>(`${this.apiUrl()}/trips/${tripId}/cancel`, {
      cancelReason: cancelReason.trim(),
    });
  }

  reuploadProofOfDelivery(
    tripId: number,
    stopId: number,
    receiverName: string,
    photo: File,
  ): Observable<TripResponse> {
    const formData = new FormData();
    formData.append('ReceiverName', receiverName.trim());
    formData.append('Photo', photo, photo.name);

    return this.http.put<TripResponse>(
      `${this.apiUrl()}/trips/${tripId}/stops/${stopId}/pod/reupload`,
      formData,
    );
  }

  reverifyPod(tripId: number, stopId: number): Observable<TripResponse> {
    return this.http.post<TripResponse>(
      `${this.apiUrl()}/trips/${tripId}/stops/${stopId}/pod/reverify`,
      {},
    );
  }

  requestPodReupload(
    tripId: number,
    stopId: number,
    note: string | null,
  ): Observable<TripResponse> {
    const payload: RequestPodReuploadRequest = {
      note: note?.trim() ? note.trim() : null,
    };

    return this.http.post<TripResponse>(
      `${this.apiUrl()}/trips/${tripId}/stops/${stopId}/pod/request-reupload`,
      payload,
    );
  }

  getTripReplay(tripId: number): Observable<TripReplayResponse> {
    return this.http.get<TripReplayResponse>(`${this.apiUrl()}/Trips/${tripId}/replay`);
  }
}