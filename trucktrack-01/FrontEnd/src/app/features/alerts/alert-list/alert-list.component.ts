import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { AlertService } from '../../../core/services/alert.service';
import { Alert, AlertStatus } from '../../../core/models/alert.model';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';



@Component({
  selector: 'app-alert-list',
  imports: [DatePipe, RouterLink],
  templateUrl: './alert-list.component.html',
  styleUrl: './alert-list.component.css',
})

export class AlertListComponent implements OnInit {
  private readonly alertService = inject(AlertService);
  private readonly destroyRef = inject(DestroyRef);

  readonly alerts = signal<Alert[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly acknowledgingAlertId = signal<number | null>(null);
  readonly resolvingAlertId = signal<number | null>(null);
  readonly resolutionNotes = signal<Record<number, string>>({});
  readonly actionError = signal<string | null>(null);

  readonly selectedAlert = signal<Alert | null>(null);
  readonly sidebarMode = signal<'details' | 'resolve'>('details');

  // Filter
  selectedStatus: AlertStatus | '' = '';

  filterByStatus(status: AlertStatus | ''): void {
    this.selectedStatus = status;
  }

  get filteredAlerts(): Alert[] {
    return this.alerts().filter(alert => !this.selectedStatus || alert.status === this.selectedStatus);
  }

  clearFilter(): void {
    this.selectedStatus = '';
  }

  ngOnInit(): void {
    this.isLoading.set(true);
    this.alertService.getAlerts()
    .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.isLoading.set(false)))
    .subscribe({
      next: (alerts) => {
        this.alerts.set(alerts);
        this.errorMessage.set(null);
      },
      error: (err: HttpErrorResponse) => {
        const message = err.error?.detail || err.error?.message || err.error?.title || `Failed to load alerts (Status: ${err.status}).`;  
        this.errorMessage.set(message);
      }
    });
  }

  acknowledgeAlert(alert: Alert) : void {
    this.acknowledgingAlertId.set(alert.alertId);
    this.actionError.set(null);
    this.alertService.acknowledgeAlert(alert.alertId)
    .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.acknowledgingAlertId.set(null)))
    .subscribe({
      next: () => {
        this.alerts.update(alerts => alerts.map(item => item.alertId === alert.alertId ? { ...item, status: 'Acknowledged' } : item));
      },
      error: (err: HttpErrorResponse) => {
        const message =err.error?.message || err.error?.detail || err.error?.title || 'Unable to acknowledge alert.';
        this.actionError.set(message);
      }
    });
  }

  updateResolutionNote(alertId: number, note: string): void {
    this.resolutionNotes.update(notes => ({...notes, [alertId]: note}));
  }

  resolveAlert(alert: Alert): void {
    const note = this.resolutionNotes()[alert.alertId]?.trim();

    if (!note) {
      this.actionError.set('Resolution note is required.');
      return;
    }
    this.resolvingAlertId.set(alert.alertId);
    this.actionError.set(null);
    this.alertService.resolveAlert(alert.alertId, { note })
    .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.resolvingAlertId.set(null)))
    .subscribe({
      next: () => {
        this.alerts.update(alerts =>
        alerts.map(item => item.alertId === alert.alertId ? { ...item, status: 'Resolved', resolutionNote: note } : item));

        this.resolutionNotes.update(notes => {
        const updatedNotes = { ...notes };
        delete updatedNotes[alert.alertId];
        return updatedNotes;
        });
        this.selectedAlert.set(null);
    },
    error: (err: HttpErrorResponse) => {
    const message = err.error?.message || err.error?.detail || err.error?.title || 'Unable to resolve alert.';
    this.actionError.set(message);
    }});
  }

  showAlertDetails(alert: Alert): void {
    this.sidebarMode.set('details');
    this.selectedAlert.set(alert);
  }

  showResolvePanel(alert: Alert): void {
    this.actionError.set(null);
    this.sidebarMode.set('resolve');
    this.selectedAlert.set(alert);
  }

  closeSidebar(): void {
    const alert = this.selectedAlert();

    if (this.sidebarMode() === 'resolve' && alert) {
      this.resolutionNotes.update(notes => {
        const updatedNotes = { ...notes };
        delete updatedNotes[alert.alertId];
        return updatedNotes;
      });
    }

    this.actionError.set(null);
    this.selectedAlert.set(null);
  }
}
