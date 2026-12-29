import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { PagedResult } from '../models/common.model';
import {
  Truck,
  TruckQueryParams,
  TruckUpdateInsertRequest,
} from '../models/truck.model';

@Injectable({
  providedIn: 'root',
})
export class TrucksService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = signal(environment.apiUrl);

  private readonly _trucks = signal<Truck[]>([]);
  private readonly _selectedTruck = signal<Truck | null>(null);
  private readonly _pageNumber = signal<number>(1);
  private readonly _pageSize = signal<number>(10);
  private readonly _totalCount = signal<number>(0);
  private readonly _totalPages = signal<number>(1);
  private readonly _hasPreviousPage = signal<boolean>(false);
  private readonly _hasNextPage = signal<boolean>(false);

  private readonly _isLoading = signal<boolean>(false);
  private readonly _isSubmitting = signal<boolean>(false);
  private readonly _error = signal<string | null>(null);

  private readonly _loadRequestSequence = signal<number>(0);

  readonly trucks = this._trucks.asReadonly();
  readonly selectedTruck = this._selectedTruck.asReadonly();
  readonly pageNumber = this._pageNumber.asReadonly();
  readonly pageSize = this._pageSize.asReadonly();
  readonly totalCount = this._totalCount.asReadonly();
  readonly totalPages = this._totalPages.asReadonly();
  readonly hasPreviousPage = this._hasPreviousPage.asReadonly();
  readonly hasNextPage = this._hasNextPage.asReadonly();

  readonly isLoading = this._isLoading.asReadonly();
  readonly isSubmitting = this._isSubmitting.asReadonly();
  readonly error = this._error.asReadonly();

  readonly availableTrucks = computed(() =>
    this._trucks().filter((truck) => truck.status === 'Available'),
  );

  readonly onTripTrucks = computed(() =>
    this._trucks().filter((truck) => truck.status === 'OnTrip'),
  );

  readonly maintenanceTrucks = computed(() =>
    this._trucks().filter((truck) => truck.status === 'Maintenance'),
  );

  loadTrucks(query?: TruckQueryParams): void {
    const requestSequence = this._loadRequestSequence() + 1;
    this._loadRequestSequence.set(requestSequence);

    const requestedPage = query?.pageNumber ?? this._pageNumber();
    const requestedPageSize = query?.pageSize ?? this._pageSize();

    this._pageNumber.set(requestedPage);
    this._pageSize.set(requestedPageSize);
    this._isLoading.set(true);
    this._error.set(null);

    let params = new HttpParams();

    if (query?.status) {
      params = params.set('status', query.status);
    }

    if (query?.search?.trim()) {
      params = params.set('search', query.search.trim());
    }

    if (query?.sortBy?.trim()) {
      params = params.set('sortBy', query.sortBy.trim());
    }

    if (query?.sortDescending !== undefined) {
      params = params.set('sortDescending', String(query.sortDescending));
    }

    params = params.set('pageNumber', String(requestedPage));
    params = params.set('pageSize', String(requestedPageSize));

    this.http.get<PagedResult<Truck>>(`${this.apiUrl()}/trucks`, { params }).subscribe({
      next: (response) => {
        if (requestSequence !== this._loadRequestSequence()) {
          return;
        }

        const resolvedPageSize = response.pageSize || requestedPageSize || 10;
        const resolvedPageNumber = response.pageNumber || requestedPage || 1;
        const resolvedTotalCount = response.totalCount ?? response.items?.length ?? 0;
        const computedTotalPages = Math.max(1, Math.ceil(resolvedTotalCount / resolvedPageSize));
        const resolvedTotalPages = response.totalPages || computedTotalPages;

        this._trucks.set(response.items ?? []);
        this._pageNumber.set(resolvedPageNumber);
        this._pageSize.set(resolvedPageSize);
        this._totalCount.set(resolvedTotalCount);
        this._totalPages.set(resolvedTotalPages);
        this._hasPreviousPage.set(response.hasPreviousPage ?? resolvedPageNumber > 1);
        this._hasNextPage.set(response.hasNextPage ?? resolvedPageNumber < resolvedTotalPages);
        this._isLoading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        if (requestSequence !== this._loadRequestSequence()) {
          return;
        }
        this._isLoading.set(false);
        this._error.set(this.extractErrorMessage(err));
      },
    });
  }

  loadTruckById(id: number, onSuccess?: (truck: Truck) => void): void {
    this._isLoading.set(true);
    this._error.set(null);

    this.http.get<Truck>(`${this.apiUrl()}/trucks/${id}`).subscribe({
      next: (truck) => {
        this._selectedTruck.set(truck);
        this._isLoading.set(false);
        onSuccess?.(truck);
      },
      error: (err: HttpErrorResponse) => {
        this._isLoading.set(false);
        this._error.set(this.extractErrorMessage(err));
      },
    });
  }

  createTruck(payload: TruckUpdateInsertRequest, onSuccess?: (created: Truck) => void): void {
    this._isSubmitting.set(true);
    this._error.set(null);

    this.http
      .post<Truck>(`${this.apiUrl()}/trucks`, this.toFormData(payload))
      .subscribe({
        next: (created) => {
          this._isSubmitting.set(false);
          onSuccess?.(created);
        },
        error: (err: HttpErrorResponse) => {
          this._isSubmitting.set(false);
          this._error.set(this.extractErrorMessage(err));
        },
      });
  }

  updateTruck(
    id: number,
    payload: TruckUpdateInsertRequest,
    onSuccess?: (updated: Truck) => void,
  ): void {
    this._isSubmitting.set(true);
    this._error.set(null);

    this.http
      .put<Truck>(`${this.apiUrl()}/trucks/${id}`, this.toFormData(payload))
      .subscribe({
        next: (updated) => {
          this._isSubmitting.set(false);
          onSuccess?.(updated);
        },
        error: (err: HttpErrorResponse) => {
          this._isSubmitting.set(false);
          this._error.set(this.extractErrorMessage(err));
        },
      });
  }

  deleteTruck(id: number, onSuccess?: () => void): void {
    this._isSubmitting.set(true);
    this._error.set(null);

    this.http.delete<void>(`${this.apiUrl()}/trucks/${id}`).subscribe({
      next: () => {
        this._isSubmitting.set(false);
        onSuccess?.();
      },
      error: (err: HttpErrorResponse) => {
        this._isSubmitting.set(false);
        this._error.set(this.extractErrorMessage(err));
      },
    });
  }

  clearSelectedTruck(): void {
    this._selectedTruck.set(null);
  }

  clearError(): void {
    this._error.set(null);
  }

  private toFormData(payload: TruckUpdateInsertRequest): FormData {
    const formData = new FormData();
    formData.append('PlateNumber', payload.plateNumber.trim());
    formData.append('Model', payload.model.trim());
    formData.append('CapacityTons', String(payload.capacityTons));

    if (payload.status) {
      formData.append('Status', payload.status);
    }

    if (payload.photo) {
      formData.append('Photo', payload.photo, payload.photo.name);
    } else if (payload.photoUrl) {
      formData.append('PhotoUrl', payload.photoUrl);
    }

    return formData;
  }

  private extractErrorMessage(err: HttpErrorResponse): string {
    if (err.error?.detail) {
      return err.error.detail;
    }
    if (Array.isArray(err.error?.errors) && err.error.errors.length > 0) {
      return err.error.errors
        .map((e: { error?: string; message?: string }) => e.error ?? e.message)
        .join(' | ');
    }
    if (err.error?.message) {
      return err.error.message;
    }
    return 'Failed to process the truck request. Please verify your inputs and try again.';
  }
}