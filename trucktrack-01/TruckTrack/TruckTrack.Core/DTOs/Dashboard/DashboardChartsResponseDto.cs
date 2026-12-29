using System;
using System.Collections.Generic;
using System.Text;

namespace TruckTrack.Core.DTOs.Dashboard
{
    public sealed class DashboardChartsResponseDto
    {
        public IReadOnlyList<DailyCompletedTripsDto> TripsCompletedPerDay { get; set; } = [];
        public IReadOnlyList<AlertCountByTypeDto> AlertsByType { get; set; } = [];
    }
}
