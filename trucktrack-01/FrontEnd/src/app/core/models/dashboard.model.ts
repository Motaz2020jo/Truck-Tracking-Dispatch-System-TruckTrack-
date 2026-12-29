export interface DashboardKpisResponseDto {
  trucksOnTheRoad: number;
  tripsToday: number;
  onTimeRate: number;
  openAlerts: number;
}

export interface DailyCompletedTripsDto {
  date: string;
  count: number;
}

export interface AlertCountByTypeDto {
  alertType: string;
  count: number;
}


export interface DashboardChartsResponseDto {
  tripsCompletedPerDay: DailyCompletedTripsDto[];
  alertsByType: AlertCountByTypeDto[];
}

export interface DriverDashboardResponseDto {
  tripsThisMonth: number;
  onTimeRate: number;
  alertsCount: number;
}