using TruckTrack.Core.DTOs.Reports;

namespace TruckTrack.Core.Service
{
    public interface ITripReportService
    {
        Task<List<TripReportDto>> GetTripsReportAsync(DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default);
    }
}
