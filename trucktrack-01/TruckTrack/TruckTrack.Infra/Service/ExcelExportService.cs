using ClosedXML.Excel;
using TruckTrack.Core.DTOs.Reports;
using TruckTrack.Core.Service;

namespace TruckTrack.Infra.Service
{
    public class ExcelExportService : IExcelExportService
    {
        public byte[] ExportTripsReport(List<TripReportDto> trips)
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.AddWorksheet("Trips Report");

            worksheet.Cell(1, 1).Value = "Trip Reference";
            worksheet.Cell(1, 2).Value = "Customer";
            worksheet.Cell(1, 3).Value = "Truck Plate";
            worksheet.Cell(1, 4).Value = "Truck Model";
            worksheet.Cell(1, 5).Value = "Driver";
            worksheet.Cell(1, 6).Value = "Planned Start (UTC)";
            worksheet.Cell(1, 7).Value = "Expected Arrival (UTC)";
            worksheet.Cell(1, 8).Value = "Actual Start (UTC)";
            worksheet.Cell(1, 9).Value = "Delivered At (UTC)";
            worksheet.Cell(1, 10).Value = "Completed At (UTC)";
            worksheet.Cell(1, 11).Value = "Distance (KM)";
            worksheet.Cell(1, 12).Value = "Alerts Count";
            worksheet.Cell(1, 13).Value = "Status";

            var header = worksheet.Range(1, 1, 1, 13);
            header.Style.Font.Bold = true;
            header.Style.Fill.BackgroundColor = XLColor.DarkBlue;
            header.Style.Font.FontColor = XLColor.White;
            header.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            header.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;


            int rowData = 2;
            foreach(var trip in trips)
            {
                worksheet.Cell(rowData, 1).Value = trip.TripReference;
                worksheet.Cell(rowData, 2).Value = trip.CustomerName;
                worksheet.Cell(rowData, 3).Value = trip.TruckPlateNumber ?? "N/A";
                worksheet.Cell(rowData, 4).Value = trip.TruckModel ?? "N/A";

                worksheet.Cell(rowData, 5).Value = trip.DriverName ?? "N/A";
                worksheet.Cell(rowData, 6).Value = trip.PlannedStart;
                worksheet.Cell(rowData, 7).Value = trip.ExpectedArrival;
                worksheet.Cell(rowData, 8).Value = trip.StartedAt.HasValue ? trip.StartedAt : "N/A";

                worksheet.Cell(rowData, 9).Value = trip.DeliveredAt.HasValue ? trip.DeliveredAt : "N/A";
                worksheet.Cell(rowData, 10).Value = trip.CompletedAt.HasValue ? trip.CompletedAt : "N/A";
                worksheet.Cell(rowData, 11).Value = trip.DistanceKm.HasValue ? trip.DistanceKm : "N/A";
                worksheet.Cell(rowData, 12).Value = trip.AlertsCount;
                worksheet.Cell(rowData, 13).Value = trip.Status.ToString();

                rowData++;
            }

            if (trips.Count == 0)
            {
                worksheet.Cell(2, 1).Value = "No trips found for the selected date range.";

                worksheet.Range(2, 1, 2, 13).Merge();

                worksheet.Cell(2, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }

            worksheet.Columns(6, 10).Style.DateFormat.Format = "yyyy-MM-dd HH:mm";
            worksheet.Column(11).Style.NumberFormat.Format = "0.00";
            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();

            workbook.SaveAs(stream);

            return stream.ToArray();
        }
    }
}
