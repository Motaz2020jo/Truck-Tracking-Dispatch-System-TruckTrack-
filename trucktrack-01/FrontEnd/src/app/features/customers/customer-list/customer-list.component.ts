import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import {  CreateCustomerRequest,  Customer,  CustomerQueryParams,  UpdateCustomerRequest,} from '../../../core/models/customer.model';
import { CustomersService } from '../../../core/services/customer.service';
import { PaginationBarComponent } from '../../../shared/components/pagination-bar/pagination-bar.component';
import {  SortHeaderComponent,  SortToggleEvent,} from '../../../shared/components/sort-header/sort-header.component';
import { RouterLink } from '@angular/router';

type ActiveFilterOption = '' | 'true' | 'false';

@Component({
  selector: 'app-customer-list',
  imports: [ReactiveFormsModule, PaginationBarComponent, SortHeaderComponent , RouterLink],
  templateUrl: './customer-list.component.html',
 styleUrls: [
  '../../../shared/style/crud-page.css', 
  './customer-list.component.css',
],
})
export class CustomerListComponent implements OnInit {
  readonly customersService = inject(CustomersService);
  private readonly fb = inject(FormBuilder);

  readonly pageSizes = [ 10, 20, 50];

  readonly draftSearch = signal<string>('');
  readonly draftActiveFilter = signal<ActiveFilterOption>('');

  readonly appliedSearch = signal<string>('');
  readonly appliedActiveFilter = signal<ActiveFilterOption>('');

  readonly sortBy = signal<string>('');
  readonly sortDescending = signal<boolean | undefined>(undefined);
  readonly selectedPageSize = signal<number>(10);

  readonly isFormOpen = signal<boolean>(false);
  readonly editingCustomer = signal<Customer | null>(null);
  readonly conflictCustomer = signal<Customer | null>(null);

  readonly customerForm = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(150)]],
    phone: ['', [Validators.required, Validators.maxLength(30)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(150)]],
    isActive: [true],
  });

  readonly startItem = computed(() => {
    const total = this.customersService.totalCount();
    if (total === 0) return 0;
    return (this.customersService.pageNumber() - 1) * this.customersService.pageSize() + 1;
  });

  readonly endItem = computed(() =>
    Math.min(
      this.customersService.totalCount(),
      this.customersService.pageNumber() * this.customersService.pageSize(),
    ),
  );

  ngOnInit(): void {
    this.reloadCustomers(1);
  }

  applyFilters(): void {
    this.appliedSearch.set(this.draftSearch().trim());
    this.appliedActiveFilter.set(this.draftActiveFilter());
    this.reloadCustomers(1);
  }

clearFilters(): void {
  this.draftSearch.set('');
  this.draftActiveFilter.set('');
  this.appliedSearch.set('');
  this.appliedActiveFilter.set('');
  this.sortBy.set('');
  this.sortDescending.set(undefined);
  this.reloadCustomers(1);
}
  onSortToggle(event: SortToggleEvent): void {
    this.sortBy.set(event.sortBy);
    this.sortDescending.set(event.sortDescending);
    this.reloadCustomers(1);
  }

  goToPage(page: number): void {
    this.reloadCustomers(page);
  }

  onPageSizeChange(newSize: number): void {
    const parsedSize = Number(newSize);
    if (!Number.isNaN(parsedSize) && parsedSize > 0) {
      this.selectedPageSize.set(parsedSize);
      this.reloadCustomers(1);
    }
  }

  openCreateForm(): void {
    this.editingCustomer.set(null);
    this.conflictCustomer.set(null);
    this.customersService.clearError();
    this.customerForm.reset({
      name: '',
      phone: '',
      email: '',
      isActive: true,
    });
    this.isFormOpen.set(true);
  }

  openEditForm(customer: Customer): void {
    this.editingCustomer.set(customer);
    this.conflictCustomer.set(null);
    this.customersService.clearError();
    this.customerForm.reset({
      name: customer.name,
      phone: customer.phone,
      email: customer.email,
      isActive: customer.isActive,
    });
    this.isFormOpen.set(true);
  }

  closeForm(): void {
    this.isFormOpen.set(false);
    this.editingCustomer.set(null);
    this.customerForm.reset({
      name: '',
      phone: '',
      email: '',
      isActive: true,
    });
  }

  submitForm(): void {
    if (this.customerForm.invalid) {
      this.customerForm.markAllAsTouched();
      return;
    }

    const raw = this.customerForm.getRawValue();
    const editing = this.editingCustomer();

    if (editing) {
      const payload: UpdateCustomerRequest = {
        name: raw.name,
        phone: raw.phone,
        email: raw.email,
        isActive: raw.isActive,
      };

      this.customersService.updateCustomer(editing.id, payload, () => {
        this.closeForm();
        this.reloadCustomers(this.customersService.pageNumber());
      });
    } else {
      const payload: CreateCustomerRequest = {
        name: raw.name,
        phone: raw.phone,
        email: raw.email,
        isActive: raw.isActive,
      };

      this.customersService.createCustomer(payload, () => {
        this.closeForm();
        this.reloadCustomers(1);
      });
    }
  }

  toggleActive(customer: Customer): void {
    this.conflictCustomer.set(null);
    this.customersService.toggleCustomerActive(customer, () => {
      this.reloadCustomers(this.customersService.pageNumber());
    });
  }

  deactivateFromConflict(): void {
    const customer = this.conflictCustomer();
    if (!customer || !customer.isActive) return;

    this.customersService.updateCustomer(
      customer.id,
      {
        name: customer.name,
        phone: customer.phone,
        email: customer.email,
        isActive: false,
      },
      () => {
        this.conflictCustomer.set(null);
        this.reloadCustomers(this.customersService.pageNumber());
      },
    );
  }

  deleteCustomer(customer: Customer): void {
    const confirmed = window.confirm(
      `Are you sure you want to delete customer "${customer.name}"?`,
    );
    if (!confirmed) return;

    this.conflictCustomer.set(customer);
    this.customersService.deleteCustomer(customer.id, () => {
      this.conflictCustomer.set(null);
      const currentItemsCount = this.customersService.customers().length;
      const currentPage = this.customersService.pageNumber();
      const targetPage = currentItemsCount === 1 && currentPage > 1 ? currentPage - 1 : currentPage;
      this.reloadCustomers(targetPage);
    });
  }

  dismissError(): void {
    this.conflictCustomer.set(null);
    this.customersService.clearError();
  }

  private reloadCustomers(pageNumber: number): void {
    const activeFilterValue = this.appliedActiveFilter();
    const isActiveParam =
      activeFilterValue === 'true'
        ? true
        : activeFilterValue === 'false'
          ? false
          : undefined;

    const query: CustomerQueryParams = {
      search: this.appliedSearch() || undefined,
      isActive: isActiveParam,
      sortBy: this.sortBy() || undefined,
      sortDescending: this.sortDescending(),
      pageNumber,
      pageSize: this.selectedPageSize(),
    };

    this.customersService.loadCustomers(query);
  }
}