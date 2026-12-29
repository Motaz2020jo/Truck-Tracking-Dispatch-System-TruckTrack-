import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { PagedResult } from '../models/common.model';
import {
  CreateCustomerRequest,
  Customer,
  CustomerQueryParams,
  UpdateCustomerRequest,
} from '../models/customer.model';

@Injectable({
  providedIn: 'root',
})
export class CustomersService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = signal(environment.apiUrl);

  private readonly _customers = signal<Customer[]>([]);
  private readonly _selectedCustomer = signal<Customer | null>(null);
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

  readonly customers = this._customers.asReadonly();
  readonly selectedCustomer = this._selectedCustomer.asReadonly();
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

  readonly activeCustomers = computed(() =>
    this._customers().filter((customer) => customer.isActive),
  );

  readonly inactiveCustomers = computed(() =>
    this._customers().filter((customer) => !customer.isActive),
  );

  loadCustomers(query?: CustomerQueryParams): void {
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

    if (query?.isActive !== undefined) {
      params = params.set('isActive', String(query.isActive));
    }

    if (query?.sortBy?.trim()) {
      params = params.set('sortBy', query.sortBy.trim());
    }

    if (query?.sortDescending !== undefined) {
      params = params.set('sortDescending', String(query.sortDescending));
    }

    params = params.set('pageNumber', String(requestedPage));
    params = params.set('pageSize', String(requestedPageSize));

    this.http.get<PagedResult<Customer>>(`${this.apiUrl()}/customers`, { params }).subscribe({
      next: (response) => {
        if (requestSequence !== this._loadRequestSequence()) {
          return;
        }

        const resolvedPageSize = response.pageSize || requestedPageSize || 10;
        const resolvedPageNumber = response.pageNumber || requestedPage || 1;
        const resolvedTotalCount = response.totalCount ?? response.items?.length ?? 0;
        const computedTotalPages = Math.max(1, Math.ceil(resolvedTotalCount / resolvedPageSize));
        const resolvedTotalPages = response.totalPages || computedTotalPages;

        this._customers.set(response.items ?? []);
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

  loadCustomerById(id: number, onSuccess?: (customer: Customer) => void): void {
    this._isLoading.set(true);
    this._error.set(null);

    this.http.get<Customer>(`${this.apiUrl()}/customers/${id}`).subscribe({
      next: (customer) => {
        this._selectedCustomer.set(customer);
        this._isLoading.set(false);
        onSuccess?.(customer);
      },
      error: (err: HttpErrorResponse) => {
        this._isLoading.set(false);
        this._error.set(this.extractErrorMessage(err));
      },
    });
  }

  createCustomer(
    payload: CreateCustomerRequest,
    onSuccess?: (created: Customer) => void,
  ): void {
    this._isSubmitting.set(true);
    this._error.set(null);
    this._conflictError.set(false);

    const body: CreateCustomerRequest = {
      name: payload.name.trim(),
      phone: payload.phone.trim(),
      email: payload.email.trim(),
      isActive: payload.isActive,
    };

    this.http.post<Customer>(`${this.apiUrl()}/customers`, body).subscribe({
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

  updateCustomer(
    id: number,
    payload: UpdateCustomerRequest,
    onSuccess?: (updated: Customer) => void,
  ): void {
    this._isSubmitting.set(true);
    this._error.set(null);
    this._conflictError.set(false);

    const body: UpdateCustomerRequest = {
      name: payload.name.trim(),
      phone: payload.phone.trim(),
      email: payload.email.trim(),
      isActive: payload.isActive,
    };

    this.http.put<Customer>(`${this.apiUrl()}/customers/${id}`, body).subscribe({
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

  toggleCustomerActive(customer: Customer, onSuccess?: (updated: Customer) => void): void {
    this.updateCustomer(
      customer.id,
      {
        name: customer.name,
        phone: customer.phone,
        email: customer.email,
        isActive: !customer.isActive,
      },
      onSuccess,
    );
  }

  deleteCustomer(id: number, onSuccess?: () => void): void {
    this._isSubmitting.set(true);
    this._error.set(null);
    this._conflictError.set(false);

    this.http.delete<void>(`${this.apiUrl()}/customers/${id}`).subscribe({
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
              'This customer has associated trips and cannot be deleted. Deactivate the customer instead.',
          );
          return;
        }
        this._error.set(this.extractErrorMessage(err));
      },
    });
  }

  clearSelectedCustomer(): void {
    this._selectedCustomer.set(null);
  }

  clearError(): void {
    this._error.set(null);
    this._conflictError.set(false);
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
    return 'Failed to process the customer request. Please verify your inputs and try again.';
  }
}