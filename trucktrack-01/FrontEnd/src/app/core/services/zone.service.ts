import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import {
  CreateZoneDto,
  PagedResult,
  UpdateZoneDto,
  ZoneDto,
  ZoneQueryParameters,
  ZoneType,
} from '../models/zone.model';

@Injectable({
  providedIn: 'root',
})
export class ZonesService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = signal(`${environment.apiUrl}/zones`);

  private readonly _zones = signal<ZoneDto[]>([]);
  private readonly _selectedZone = signal<ZoneDto | null>(null);
  private readonly _pageNumber = signal<number>(1);
  private readonly _pageSize = signal<number>(10);
  private readonly _totalCount = signal<number>(0);
  private readonly _totalPages = signal<number>(1);
  private readonly _hasPreviousPage = signal<boolean>(false);
  private readonly _hasNextPage = signal<boolean>(false);

  private readonly _isLoading = signal<boolean>(false);
  private readonly _isSubmitting = signal<boolean>(false);
  private readonly _error = signal<string | null>(null);
  private readonly _conflictError = signal<boolean>(false);

  private readonly _loadRequestSequence = signal<number>(0);

  readonly zones = this._zones.asReadonly();
  readonly selectedZone = this._selectedZone.asReadonly();
  readonly pageNumber = this._pageNumber.asReadonly();
  readonly pageSize = this._pageSize.asReadonly();
  readonly totalCount = this._totalCount.asReadonly();
  readonly totalPages = this._totalPages.asReadonly();
  readonly hasPreviousPage = this._hasPreviousPage.asReadonly();
  readonly hasNextPage = this._hasNextPage.asReadonly();

  readonly isLoading = this._isLoading.asReadonly();
  readonly isSubmitting = this._isSubmitting.asReadonly();
  readonly error = this._error.asReadonly();
  readonly conflictError = this._conflictError.asReadonly();

  readonly isEmpty = computed(() => !this._isLoading() && this._zones().length === 0);

  normalizeZoneType(type: ZoneType | number | null | undefined): ZoneType {
    if (type === 0 || type === 'Delivery') return 'Delivery';
    if (type === 1 || type === 'Warehouse') return 'Warehouse';
    if (type === 2 || type === 'Restricted') return 'Restricted';
    return 'Delivery';
  }

  loadZones(query?: ZoneQueryParameters, onSuccess?: (zones: ZoneDto[]) => void): void {
    const requestSequence = this._loadRequestSequence() + 1;
    this._loadRequestSequence.set(requestSequence);

    const requestedPage = query?.pageNumber ?? this._pageNumber();
    const requestedPageSize = query?.pageSize ?? this._pageSize();

    this._pageNumber.set(requestedPage);
    this._pageSize.set(requestedPageSize);
    this._isLoading.set(true);
    this._error.set(null);

    let params = new HttpParams();

    if (query?.search?.trim()) {
      params = params.set('search', query.search.trim());
    }

    if (query?.type) {
      params = params.set('type', query.type);
    }

    if (query?.customerId != null) {
      params = params.set('customerId', String(query.customerId));
    }

    const sortBy = query?.sortBy?.trim();
    if (sortBy) {
      params = params.set('sortBy', sortBy);
      if (query?.sortDescending !== undefined) {
        params = params.set('sortDescending', String(query.sortDescending));
      }
    }

    params = params.set('pageNumber', String(requestedPage));
    params = params.set('pageSize', String(requestedPageSize));

    this.http.get<PagedResult<ZoneDto>>(this.apiUrl(), { params }).subscribe({
      next: (response) => {
        if (requestSequence !== this._loadRequestSequence()) {
          return;
        }

        const normalizedItems = (response.items ?? []).map((item) => ({
          ...item,
          type: this.normalizeZoneType(item.type),
        }));

        const resolvedPageSize = response.pageSize || requestedPageSize || 10;
        const resolvedPageNumber = response.pageNumber || requestedPage || 1;
        const resolvedTotalCount = response.totalCount ?? normalizedItems.length;
        const computedTotalPages = Math.max(1, Math.ceil(resolvedTotalCount / resolvedPageSize));
        const resolvedTotalPages = response.totalPages || computedTotalPages;

        this._zones.set(normalizedItems);
        this._pageNumber.set(resolvedPageNumber);
        this._pageSize.set(resolvedPageSize);
        this._totalCount.set(resolvedTotalCount);
        this._totalPages.set(resolvedTotalPages);
        this._hasPreviousPage.set(response.hasPreviousPage ?? resolvedPageNumber > 1);
        this._hasNextPage.set(response.hasNextPage ?? resolvedPageNumber < resolvedTotalPages);
        this._isLoading.set(false);
        onSuccess?.(normalizedItems);
      },
      error: (err: HttpErrorResponse) => {
        if (requestSequence !== this._loadRequestSequence()) {
          return;
        }
        this._isLoading.set(false);
        this._error.set(this.extractErrorMessage(err, 'Failed to load zones.'));
      },
    });
  }

  loadZoneById(id: number, onSuccess?: (zone: ZoneDto) => void): void {
    this._isLoading.set(true);
    this._error.set(null);

    this.http.get<ZoneDto>(`${this.apiUrl()}/${id}`).subscribe({
      next: (zone) => {
        const normalized: ZoneDto = {
          ...zone,
          type: this.normalizeZoneType(zone.type),
        };
        this._selectedZone.set(normalized);
        this._isLoading.set(false);
        onSuccess?.(normalized);
      },
      error: (err: HttpErrorResponse) => {
        this._isLoading.set(false);
        this._error.set(this.extractErrorMessage(err, 'Failed to load zone.'));
      },
    });
  }

  createZone(payload: CreateZoneDto, onSuccess?: (created: ZoneDto) => void): void {
    this._isSubmitting.set(true);
    this._error.set(null);
    this._conflictError.set(false);

    this.http.post<ZoneDto>(this.apiUrl(), payload).subscribe({
      next: (created) => {
        this._isSubmitting.set(false);
        onSuccess?.(created);
      },
      error: (err: HttpErrorResponse) => {
        this._isSubmitting.set(false);
        this._error.set(this.extractErrorMessage(err, 'Failed to create zone.'));
      },
    });
  }

  updateZone(id: number, payload: UpdateZoneDto, onSuccess?: (updated: ZoneDto) => void): void {
    this._isSubmitting.set(true);
    this._error.set(null);
    this._conflictError.set(false);

    this.http.put<ZoneDto>(`${this.apiUrl()}/${id}`, payload).subscribe({
      next: (updated) => {
        this._isSubmitting.set(false);
        onSuccess?.(updated);
      },
      error: (err: HttpErrorResponse) => {
        this._isSubmitting.set(false);
        this._error.set(this.extractErrorMessage(err, 'Failed to update zone.'));
      },
    });
  }

  deleteZone(id: number, onSuccess?: () => void): void {
    this._isSubmitting.set(true);
    this._error.set(null);
    this._conflictError.set(false);

    this.http.delete<void>(`${this.apiUrl()}/${id}`).subscribe({
      next: () => {
        this._isSubmitting.set(false);
        onSuccess?.();
      },
      error: (err: HttpErrorResponse) => {
        this._isSubmitting.set(false);
        if (err.status === 409) {
          this._conflictError.set(true);
          this._error.set(
            err.error?.detail ||
              err.error?.message ||
              'This zone is associated with existing trips and cannot be deleted.',
          );
          return;
        }
        this._error.set(this.extractErrorMessage(err, 'Failed to delete zone.'));
      },
    });
  }

  clearSelectedZone(): void {
    this._selectedZone.set(null);
  }

  clearError(): void {
    this._error.set(null);
    this._conflictError.set(false);
  }

  private extractErrorMessage(err: HttpErrorResponse, fallback: string): string {
    const body = err.error;
    if (typeof body === 'string' && body.trim()) {
      return body;
    }
    if (body?.detail) {
      return body.detail;
    }
    if (Array.isArray(body?.errors) && body.errors.length > 0) {
      return body.errors
        .map((e: { error?: string; message?: string }) => e.error ?? e.message)
        .filter(Boolean)
        .join(' | ');
    }
    if (body?.message) {
      return body.message;
    }
    if (body?.errors && typeof body.errors === 'object') {
      const messages = Object.values(body.errors).flat().filter(Boolean);
      if (messages.length > 0) {
        return messages.join(' ');
      }
    }
    return fallback;
  }
}