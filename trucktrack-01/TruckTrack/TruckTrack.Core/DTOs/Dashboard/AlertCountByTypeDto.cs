using System;
using System.Collections.Generic;
using System.Text;

namespace TruckTrack.Core.DTOs.Dashboard
{
    public sealed record AlertCountByTypeDto(
        string AlertType,
        int Count
    );
}
