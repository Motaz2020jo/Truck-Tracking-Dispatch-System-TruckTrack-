using System;
using System.Collections.Generic;
using System.Linq;
using TruckTrack.GpsSimulator.Helper;
using TruckTrack.GpsSimulator.Models;

namespace TruckTrack.GpsSimulator.Services
{
    public class GpsRouteGenerator
    {
        private readonly GpsDistanceCalculator _distanceCalculator;

        public GpsRouteGenerator(GpsDistanceCalculator distanceCalculator)
        {
            _distanceCalculator = distanceCalculator ?? throw new ArgumentNullException(nameof(distanceCalculator));
        }

        public List<GpsLocation> GenerateRoute(IReadOnlyList<GpsLocation> roadPoints, double normalSpeedKmh, double speedingSpeedKmh, double intervalSeconds)
        {
            if (roadPoints == null || roadPoints.Count < 2)
                throw new ArgumentException("At least two road points are required.");

            if (roadPoints.Any(point => point == null || !double.IsFinite(point.Latitude) || point.Latitude < -90 || point.Latitude > 90 || !double.IsFinite(point.Longitude) || point.Longitude < -180 || point.Longitude > 180))
            {
                throw new ArgumentException("Road points contain invalid coordinates.");
            }

            if (!double.IsFinite(normalSpeedKmh) || normalSpeedKmh <= 0)
                throw new ArgumentException("Normal speed must be greater than zero.");

            if (!double.IsFinite(speedingSpeedKmh) || speedingSpeedKmh <= 0)
                throw new ArgumentException("Speed must be greater than zero.");

            if (!double.IsFinite(intervalSeconds) || intervalSeconds <= 0)
                throw new ArgumentException("Interval must be greater than zero.");

            double totalRouteDistance = 0;
            for (int i = 0; i < roadPoints.Count - 1; i++)
            {
                totalRouteDistance += _distanceCalculator.CalculateDistance(
                    roadPoints[i],
                    roadPoints[i + 1]);
            }

            if (totalRouteDistance <= 0)
                throw new ArgumentException("Route distance must be greater than zero.");

            List<GpsLocation> generatedPoints = new();

            double currentLatitude = roadPoints[0].Latitude;
            double currentLongitude = roadPoints[0].Longitude;

            generatedPoints.Add(new GpsLocation
            {
                Latitude = currentLatitude,
                Longitude = currentLongitude,
                SpeedKmh = normalSpeedKmh
            });

            int currentSegmentIndex = 0;
            double traveledDistance = 0;
            bool speedingPointSent = false;

            while (currentSegmentIndex < roadPoints.Count - 1)
            {
                double progress = traveledDistance / totalRouteDistance;
                bool shouldSpeed = !speedingPointSent && progress >= 0.45;
                double currentSpeedKmh = shouldSpeed ? speedingSpeedKmh : normalSpeedKmh;

                double remainingDistance = _distanceCalculator.CalculateTravelDistance(currentSpeedKmh, intervalSeconds);

                while (remainingDistance > 0 && currentSegmentIndex < roadPoints.Count - 1)
                {
                    double targetLatitude = roadPoints[currentSegmentIndex + 1].Latitude;
                    double targetLongitude = roadPoints[currentSegmentIndex + 1].Longitude;

                    double segmentDistance = _distanceCalculator.CalculateDistance(
                        new GpsLocation { Latitude = currentLatitude, Longitude = currentLongitude },
                        new GpsLocation { Latitude = targetLatitude, Longitude = targetLongitude });

                    if (segmentDistance <= 0.001)
                    {
                        currentLatitude = targetLatitude;
                        currentLongitude = targetLongitude;
                        currentSegmentIndex++;
                        continue;
                    }

                    if (segmentDistance <= remainingDistance)
                    {
                        currentLatitude = targetLatitude;
                        currentLongitude = targetLongitude;
                        remainingDistance -= segmentDistance;
                        traveledDistance += segmentDistance;
                        currentSegmentIndex++;
                    }
                    else
                    {
                        double ratio = remainingDistance / segmentDistance;
                        currentLatitude += (targetLatitude - currentLatitude) * ratio;
                        currentLongitude += (targetLongitude - currentLongitude) * ratio;
                        traveledDistance += remainingDistance;
                        remainingDistance = 0;
                    }
                }

                generatedPoints.Add(new GpsLocation
                {
                    Latitude = currentLatitude,
                    Longitude = currentLongitude,
                    SpeedKmh = currentSpeedKmh
                });

                if (shouldSpeed)
                    speedingPointSent = true;
            }

            return generatedPoints;
        }

        public List<GpsLocation> GenerateRestrictedZoneRoute(IReadOnlyList<GpsLocation> roadPoints, double normalSpeedKmh, double intervalSeconds, double zoneLatitude, double zoneLongitude, double zoneRadiusMeters, int paddingPoints = 10)
        {
            if (roadPoints == null || roadPoints.Count < 2)
                throw new ArgumentException("At least two road points are required.");

            if (normalSpeedKmh <= 0 || intervalSeconds <= 0 || zoneRadiusMeters <= 0)
                throw new ArgumentException("Speed, interval, and radius must be greater than zero.");

            if (paddingPoints < 1)
                paddingPoints = 1;

            GpsLocation zoneCenter = new()
            {
                Latitude = zoneLatitude,
                Longitude = zoneLongitude
            };

            int bestEntryIndex = -1;
            int bestExitIndex = -1;
            double bestInsideDistance = double.MaxValue;

            int index = 0;
            while (index < roadPoints.Count)
            {
                double distance = _distanceCalculator.CalculateDistance(roadPoints[index], zoneCenter);

                if (distance <= zoneRadiusMeters)
                {
                    int entry = index;
                    while (index < roadPoints.Count &&
                           _distanceCalculator.CalculateDistance(roadPoints[index], zoneCenter) <= zoneRadiusMeters)
                    {
                        index++;
                    }

                    int exit = index - 1;

                    if (entry > 0 && exit < roadPoints.Count - 1 && exit > entry)
                    {
                        double insideDistance = 0;
                        for (int i = entry; i < exit; i++)
                        {
                            insideDistance += _distanceCalculator.CalculateDistance(roadPoints[i], roadPoints[i + 1]);
                        }

                        if (insideDistance < bestInsideDistance)
                        {
                            bestInsideDistance = insideDistance;
                            bestEntryIndex = entry;
                            bestExitIndex = exit;
                        }
                    }
                }
                else
                {
                    index++;
                }
            }

            if (bestEntryIndex < 1 || bestExitIndex <= bestEntryIndex || bestExitIndex >= roadPoints.Count - 1)
                throw new InvalidOperationException("No complete restricted-zone crossing was found.");

            Console.WriteLine($"Selected inside road section: {bestInsideDistance:F2} meters");

            int startIndex = Math.Max(0, bestEntryIndex - paddingPoints);
            int endIndex = Math.Min(roadPoints.Count - 1, bestExitIndex + paddingPoints);

            List<GpsLocation> selectedPoints = roadPoints
                .Skip(startIndex)
                .Take(endIndex - startIndex + 1)
                .ToList();

            return GenerateRoute(selectedPoints, normalSpeedKmh, normalSpeedKmh, intervalSeconds);
        }
    }
}