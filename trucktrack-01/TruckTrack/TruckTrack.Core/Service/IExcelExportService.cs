using TruckTrack.Core.DTOs.Reports;

namespace TruckTrack.Core.Service
{
    public interface IExcelExportService
    {
        byte[] ExportTripsReport(List<TripReportDto> trips);
    }
}
