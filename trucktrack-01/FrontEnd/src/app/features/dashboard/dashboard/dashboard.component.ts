import {
  Component,
  ElementRef,
  OnDestroy,
  OnInit,
  effect,
  inject,
  viewChild,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  Chart,
  LineController,
  BarController,
  LineElement,
  BarElement,
  PointElement,
  LinearScale,
  CategoryScale,
  Tooltip,
  Legend,
  Filler,
} from 'chart.js';
import { DashboardService } from '../../../core/services/dashboard.service';
import { AlertCountByTypeDto, DailyCompletedTripsDto } from '../../../core/models/dashboard.model';

Chart.register(
  LineController,
  BarController,
  LineElement,
  BarElement,
  PointElement,
  LinearScale,
  CategoryScale,
  Tooltip,
  Legend,
  Filler,
);

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.css',
})
export class DashboardComponent implements OnInit, OnDestroy {
  readonly dashboardService = inject(DashboardService);

  private readonly tripsCanvas = viewChild<ElementRef<HTMLCanvasElement>>('tripsLineCanvas');
  private readonly alertsCanvas = viewChild<ElementRef<HTMLCanvasElement>>('alertsBarCanvas');

  private tripsChart: Chart | null = null;
  private alertsChart: Chart | null = null;

  constructor() {
    effect(() => {
      const chartsData = this.dashboardService.charts();
      const tripsEl = this.tripsCanvas()?.nativeElement;
      const alertsEl = this.alertsCanvas()?.nativeElement;

      if (!chartsData) {
        return;
      }

      if (tripsEl) {
        this.renderTripsChart(tripsEl, chartsData.tripsCompletedPerDay ?? []);
      }

      if (alertsEl) {
        this.renderAlertsChart(alertsEl, chartsData.alertsByType ?? []);
      }
    });
  }

  ngOnInit(): void {
    this.retryLoad();
  }

  retryLoad(): void {
    this.dashboardService.loadKpis();
    this.dashboardService.loadCharts();
  }

  protected getTotalAlerts(items: AlertCountByTypeDto[]): number {
    return items.reduce((sum, item) => sum + item.count, 0);
  }

  protected getTopAlert(items: AlertCountByTypeDto[]): AlertCountByTypeDto | null {
    if (items.length === 0) {
      return null;
    }
    return items.reduce((max, item) => (item.count > max.count ? item : max), items[0]);
  }

  private getAlertColor(alertType: string): string {
    if (alertType === 'Speeding') return '#f59e0b';
    if (alertType === 'RestrictedZone') return '#ef4444';
    return '#94a3b8';
  }

  private formatShortDate(isoDate: string): string {
    const parts = isoDate.split('-');
    if (parts.length === 3) {
      return `${parts[1]}-${parts[2]}`;
    }
    return isoDate;
  }

  private formatUtcDate(isoDate: string): string {
    const parts = isoDate.split('-').map(Number);
    if (parts.length !== 3 || parts.some(Number.isNaN)) {
      return isoDate;
    }
    const date = new Date(Date.UTC(parts[0], parts[1] - 1, parts[2]));
    return (
      new Intl.DateTimeFormat('en-GB', {
        timeZone: 'UTC',
        year: 'numeric',
        month: 'short',
        day: '2-digit',
      }).format(date) + ' UTC'
    );
  }

  private renderTripsChart(canvas: HTMLCanvasElement, items: DailyCompletedTripsDto[]): void {
    this.tripsChart?.destroy();

    this.tripsChart = new Chart(canvas, {
      type: 'line',
      data: {
        labels: items.map((x) => this.formatShortDate(x.date)),
        datasets: [
          {
            label: 'Completed trips',
            data: items.map((x) => x.count),
            borderColor: '#2563eb',
            backgroundColor: 'rgba(37, 99, 235, 0.14)',
            fill: true,
            tension: 0.3,
            pointRadius: 3,
          },
        ],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        plugins: {
          legend: { display: false },
          tooltip: {
            callbacks: {
              title: (ctx) => {
                const idx = ctx[0]?.dataIndex ?? -1;
                const rawDate = items[idx]?.date ?? '';
                return rawDate ? this.formatUtcDate(rawDate) : '';
              },
            },
          },
        },
        scales: {
          x: {
            ticks: {
              maxRotation: 0,
              autoSkip: true,
              maxTicksLimit: 7,
            },
          },
          y: { beginAtZero: true, ticks: { precision: 0 } },
        },
      },
    });
  }

  private renderAlertsChart(canvas: HTMLCanvasElement, items: AlertCountByTypeDto[]): void {
    this.alertsChart?.destroy();

    const palette = items.map((x) => this.getAlertColor(x.alertType));

    this.alertsChart = new Chart(canvas, {
      type: 'bar',
      data: {
        labels: items.map((x) => x.alertType),
        datasets: [
          {
            label: 'Alerts',
            data: items.map((x) => x.count),
            backgroundColor: palette,
            borderRadius: 6,
            maxBarThickness: 56,
            barPercentage: 0.55,
            categoryPercentage: 0.7,
          },
        ],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        plugins: { legend: { display: false } },
        scales: {
          y: { beginAtZero: true, ticks: { precision: 0 } },
        },
      },
    });
  }

  dismissAllErrors(): void {
    this.dashboardService.clearError();
    this.dashboardService.clearChartsError();
  }

  ngOnDestroy(): void {
    this.tripsChart?.destroy();
    this.alertsChart?.destroy();
  }
}