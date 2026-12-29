using System;
using System.Collections.Generic;
using System.Text;

namespace TruckTrack.Core.DTOs.Dashboard
{
    public sealed record DailyCompletedTripsDto(
        DateOnly Date,
        int Count
    );
}
