using TruckTrack.GpsSimulator.Models;

namespace TruckTrack.GpsSimulator.Helper
{
    public class GpsDistanceCalculator
    {
        private const double EarthRadiusMeters = 6371000;
        public double CalculateDistance(GpsLocation point1, GpsLocation point2)
        {
            double latitude1 = (point1.Latitude * Math.PI) / 180;
            double longitude1 = (point1.Longitude * Math.PI) / 180;

            double latitude2 = (point2.Latitude * Math.PI) / 180;
            double longitude2 = (point2.Longitude * Math.PI) / 180;

            double a = Math.Pow(Math.Sin((latitude2 - latitude1) / 2), 2) + Math.Cos(latitude1) * Math.Cos(latitude2) * Math.Pow((Math.Sin((longitude2 - longitude1) / 2)), 2);
            a = Math.Clamp(a, 0, 1);
            double c = 2 * Math.Asin(Math.Sqrt(a));
            double distance = c * EarthRadiusMeters;
            return distance;
        }

        public double CalculateTravelDistance(double speedKmh, double seconds)
        {
            double distanceInMeters = speedKmh * (seconds / 3600) * 1000;
            return distanceInMeters;
        }

        public double CalculateNextLatitude(double currentLatitude, double distanceMeters)
        {
            double latitudeDifference = distanceMeters / 111000;
            double newLatitude = currentLatitude - latitudeDifference;
            return newLatitude;
        }
    }
}
