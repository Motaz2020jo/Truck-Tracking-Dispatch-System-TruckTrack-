using Microsoft.AspNetCore.SignalR.Client;
using System.Net.Http.Json;
using TruckTrack.Core.DTOs.Alerts;
using TruckTrack.Core.DTOs.Auth;
using TruckTrack.Core.DTOs.Trucks;

Console.WriteLine("Starting Dispatcher Simulator...");

// 1. API address
string hubUrl = "https://localhost:7229/hubs/location";


Console.WriteLine("=== Dispatcher Login ===");

Console.Write("Email: ");
string email = Console.ReadLine() ?? string.Empty;

Console.Write("Password: ");
string password = Console.ReadLine() ?? string.Empty;

using HttpClient client = new HttpClient
{
    BaseAddress = new Uri("https://localhost:7229")
};

var loginRequest = new LoginRequestDto
{
    Email = email,
    Password = password
};

using HttpResponseMessage loginResponse =
    await client.PostAsJsonAsync("api/Auth/login", loginRequest);

if (!loginResponse.IsSuccessStatusCode)
{
    string error = await loginResponse.Content.ReadAsStringAsync();

    Console.WriteLine("Login failed!");
    Console.WriteLine($"Error: {error}");

    return;
}

LoginResponseDto? loginData =
    await loginResponse.Content.ReadFromJsonAsync<LoginResponseDto>();

if (loginData == null || string.IsNullOrWhiteSpace(loginData.Token))
{
    Console.WriteLine("Failed to retrieve JWT Token.");
    return;
}

if (loginData.Role != "Dispatcher")
{
    Console.WriteLine("Only Dispatchers can connect to LocationHub.");
    return;
}

if (loginData.MustChangePassword)
{
    Console.WriteLine("You must change your password before continuing.");
    return;
}

string token = loginData.Token;

Console.WriteLine($"Welcome {loginData.FullName}!");
Console.WriteLine($"Role: {loginData.Role}");
Console.WriteLine($"Token expires at: {loginData.ExpiresAt}");
Console.WriteLine("Login successful!");


// 3. Build SignalR connection
var connection = new HubConnectionBuilder()
    .WithUrl(hubUrl, options =>
    {
        options.AccessTokenProvider = () => Task.FromResult<string?>(token);
    })
    .WithAutomaticReconnect()
    .Build();

// 4. Listen for incoming location updates
connection.On<LocationPingResponseDto>(
    "LocationPingReceived",
    location =>
    {
        Console.WriteLine("\nNew Location Received!");
        Console.WriteLine($"Trip ID: {location.TripId}");
        Console.WriteLine($"Latitude: {location.Latitude}");
        Console.WriteLine($"Longitude: {location.Longitude}");
        Console.WriteLine($"Speed: {location.SpeedKmh} km/h");
        Console.WriteLine($"Recorded At: {location.RecordedAt}");
        Console.WriteLine("--------------------------------");
    });

connection.On<ActiveTruckLocationDto>(
    "TruckLocationUpdated",
    location =>
    {
        Console.WriteLine("\n=== Truck Location Updated (FR-18) ===");
        Console.WriteLine($"Trip ID: {location.TripId}");
        Console.WriteLine($"Truck ID: {location.TruckId}");
        Console.WriteLine($"Truck Plate: {location.TruckPlateNumber}");
        Console.WriteLine($"Driver ID: {location.DriverId}");
        Console.WriteLine($"Driver Name: {location.DriverName}");
        Console.WriteLine($"Latitude: {location.Latitude}");
        Console.WriteLine($"Longitude: {location.Longitude}");
        Console.WriteLine($"Speed: {location.SpeedKmh} km/h");
        Console.WriteLine($"Last Update: {location.LastUpdateTime}");
        Console.WriteLine("--------------------------------");
    });

connection.On<AlertResponseDto>(
    "AlertToDispatchers",
    alert =>
    {
        Console.WriteLine("\n=== NEW ALERT RECEIVED (FR-21) ===");
        Console.WriteLine($"Alert ID: {alert.AlertId}");
        Console.WriteLine($"Trip ID: {alert.TripId}");
        Console.WriteLine($"Type: {alert.Type}");
        Console.WriteLine($"Message: {alert.Message}");
        Console.WriteLine($"Latitude: {alert.Latitude}");
        Console.WriteLine($"Longitude: {alert.Longitude}");
        Console.WriteLine($"Created At: {alert.CreatedAt}");
        Console.WriteLine("--------------------------------");
    });

// 5. Start connection
try
{
    await connection.StartAsync();

    Console.WriteLine("Connected to LocationHub successfully!");
    Console.WriteLine("Waiting for GPS updates...");
    Console.WriteLine("Press Ctrl+C to stop.");

    await Task.Delay(Timeout.Infinite);
}
catch (Exception ex)
{
    Console.WriteLine($"Connection failed: {ex.Message}");
}
finally
{
    await connection.DisposeAsync();
}


// DTO received from API
public class LocationPingResponseDto
{
    public int TripId { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double SpeedKmh { get; set; }
    public DateTime RecordedAt { get; set; }
}
