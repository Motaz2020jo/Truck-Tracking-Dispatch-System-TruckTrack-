import { Component, inject, OnInit } from '@angular/core';
import { AlertService } from '../../../core/services/alert.service';
import { DestroyRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { signal } from '@angular/core';
import { Alert, AlertType } from '../../../core/models/alert.model';
import { finalize } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
import { DatePipe } from '@angular/common';
import { Router } from '@angular/router';


@Component({
  selector: 'app-resolution-notes',
  imports: [DatePipe],
  templateUrl: './resolution-notes.component.html',
  styleUrl: './resolution-notes.component.css',
})
export class ResolutionNotesComponent implements OnInit {
  private readonly alertService = inject(AlertService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);

  readonly alerts = signal<Alert[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);

  selectedType: AlertType | '' = '';

  ngOnInit(): void {
    this.isLoading.set(true);
    this.alertService.getAlerts()
    .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.isLoading.set(false)))
    .subscribe({
      next: (alerts) => {
        const resolvedAlerts = alerts.filter(alert => alert.status === 'Resolved')
        .sort((a, b) =>
          new Date(b.createdAt).getTime() -
          new Date(a.createdAt).getTime());
        this.alerts.set(resolvedAlerts);
        this.errorMessage.set(null);
      },
      error: (err: HttpErrorResponse) => {
        const message = err.error?.message || err.error?.detail || err.error?.title || 'Unable to load resolution notes.';
        this.errorMessage.set(message);
      }
    })
  }

  filterByType(type: AlertType | ''): void {
    this.selectedType = type;
  }

  goBack(): void {
    this.router.navigate(['/alerts']);
  }

  get filteredAlerts(): Alert[] {
    return this.alerts().filter(alert => !this.selectedType || alert.type === this.selectedType);
  }
}
