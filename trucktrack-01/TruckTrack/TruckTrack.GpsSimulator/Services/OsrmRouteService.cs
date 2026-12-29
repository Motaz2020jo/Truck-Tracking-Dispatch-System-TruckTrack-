using System.Globalization;
using System.Text.Json;
using TruckTrack.GpsSimulator.Helper;
using TruckTrack.GpsSimulator.Models;

namespace TruckTrack.GpsSimulator.Services
{
    public class OsrmRouteService
    {
        private readonly HttpClient _httpClient;
        private readonly GpsDistanceCalculator _distanceCalculator;

        public OsrmRouteService()
        {
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30)
            };

            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("TruckTrack-GpsSimulator/1.0");

            _distanceCalculator = new GpsDistanceCalculator();
        }

        public async Task<List<GpsLocation>> GetRoadGeometryAsync(IReadOnlyList<GpsLocation> waypoints, CancellationToken cancellationToken)
        {
            if (waypoints == null || waypoints.Count < 2)
            {
                throw new ArgumentException(
                    "At least two waypoints are required.");
            }

            Console.WriteLine($"Sending {waypoints.Count} route waypoints to OSRM...");

            List<GpsLocation> roadPoints = await RequestRoadRouteAsync(waypoints, cancellationToken);

            Console.WriteLine($"OSRM returned {roadPoints.Count} road points.");

            return DensifyRoadGeometry(roadPoints, 5);
        }

        public async Task<List<GpsLocation>> GetRoadGeometryAsync(double zoneLatitude, double zoneLongitude, double zoneRadiusMeters, CancellationToken cancellationToken)
        {
            if (zoneRadiusMeters <= 0)
            {
                throw new ArgumentException(
                    "Zone radius must be greater than zero.");
            }

            List<GpsLocation> routeWaypoints = new()
            {
                new() { Latitude = 31.947200, Longitude = 35.934100 },
                new() { Latitude = 31.951600, Longitude = 35.937800 }
            };

            Console.WriteLine($"Sending {routeWaypoints.Count} route waypoints to OSRM...");

            List<GpsLocation> roadPoints = await RequestRoadRouteAsync(routeWaypoints, cancellationToken);

            Console.WriteLine($"OSRM returned {roadPoints.Count} road points.");

            GpsLocation zoneCenter = new()
            {
                Latitude = zoneLatitude,
                Longitude = zoneLongitude
            };

            double insideDistance = CalculateInsideDistance(roadPoints, zoneCenter, zoneRadiusMeters);

            Console.WriteLine($"Road distance inside restricted zone: " + $"{insideDistance:F2} meters");

            if (insideDistance <= 0)
            {
                throw new InvalidOperationException("The OSRM road route does not cross the restricted zone.");
            }

            return DensifyRoadGeometry(roadPoints, 5);
        }

        private async Task<List<GpsLocation>> RequestRoadRouteAsync(IReadOnlyList<GpsLocation> waypoints,CancellationToken cancellationToken)
        {
            string coordinates = string.Join(";", waypoints.Select(point =>
                $"{point.Longitude.ToString(CultureInfo.InvariantCulture)}," +
                $"{point.Latitude.ToString(CultureInfo.InvariantCulture)}"));

            string requestUrl = $"https://router.project-osrm.org/route/v1/driving/{coordinates}" + "?overview=full&geometries=geojson&steps=false";

            using HttpResponseMessage response = await _httpClient.GetAsync(requestUrl, cancellationToken);

            response.EnsureSuccessStatusCode();

            await using Stream responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);

            using JsonDocument document = await JsonDocument.ParseAsync(responseStream, cancellationToken: cancellationToken);

            JsonElement root = document.RootElement;

            string? code = root.GetProperty("code").GetString();

            if (code != "Ok")
            {
                throw new InvalidOperationException(
                    $"OSRM route error: {code}");
            }

            JsonElement routes = root.GetProperty("routes");

            if (routes.GetArrayLength() == 0)
            {
                throw new InvalidOperationException("OSRM returned no routes.");
            }

            JsonElement coordinatesArray = routes[0]
                .GetProperty("geometry")
                .GetProperty("coordinates");

            List<GpsLocation> roadPoints = new();

            foreach (JsonElement coordinate in
                coordinatesArray.EnumerateArray())
            {
                roadPoints.Add(new GpsLocation
                {
                    Longitude = coordinate[0].GetDouble(),
                    Latitude = coordinate[1].GetDouble(),
                    SpeedKmh = 30
                });
            }

            return roadPoints;
        }

        private double CalculateInsideDistance(IReadOnlyList<GpsLocation> roadPoints, GpsLocation zoneCenter, double zoneRadiusMeters)
        {
            double insideDistance = 0;

            const int subdivisions = 10;

            for (int i = 0; i < roadPoints.Count - 1; i++)
            {
                GpsLocation first = roadPoints[i];
                GpsLocation second = roadPoints[i + 1];

                double segmentDistance = _distanceCalculator.CalculateDistance(first, second);

                if (segmentDistance <= 0)
                    continue;

                for (int part = 0; part < subdivisions; part++)
                {
                    double ratio = (part + 0.5) / subdivisions;

                    GpsLocation middlePoint = new()
                    {
                        Latitude = first.Latitude + (second.Latitude - first.Latitude) * ratio,

                        Longitude = first.Longitude + (second.Longitude - first.Longitude) * ratio
                    };

                    double distanceFromCenter = _distanceCalculator.CalculateDistance(middlePoint, zoneCenter);

                    if (distanceFromCenter <= zoneRadiusMeters)
                    {
                        insideDistance += segmentDistance / subdivisions;
                    }
                }
            }

            return insideDistance;
        }

        private List<GpsLocation> DensifyRoadGeometry(IReadOnlyList<GpsLocation> roadPoints, double maxSegmentMeters)
        {
            List<GpsLocation> result = new();

            for (int i = 0; i < roadPoints.Count - 1; i++)
            {
                GpsLocation start = roadPoints[i];
                GpsLocation end = roadPoints[i + 1];

                double distance = _distanceCalculator.CalculateDistance(start, end);

                int segments = Math.Max(1, (int)Math.Ceiling(distance / maxSegmentMeters));

                for (int j = 0; j < segments; j++)
                {
                    double ratio = (double)j / segments;

                    result.Add(new GpsLocation
                    {
                        Latitude = start.Latitude + (end.Latitude - start.Latitude) * ratio,

                        Longitude = start.Longitude + (end.Longitude - start.Longitude) * ratio,

                        SpeedKmh = 30
                    });
                }
            }

            if (roadPoints.Count > 0)
            {
                result.Add(roadPoints[^1]);
            }

            return result;
        }
    }
}