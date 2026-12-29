import { Component, EventEmitter, Input, OnInit, Output, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { forkJoin } from 'rxjs';
import { TripService } from '../../../../core/services/trip.service';
import {
  AvailableTruckOption,
  DriverOption,
  TripResponse,
} from '../../../../core/models/trip.model';

@Component({
  selector: 'app-assign-trip-modal',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './assign-trip-modal.component.html',
})
export class AssignTripModalComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly tripService = inject(TripService);

  @Input({ required: true }) trip!: TripResponse;
  @Output() assigned = new EventEmitter<TripResponse>();
  @Output() closed = new EventEmitter<void>();

  assignForm!: FormGroup;

  readonly trucks = signal<AvailableTruckOption[]>([]);
  readonly drivers = signal<DriverOption[]>([]);
  readonly isLoadingResources = signal(false);
  readonly isSubmitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.assignForm = this.fb.group({
      truckId: [this.trip.truckId ?? null, [Validators.required, Validators.min(1)]],
      driverId: [this.trip.driverId ?? null, [Validators.required, Validators.min(1)]],
    });

    this.loadResources();
  }

  loadResources(): void {
    this.isLoadingResources.set(true);
    this.errorMessage.set(null);

    forkJoin({
      trucksPage: this.tripService.getAvailableTrucks(),
      drivers: this.tripService.getActiveDrivers(),
    }).subscribe({
      next: ({ trucksPage, drivers }) => {
        this.trucks.set(trucksPage.items ?? []);
        this.drivers.set(drivers ?? []);
        this.isLoadingResources.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.isLoadingResources.set(false);
        this.errorMessage.set(
          this.extractErrorMessage(err, 'Failed to load available trucks and drivers.'),
        );
      },
    });
  }

  isLicenceExpired(driver: DriverOption): boolean {
    if (!driver.licenceExpiry) {
      return false;
    }
    return new Date(driver.licenceExpiry).getTime() <= Date.now();
  }

  onSubmit(): void {
    if (this.assignForm.invalid || this.isSubmitting()) {
      this.assignForm.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    const payload = {
      truckId: Number(this.assignForm.value.truckId),
      driverId: Number(this.assignForm.value.driverId),
    };

    this.tripService.assignTrip(this.trip.id, payload).subscribe({
      next: (updatedTrip) => {
        this.isSubmitting.set(false);
        this.assigned.emit(updatedTrip);
      },
      error: (err: HttpErrorResponse) => {
        this.isSubmitting.set(false);
        this.errorMessage.set(
          this.extractErrorMessage(err, 'Unable to assign truck and driver to this trip.'),
        );
      },
    });
  }

  onClose(): void {
    if (!this.isSubmitting()) {
      this.closed.emit();
    }
  }

  private extractErrorMessage(err: HttpErrorResponse, fallback: string): string {
    if (err.error?.detail) {
      return err.error.detail;
    }
    if (Array.isArray(err.error?.errors) && err.error.errors.length > 0) {
      return err.error.errors.map((e: { error: string }) => e.error).join(' ');
    }
    if (err.error?.message) {
      return err.error.message;
    }
    return fallback;
  }
}
