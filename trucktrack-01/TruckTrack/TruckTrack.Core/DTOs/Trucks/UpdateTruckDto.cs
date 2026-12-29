using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Text;
using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.DTOs.Trucks
{
    public class UpdateTruckDto
    {
        public string? PlateNumber { get; set; }
        public string? Model { get; set; }
        public double CapacityTons { get; set; }
        public TruckStatus? Status { get; set; }
        public string? PhotoUrl { get; set; }
        public IFormFile? Photo { get; set; }
    }

    }

