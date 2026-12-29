import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter, interval, startWith, tap } from 'rxjs';
import { DashboardService } from '../../../core/services/dashboard.service';

@Component({
  selector: 'app-driver-dashboard',
  standalone: true,
  templateUrl: './driver-dashboard.component.html',
  styleUrl: './driver-dashboard.component.css',
})
export class DriverDashboardComponent implements OnInit {
  private readonly dashboardService = inject(DashboardService);
  private readonly destroyRef = inject(DestroyRef);

  private readonly refreshIntervalMs = 60_000;

  readonly dashboard = this.dashboardService.driverDashboard;
  readonly isLoading = this.dashboardService.isDriverLoading;
  readonly errorMessage = this.dashboardService.driverError;

  ngOnInit(): void {
    interval(this.refreshIntervalMs)
      .pipe(
        startWith(0),
        filter(() => !document.hidden),
        tap(() => this.dashboardService.loadDriverDashboard()),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  dismissError(): void {
    this.dashboardService.clearDriverError();
  }

  retryLoad(): void {
    this.dashboardService.loadDriverDashboard();
  }
}