using System.Net.Http.Headers;
using System.Net.Http.Json;
using TruckTrack.Core.DTOs.Auth;
using TruckTrack.GpsSimulator.Helper;
using TruckTrack.GpsSimulator.Models;
using TruckTrack.GpsSimulator.Services;

Console.WriteLine("=== Driver Login ===");
Console.Write("Email: ");
string email = Console.ReadLine() ?? string.Empty;

if (string.IsNullOrWhiteSpace(email))
{
    Console.WriteLine("Email is required.");
    return;
}

Console.Write("Password: ");
string password = Console.ReadLine() ?? string.Empty;
if (string.IsNullOrWhiteSpace(password))
{
    Console.WriteLine("Password is required.");
    return;
}

var loginRequest = new LoginRequestDto
{
    Email = email,
    Password = password
};

using HttpClient client = new HttpClient();
string baseAddress = "https://localhost:7229";
client.BaseAddress = new Uri(baseAddress);

try
{
    using HttpResponseMessage loginResponse = await client.PostAsJsonAsync("api/Auth/login", loginRequest);

    if (!loginResponse.IsSuccessStatusCode)
    {
        string error = await loginResponse.Content.ReadAsStringAsync();
        Console.WriteLine("Login failed!");
        Console.WriteLine($"Error: {error}");
        return;
    }

    LoginResponseDto? loginData = await loginResponse.Content.ReadFromJsonAsync<LoginResponseDto>();

    if (loginData == null || string.IsNullOrWhiteSpace(loginData.Token))
    {
        Console.WriteLine("Failed to get JWT Token.");
        return;
    }

    if (loginData.Role != "Driver")
    {
        Console.WriteLine("The logged-in user is not a Driver.");
        return;
    }

    if (loginData.MustChangePassword)
    {
        Console.WriteLine("Driver must change password before using the simulator.");
        return;
    }

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", loginData.Token);

    Console.WriteLine($"Logged in successfully: {loginData.FullName}");
    Console.WriteLine($"Role: {loginData.Role}");
    Console.WriteLine($"Token expires at: {loginData.ExpiresAt}");
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"Connection failed: {ex.Message}");
    return;
}

using CancellationTokenSource tokenSource = new CancellationTokenSource();
CancellationToken cancellationToken = tokenSource.Token;
Console.CancelKeyPress += (sender, e) =>
{
    e.Cancel = true;
    Console.WriteLine("Cancellation requested!");
    tokenSource.Cancel();
};

Console.WriteLine();
Console.WriteLine("Select GPS Route:");
Console.WriteLine("1. Speeding Route");
Console.WriteLine("2. Restricted Zone Route");
Console.Write("Your choice: ");

string? choice = Console.ReadLine();

if (choice is not ("1" or "2"))
{
    Console.WriteLine("Invalid route selection.");
    return;
}

var distanceCalculator = new GpsDistanceCalculator();
var osrmService = new OsrmRouteService();
var routeGenerator = new GpsRouteGenerator(distanceCalculator);

const double intervalSeconds = 1.0;
List<GpsLocation> selectedRoute;

try
{
    if (choice == "1")
    {
        List<GpsLocation> speedingWaypoints = new()
        {
            new() { Latitude = 31.958000, Longitude = 35.939300 },
            new() { Latitude = 31.959800, Longitude = 35.938000 }
        };

        var roadPoints = await osrmService.GetRoadGeometryAsync(speedingWaypoints, cancellationToken);
        selectedRoute = routeGenerator.GenerateRoute(
            roadPoints,
            normalSpeedKmh: 50,
            speedingSpeedKmh: 100,
            intervalSeconds: intervalSeconds);
    }
    else
    {
        double zoneLatitude = 31.94935;
        double zoneLongitude = 35.93595;
        double zoneRadiusMeters = 120;

        var roadPoints = await osrmService.GetRoadGeometryAsync(zoneLatitude, zoneLongitude, zoneRadiusMeters, cancellationToken);

        selectedRoute = routeGenerator.GenerateRestrictedZoneRoute(
            roadPoints,
            normalSpeedKmh: 45,
            intervalSeconds: intervalSeconds,
            zoneLatitude: zoneLatitude,
            zoneLongitude: zoneLongitude,
            zoneRadiusMeters: zoneRadiusMeters,
            paddingPoints: 25);
    }
}
catch (Exception ex)
{
    Console.WriteLine($"Route generation failed: {ex.Message}");
    return;
}

Console.WriteLine($"Generated {selectedRoute.Count} GPS points (interval: {intervalSeconds}s).");

int pointNumber = 0;
try
{
    foreach (var gpsLocation in selectedRoute)
    {
        if (cancellationToken.IsCancellationRequested)
            break;

        pointNumber++;
        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/LocationPings", gpsLocation, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine($"Request failed. Status Code: {(int)response.StatusCode}");
            string errorMessage = await response.Content.ReadAsStringAsync(cancellationToken);
            Console.WriteLine($"Error Details: {errorMessage}");
            Console.WriteLine("GPS Simulator stopped because sending the ping failed.");
            break;
        }

        Console.WriteLine(
            $"GPS Point {pointNumber}/{selectedRoute.Count} sent | " +
            $"Lat={gpsLocation.Latitude:F6}, Lon={gpsLocation.Longitude:F6}, Speed={gpsLocation.SpeedKmh} km/h");

        if (gpsLocation.SpeedKmh > 90)
        {
            Console.WriteLine($"Warning! Speed limit exceeded at point {pointNumber}, Speed: {gpsLocation.SpeedKmh} Km/h");
        }

        if (pointNumber < selectedRoute.Count)
            await Task.Delay(TimeSpan.FromSeconds(intervalSeconds), cancellationToken);
    }
}
catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
{
    Console.WriteLine("GPS Simulator cancelled by user.");
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"Failed to communicate with the API: {ex.Message}");
}

Console.WriteLine("GPS Simulator stopped.");