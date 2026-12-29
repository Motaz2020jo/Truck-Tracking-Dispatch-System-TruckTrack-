using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using TruckTrack.Core.DTOs.Common;
using TruckTrack.Core.DTOs.Trips;
using TruckTrack.Core.Entities.Enums;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Service;
using TruckTrack.Infra.Data;
using Microsoft.EntityFrameworkCore;

namespace TruckTrack.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TripsController : ControllerBase
{
    private readonly ITripService _tripService;
    private readonly IAuditLogService _auditLogService;
    private readonly AppDbContext _dbContext;
    private readonly ITripReportService _tripReportService;
    private readonly IExcelExportService _excelExportService;
    private readonly IValidator<CreateTripRequestDto> _createTripValidator;
    private readonly IValidator<AssignTripRequestDto> _assignTripValidator;
    private readonly IValidator<CancelTripRequestDto> _cancelTripValidator;
    private readonly IValidator<GetTripsQueryDto> _getTripsQueryValidator;
    private readonly IValidator<RecordPodRequestDto> _recordPodValidator;
    private readonly IValidator<RequestPodReuploadDto> _requestPodReuploadValidator;

    public TripsController(
        ITripService tripService,
        IAuditLogService auditLogService,
        AppDbContext dbContext,
        ITripReportService tripReportService,
        IExcelExportService excelExportService,
        IValidator<CreateTripRequestDto> createTripValidator,
        IValidator<AssignTripRequestDto> assignTripValidator,
        IValidator<CancelTripRequestDto> cancelTripValidator,
        IValidator<GetTripsQueryDto> getTripsQueryValidator,
        IValidator<RecordPodRequestDto> recordPodValidator,
        IValidator<RequestPodReuploadDto> requestPodReuploadValidator)
    {
        _tripService = tripService;
        _auditLogService = auditLogService;
        _dbContext = dbContext;
        _tripReportService = tripReportService;
        _excelExportService = excelExportService;
        _createTripValidator = createTripValidator;
        _assignTripValidator = assignTripValidator;
        _cancelTripValidator = cancelTripValidator;
        _getTripsQueryValidator = getTripsQueryValidator;
        _recordPodValidator = recordPodValidator;
        _requestPodReuploadValidator = requestPodReuploadValidator;
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<ActionResult<TripResponseDto>> CreateTrip(
        [FromBody] CreateTripRequestDto request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _createTripValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(new
            {
                statusCode = 400,
                message = "Validation failed.",
                errors = validationResult.Errors.Select(e => new
                {
                    field = e.PropertyName,
                    error = e.ErrorMessage
                })
            });
        }

        var createdTrip = await _tripService.CreateTripAsync(request, cancellationToken);
        await _auditLogService.RecordAsync(GetCurrentUserId() ?? 0, "TripCreated", "Trip", createdTrip.Id, createdTrip.Reference, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, createdTrip);
    }

    [HttpPatch("{id:int}/assign")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<ActionResult<TripResponseDto>> AssignTrip(
        int id,
        [FromBody] AssignTripRequestDto request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _assignTripValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(new
            {
                statusCode = 400,
                message = "Validation failed.",
                errors = validationResult.Errors.Select(e => new
                {
                    field = e.PropertyName,
                    error = e.ErrorMessage
                })
            });
        }

        var updatedTrip = await _tripService.AssignTripAsync(id, request, cancellationToken);
        await _auditLogService.RecordAsync(GetCurrentUserId() ?? 0, "TripAssigned", "Trip", id, $"DriverId: {request.DriverId}", cancellationToken);
        return Ok(updatedTrip);
    }

