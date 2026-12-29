import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import {
  DashboardKpisResponseDto,
  DashboardChartsResponseDto,
  DriverDashboardResponseDto,
} from '../models/dashboard.model';

@Injectable({
  providedIn: 'root',
})
export class DashboardService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/dashboard`;

  private readonly _kpis = signal<DashboardKpisResponseDto | null>(null);
  private readonly _charts = signal<DashboardChartsResponseDto | null>(null);
  private readonly _chartsError = signal<string | null>(null);
  private readonly _isLoading = signal<boolean>(false);
  private readonly _isChartsLoading = signal<boolean>(false);
  private readonly _error = signal<string | null>(null);

  private readonly _driverDashboard = signal<DriverDashboardResponseDto | null>(null);
  private readonly _driverError = signal<string | null>(null);
  private readonly _isDriverLoading = signal<boolean>(false);

  readonly kpis = this._kpis.asReadonly();
  readonly charts = this._charts.asReadonly();
  readonly chartsError = this._chartsError.asReadonly();
  readonly isLoading = this._isLoading.asReadonly();
  readonly isChartsLoading = this._isChartsLoading.asReadonly();
  readonly error = this._error.asReadonly();

  readonly driverDashboard = this._driverDashboard.asReadonly();
  readonly driverError = this._driverError.asReadonly();
  readonly isDriverLoading = this._isDriverLoading.asReadonly();

  loadKpis(): void {
    this._isLoading.set(true);
    this._error.set(null);

    this.http.get<DashboardKpisResponseDto>(`${this.apiUrl}/kpis`).subscribe({
      next: (response) => {
        this._kpis.set(response);
        this._isLoading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this._isLoading.set(false);
        this._kpis.set(null);
        this._error.set(this.extractErrorMessage(err, 'Failed to load dashboard KPIs.'));
      },
    });
  }

  loadCharts(): void {
    this._isChartsLoading.set(true);
    this._chartsError.set(null);

    this.http.get<DashboardChartsResponseDto>(`${this.apiUrl}/charts`).subscribe({
      next: (res) => {
        this._charts.set(res);
        this._chartsError.set(null);
        this._isChartsLoading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        console.error('Failed to load dashboard charts:', err);
        this._isChartsLoading.set(false);
        this._charts.set(null);
        this._chartsError.set(this.extractErrorMessage(err, 'Failed to load chart.'));
      },
    });
  }

  loadDriverDashboard(): void {
    this._isDriverLoading.set(true);
    this._driverError.set(null);

    this.http.get<DriverDashboardResponseDto>(`${this.apiUrl}/driver`).subscribe({
      next: (res) => {
        this._driverDashboard.set(res);
        this._driverError.set(null);
        this._isDriverLoading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        console.error('Failed to load driver dashboard:', err);
        this._isDriverLoading.set(false);
        this._driverDashboard.set(null);
        this._driverError.set(this.extractErrorMessage(err, 'Failed to load driver dashboard.'));
      },
    });
  }

  clearError(): void {
    this._error.set(null);
  }

  clearChartsError(): void {
    this._chartsError.set(null);
  }

  clearDriverError(): void {
    this._driverError.set(null);
  }

  private extractErrorMessage(err: HttpErrorResponse, fallback: string): string {
    if (err.error?.detail) return err.error.detail;
    if (err.error?.message) return err.error.message;
    return fallback;
  }
}