import { Component, OnInit, effect, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { environment } from '../../../../environments/environment';
import {Truck, TruckStatus,TruckUpdateInsertRequest,
} from '../../../core/models/truck.model';
import { TrucksService } from '../../../core/services/trucks.service';
import { PaginationBarComponent } from '../../../shared/components/pagination-bar/pagination-bar.component';
import {
  SortHeaderComponent,
  SortToggleEvent,
} from '../../../shared/components/sort-header/sort-header.component';

type TruckSortField = 'plateNumber' | 'model' | 'capacityTons' | 'status';

@Component({
  selector: 'app-truck-list',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, PaginationBarComponent, SortHeaderComponent],
  templateUrl: './truck-list.component.html',
  styleUrls: [
    '../../../shared/style/crud-page.css',
    './truck-list.component.css',
  ],
  host: {
    '(document:keydown.escape)': 'closeLightbox()',
  },
})
export class TruckListComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  readonly trucksService = inject(TrucksService);

  readonly statuses: TruckStatus[] = ['Available', 'OnTrip', 'Maintenance'];
  readonly pageSizes: number[] = [10, 20, 50];

  readonly draftSearch = signal<string>('');
  readonly draftStatus = signal<TruckStatus | ''>('');
  readonly appliedSearch = signal<string>('');
  readonly appliedStatus = signal<TruckStatus | ''>('');
  readonly sortBy = signal<TruckSortField | ''>('');
  readonly sortDescending = signal<boolean>(false);
  readonly selectedPageSize = signal<number>(10);

  readonly isFormOpen = signal<boolean>(false);
  readonly editingTruck = signal<Truck | null>(null);
  readonly selectedFile = signal<File | null>(null);
  readonly imagePreview = signal<string | null>(null);
  readonly lightboxPhotoUrl = signal<string | null>(null);

  readonly truckForm = this.fb.nonNullable.group({
    plateNumber: ['', [Validators.required, Validators.maxLength(30)]],
    model: ['', [Validators.required, Validators.maxLength(100)]],
    capacityTons: [1, [Validators.required, Validators.min(0.1), Validators.max(200)]],
    status: ['Available' as TruckStatus, [Validators.required]],
  });

  // Synchronizes local page size signal with the service page size signal
  constructor() {
    effect(() => {
      this.selectedPageSize.set(this.trucksService.pageSize());
    });
  }

  // Loads the first page of trucks when the component initializes
  ngOnInit(): void {
    this.loadPage(1, this.selectedPageSize());
  }

  // Resets form state and opens the form in create mode
  openCreateForm(): void {
    this.trucksService.clearError();
    this.editingTruck.set(null);
    this.selectedFile.set(null);
    this.imagePreview.set(null);

    this.truckForm.reset({
      plateNumber: '',
      model: '',
      capacityTons: 1,
      status: 'Available',
    });

    this.isFormOpen.set(true);
  }

  // Applies draft search and status filters and reloads from the first page
  applyFilters(): void {
    this.appliedSearch.set(this.draftSearch().trim());
    this.appliedStatus.set(this.draftStatus());
    this.loadPage(1, this.selectedPageSize());
  }

  // Resets all filters and sorting options and reloads page 1
  clearFilters(): void {
    this.draftSearch.set('');
    this.draftStatus.set('');
    this.appliedSearch.set('');
    this.appliedStatus.set('');
    this.sortBy.set('');
    this.sortDescending.set(false);
    this.loadPage(1, this.selectedPageSize());
  }

  // Closes the create/edit form and clears temporary form and image states
  closeForm(): void {
    this.isFormOpen.set(false);
    this.editingTruck.set(null);
    this.selectedFile.set(null);
    this.imagePreview.set(null);
  }

  // Validates the form and submits either a create or update truck request
  submitForm(): void {
    if (this.truckForm.invalid) {
      this.truckForm.markAllAsTouched();
      return;
    }

    const raw = this.truckForm.getRawValue();
    const currentEditing = this.editingTruck();

    const payload: TruckUpdateInsertRequest = {
      plateNumber: raw.plateNumber.trim(),
      model: raw.model.trim(),
      capacityTons: Number(raw.capacityTons),
      status: raw.status,
      photo: this.selectedFile(),
      photoUrl: !this.selectedFile() ? (currentEditing?.photoUrl ?? null) : null,
    };

    if (currentEditing) {
      this.trucksService.updateTruck(currentEditing.id, payload, () => {
        this.closeForm();
        this.loadPage(this.trucksService.pageNumber(), this.selectedPageSize());
      });
    } else {
      this.trucksService.createTruck(payload, () => {
        this.closeForm();
        this.loadPage(1, this.selectedPageSize());
      });
    }
  }

  // Builds a full image URL from a relative or absolute photo path
  getPhotoUrl(photoUrl?: string | null): string | null {
    if (!photoUrl) {
      return null;
    }

    if (photoUrl.startsWith('http://') || photoUrl.startsWith('https://')) {
      return photoUrl;
    }

    const backendOrigin = environment.apiUrl.replace(/\/api\/?$/, '');
    const normalizedPath = photoUrl.startsWith('/') ? photoUrl : `/${photoUrl}`;
    return `${backendOrigin}${normalizedPath}`;
  }

  // Handles file selection and generates an image preview URL
  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;
    this.selectedFile.set(file);

    if (!file) {
      this.imagePreview.set(this.getPhotoUrl(this.editingTruck()?.photoUrl));
      return;
    }

    const reader = new FileReader();
    reader.onload = () => {
      this.imagePreview.set(typeof reader.result === 'string' ? reader.result : null);
    };
    reader.readAsDataURL(file);
  }

  // Updates sorting state from app-sort-header and reloads page 1
  onSortToggle(event: SortToggleEvent): void {
    const field = event.sortBy as TruckSortField;
    if (this.sortBy() === field && this.sortDescending() === event.sortDescending) {
      this.sortBy.set('');
      this.sortDescending.set(false);
    } else {
      this.sortBy.set(field);
      this.sortDescending.set(event.sortDescending);
    }

    this.loadPage(1, this.selectedPageSize());
  }

  // Populates the form with an existing truck's data and opens it in edit mode
  openEditForm(truck: Truck): void {
    this.trucksService.clearError();
    this.editingTruck.set(truck);
    this.selectedFile.set(null);
    this.imagePreview.set(this.getPhotoUrl(truck.photoUrl));

    this.truckForm.reset({
      plateNumber: truck.plateNumber,
      model: truck.model,
      capacityTons: truck.capacityTons,
      status: truck.status,
    });

    this.isFormOpen.set(true);
  }

  // Confirms with the user and deletes the selected truck, adjusting page if needed
  deleteTruck(truck: Truck): void {
    const confirmed = window.confirm(
      `Are you sure you want to delete truck "${truck.plateNumber}"?`,
    );
    if (!confirmed) {
      return;
    }

    this.trucksService.deleteTruck(truck.id, () => {
      const isLastOnPage =
        this.trucksService.trucks().length === 1 && this.trucksService.pageNumber() > 1;
      const targetPage = isLastOnPage
        ? this.trucksService.pageNumber() - 1
        : this.trucksService.pageNumber();

      this.loadPage(targetPage, this.selectedPageSize());
    });
  }

  // Opens the photo lightbox modal with the resolved full image URL
  openLightbox(photoUrl?: string | null): void {
    const fullUrl = this.getPhotoUrl(photoUrl);
    if (fullUrl) {
      this.lightboxPhotoUrl.set(fullUrl);
    }
  }

  // Closes the photo lightbox modal
  closeLightbox(): void {
    this.lightboxPhotoUrl.set(null);
  }

  // Fetches trucks from the service using active pagination, filters, and sorting parameters
  loadPage(
    page: number = this.trucksService.pageNumber(),
    pageSize: number = this.selectedPageSize(),
  ): void {
    this.trucksService.loadTrucks({
      pageNumber: page,
      pageSize,
      search: this.appliedSearch() || undefined,
      status: this.appliedStatus(),
      sortBy: this.sortBy() || undefined,
      sortDescending: this.sortBy() ? this.sortDescending() : undefined,
    });
  }

  // Updates page size and reloads trucks starting from page 1
  onPageSizeChange(nextSize: number): void {
    if (!nextSize || nextSize === this.selectedPageSize()) {
      return;
    }
    this.selectedPageSize.set(nextSize);
    this.loadPage(1, nextSize);
  }

  // Navigates to a specific valid page number
  goToPage(page: number): void {
    if (page < 1 || page > this.trucksService.totalPages() || page === this.trucksService.pageNumber()) {
      return;
    }
    this.loadPage(page, this.selectedPageSize());
  }
}