    [HttpPatch("{id:int}/dispatch")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<ActionResult<TripResponseDto>> DispatchTrip(
        int id,
        CancellationToken cancellationToken)
    {
        var updatedTrip = await _tripService.DispatchTripAsync(id, cancellationToken);
        return Ok(updatedTrip);
    }

    [HttpPatch("{id:int}/close")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<ActionResult<TripResponseDto>> CloseTrip(
        int id,
        CancellationToken cancellationToken)
    {
        var updatedTrip = await _tripService.CloseTripAsync(id, cancellationToken);
        return Ok(updatedTrip);
    }

    [HttpPatch("{id:int}/cancel")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<ActionResult<TripResponseDto>> CancelTrip(
        int id,
        [FromBody] CancelTripRequestDto request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _cancelTripValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(new
            {
                statusCode = 400,
                message = "Validation failed.",
                errors = validationResult.Errors.Select(e => new
                {
                    field = e.PropertyName,
                    error = e.ErrorMessage
                })
            });
        }

        var updatedTrip = await _tripService.CancelTripAsync(id, request, cancellationToken);
        await _auditLogService.RecordAsync(GetCurrentUserId() ?? 0, "TripCancelled", "Trip", id, request.CancelReason, cancellationToken);
        return Ok(updatedTrip);
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<ActionResult<PagedResultDto<TripResponseDto>>> GetTrips(
    [FromQuery] GetTripsQueryDto query,
    CancellationToken cancellationToken)
    {
        var validationResult = await _getTripsQueryValidator.ValidateAsync(query, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(new
            {
                statusCode = 400,
                message = "Validation failed.",
                errors = validationResult.Errors.Select(e => new
                {
                    field = e.PropertyName,
                    error = e.ErrorMessage
                })
            });
        }

        var result = await _tripService.GetTripsAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet]
    [Route("report/excel")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<IActionResult> ExportTripsReportToExcel([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, CancellationToken cancellationToken)
    {
        var trips = await _tripReportService.GetTripsReportAsync(fromDate, toDate, cancellationToken);
        var excelFile = _excelExportService.ExportTripsReport(trips);

        return File(excelFile, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        $"TripsReport_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx");
    }

    [HttpGet("in-transit/locations")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<IActionResult> GetInTransitTruckLocations(
    CancellationToken cancellationToken)
    {
        var locations = await _tripService.GetInTransitTruckLocationsAsync(cancellationToken);

        return Ok(locations);
    }

    [HttpGet("my-trips")]
    [Authorize(Roles = "Driver")]
    public async Task<ActionResult<IReadOnlyList<TripResponseDto>>> GetMyTrips(
    [FromQuery] TripStatus? status,
    CancellationToken cancellationToken)
    {
        var driverId = GetCurrentUserId();
        if (driverId is null)
        {
            return Unauthorized(new
            {
                statusCode = 401,
                message = "Invalid or missing user identifier in token."
            });
        }

        var trips = await _tripService.GetMyTripsAsync(driverId.Value, status, cancellationToken);
        return Ok(trips);
    }

    [HttpPatch("{id:int}/start")]
    [Authorize(Roles = "Driver")]
    public async Task<ActionResult<TripResponseDto>> StartTrip(
        int id,
        CancellationToken cancellationToken)
    {
        var driverId = GetCurrentUserId();
        if (driverId is null)
        {
            return Unauthorized(new
            {
                statusCode = 401,
                message = "Invalid or missing user identifier in token."
            });
        }

        var updatedTrip = await _tripService.StartTripAsync(id, driverId.Value, cancellationToken);
        return Ok(updatedTrip);
    }

    [HttpPatch("{tripId:int}/stops/{stopId:int}/pod")]
    [Authorize(Roles = "Driver")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<TripResponseDto>> RecordProofOfDelivery(
    int tripId,
    int stopId,
    [FromForm] RecordPodRequestDto request,
    CancellationToken cancellationToken)
    {
        var driverId = GetCurrentUserId();
        if (driverId is null)
        {
            return Unauthorized(new
            {
                statusCode = 401,
                message = "Invalid or missing user identifier in token."
            });
        }

        if (request is null)
        {
            return BadRequest(new
            {
                statusCode = 400,
                message = "Invalid form data."
            });
        }

        var validationResult = await _recordPodValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(new
            {
                statusCode = 400,
                message = "Validation failed.",
                errors = validationResult.Errors.Select(e => new
                {
                    field = e.PropertyName,
                    error = e.ErrorMessage
                })
            });
        }

        var updatedTrip = await _tripService.RecordProofOfDeliveryAsync(
            tripId,
            stopId,
            driverId.Value,
            request,
            cancellationToken);

        return Ok(updatedTrip);
    }

    [HttpGet("track/{token}")]
    [AllowAnonymous]
    public async Task<ActionResult<PublicTripTrackingDto>> TrackTripByToken(
    string token,
    CancellationToken cancellationToken)
    {
        var trackingInfo = await _tripService.GetPublicTrackingAsync(token, cancellationToken);
        return Ok(trackingInfo);
    }

    [HttpGet("{id:int}/replay")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<IActionResult> GetTripReplay(int id, CancellationToken cancellationToken)
    {
        var trip = await _dbContext.Trips.AsNoTracking()
            .Where(x => x.Id == id && x.Status == TripStatus.Completed)
            .Select(x => new { x.Id })
            .FirstOrDefaultAsync(cancellationToken);
        if (trip is null) return NotFound();

        var source = await _dbContext.LocationPings.AsNoTracking()
            .Where(x => x.TripId == id)
            .OrderBy(x => x.RecordedAt)
            .Select(x => new { x.Latitude, x.Longitude, x.SpeedKmh, x.RecordedAt })
            .ToListAsync(cancellationToken);

        var pings = new List<object>();
        DateTime? lastRecordedAt = null;
        foreach (var ping in source)
        {
            if (lastRecordedAt.HasValue && ping.RecordedAt - lastRecordedAt.Value < TimeSpan.FromSeconds(10))
                continue;
            pings.Add(ping);
            lastRecordedAt = ping.RecordedAt;
        }

        var alerts = await _dbContext.Alerts.AsNoTracking()
            .Where(x => x.TripId == id)
            .OrderBy(x => x.CreatedAt)
            .Select(x => new { x.Id, x.Type, x.Message, x.Status, Timestamp = x.CreatedAt })
            .ToListAsync(cancellationToken);

        return Ok(new { TripId = id, Pings = pings, Alerts = alerts });
    }

    private int? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return int.TryParse(userIdClaim, out var userId) ? userId : null;
    }

    // Retrieve full trip details for authorized Admin, Dispatcher, or assigned Driver roles
    [HttpGet("{id:int}/details")]
    [Authorize(Roles = "Admin,Dispatcher,Driver")]
    public async Task<ActionResult<TripDetailsResponseDto>> GetTripDetails(int id, CancellationToken cancellationToken)
    {
        // Ensure the request carries a valid user ID before invoking domain logic
        var userId = GetCurrentUserId();
        if (userId is null)
            throw new UnauthorizedException("Invalid or missing user identifier in token.");

        var role = User.FindFirstValue(ClaimTypes.Role)
                   ?? User.FindFirstValue("role")
                   ?? string.Empty;

        var details = await _tripService.GetTripDetailsAsync(id, userId.Value, role, cancellationToken);
        return Ok(details);
    }

    [HttpPut("{tripId:int}/stops/{stopId:int}/pod/reupload")]
    [Authorize(Roles = "Driver")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<TripResponseDto>> ReuploadProofOfDelivery(
    int tripId,
    int stopId,
    [FromForm] RecordPodRequestDto request,
    CancellationToken cancellationToken)
    {
        var driverId = GetCurrentUserId();
        if (driverId is null)
            throw new UnauthorizedException("Invalid or missing user identifier in token.");

        var validationResult = await _recordPodValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(new
            {
                statusCode = 400,
                message = "Validation failed.",
                errors = validationResult.Errors.Select(e => new { field = e.PropertyName, error = e.ErrorMessage })
            });
        }

        var updatedTrip = await _tripService.ReuploadProofOfDeliveryAsync(
            tripId, stopId, driverId.Value, request, cancellationToken);

        await _auditLogService.RecordAsync(driverId.Value, "PodReuploaded", "TripStop", stopId, $"TripId: {tripId}", cancellationToken);
        return Ok(updatedTrip);
    }

    [HttpPost("{tripId:int}/stops/{stopId:int}/pod/reverify")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<ActionResult<TripResponseDto>> ReverifyPod(
        int tripId,
        int stopId,
        CancellationToken cancellationToken)
    {
        var adminId = GetCurrentUserId() ?? 0;
        var updatedTrip = await _tripService.ReverifyPodAsync(tripId, stopId, cancellationToken);
        await _auditLogService.RecordAsync(adminId, "PodReverifyRequested", "TripStop", stopId, $"TripId: {tripId}", cancellationToken);
        return Accepted(updatedTrip);
    }

    [HttpPost("{tripId:int}/stops/{stopId:int}/pod/request-reupload")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<ActionResult<TripResponseDto>> RequestPodReupload(
        int tripId,
        int stopId,
        [FromBody] RequestPodReuploadDto request,
        CancellationToken cancellationToken)
    {
        var adminId = GetCurrentUserId();
        if (adminId is null)
            throw new UnauthorizedException("Invalid or missing user identifier in token.");

        request ??= new RequestPodReuploadDto();
        var validationResult = await _requestPodReuploadValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(new
            {
                statusCode = 400,
                message = "Validation failed.",
                errors = validationResult.Errors.Select(e => new { field = e.PropertyName, error = e.ErrorMessage })
            });
        }

        var updatedTrip = await _tripService.RequestPodReuploadAsync(
            tripId, stopId, adminId.Value, request, cancellationToken);

        await _auditLogService.RecordAsync(adminId.Value, "PodReuploadRequested", "TripStop", stopId, $"TripId: {tripId}", cancellationToken);
        return Ok(updatedTrip);
    }
}