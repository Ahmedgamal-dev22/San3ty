using System;

namespace San3ty.Application.Common;

public class PaymentLocationDto
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? Accuracy { get; set; }
    public long? Timestamp { get; set; }
}

public class LocationValidationResult
{
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }
    public double? DistanceKm { get; set; }
    public DateTime? LocationTimestamp { get; set; }
}

public static class GeolocationHelper
{
    public const double EarthRadiusKm = 6371.0;
    public const double DefaultAllowedRadiusKm = 25.0;
    public const int MaxStaleMinutes = 10;

    /// <summary>
    /// Calculates great-circle distance between two coordinates in kilometers using Haversine formula.
    /// </summary>
    public static double CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        var dLat = DegreesToRadians(lat2 - lat1);
        var dLon = DegreesToRadians(lon2 - lon1);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(DegreesToRadians(lat1)) * Math.Cos(DegreesToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return EarthRadiusKm * c;
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;

    /// <summary>
    /// Validates payment location against service location, range boundaries, and timestamp freshness.
    /// </summary>
    public static LocationValidationResult ValidatePaymentLocation(
        PaymentLocationDto? location,
        double? serviceLat,
        double? serviceLng,
        double maxAllowedRadiusKm = DefaultAllowedRadiusKm)
    {
        if (location == null)
        {
            return new LocationValidationResult
            {
                IsValid = false,
                ErrorMessage = "تعذر التحقق من الموقع الجغرافي. يرجى السماح للمتصفح بالوصول لموقعك الحالي لإتمام الدفع بأمان."
            };
        }

        // 1. Coordinates range validation
        if (location.Latitude < -90.0 || location.Latitude > 90.0 ||
            location.Longitude < -180.0 || location.Longitude > 180.0 ||
            (Math.Abs(location.Latitude) < 0.0001 && Math.Abs(location.Longitude) < 0.0001))
        {
            return new LocationValidationResult
            {
                IsValid = false,
                ErrorMessage = "إحداثيات الموقع غير صالحة أو غير متوفرة."
            };
        }

        // 2. Timestamp freshness check
        DateTime locationTime = DateTime.UtcNow;
        if (location.Timestamp.HasValue && location.Timestamp.Value > 0)
        {
            try
            {
                locationTime = DateTimeOffset.FromUnixTimeMilliseconds(location.Timestamp.Value).UtcDateTime;
                var age = DateTime.UtcNow - locationTime;
                if (age.TotalMinutes > MaxStaleMinutes || age.TotalMinutes < -5)
                {
                    return new LocationValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "بيانات الموقع منتهية الصلاحية. يرجى إعادة محاولة تحديد الموقع لتأكيد العملية."
                    };
                }
            }
            catch
            {
                locationTime = DateTime.UtcNow;
            }
        }

        // 3. Distance check from booking service location
        double? distance = null;
        if (serviceLat.HasValue && serviceLng.HasValue &&
            Math.Abs(serviceLat.Value) > 0.0001 && Math.Abs(serviceLng.Value) > 0.0001)
        {
            distance = CalculateDistanceKm(location.Latitude, location.Longitude, serviceLat.Value, serviceLng.Value);
            if (distance.Value > maxAllowedRadiusKm)
            {
                return new LocationValidationResult
                {
                    IsValid = false,
                    DistanceKm = Math.Round(distance.Value, 1),
                    LocationTimestamp = locationTime,
                    ErrorMessage = $"موقعك الحالي يبعد حوالي {Math.Round(distance.Value, 1)} كم عن عنوان الصيانة المحدد للحجز (الحد الأقصى المسموح به {maxAllowedRadiusKm} كم). يجب أن تكون متواجداً بالقرب من موقع الخدمة لإتمام الدفع."
                };
            }
        }

        return new LocationValidationResult
        {
            IsValid = true,
            DistanceKm = distance.HasValue ? Math.Round(distance.Value, 2) : null,
            LocationTimestamp = locationTime
        };
    }
}
