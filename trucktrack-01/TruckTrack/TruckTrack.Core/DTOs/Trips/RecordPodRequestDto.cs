using Microsoft.AspNetCore.Http;

namespace TruckTrack.Core.DTOs.Trips;

public class RecordPodRequestDto
{
    public string ReceiverName { get; set; } = string.Empty;
    public IFormFile? Photo { get; set; }
}