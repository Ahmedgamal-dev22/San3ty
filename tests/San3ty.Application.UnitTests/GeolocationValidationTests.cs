using System;
using San3ty.Application.Common;
using Xunit;

namespace San3ty.Application.UnitTests;

public class GeolocationValidationTests
{
    private const double CairoCenterLat = 30.0444;
    private const double CairoCenterLng = 31.2357;

    [Fact]
    public void ValidatePaymentLocation_WhenLocationIsNull_ReturnsError()
    {
        // Act: Simulates missing GPS / Direct API call (Postman/curl) without location
        var result = GeolocationHelper.ValidatePaymentLocation(null, CairoCenterLat, CairoCenterLng);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains("تعذر التحقق من الموقع الجغرافي", result.ErrorMessage);
    }

    [Theory]
    [InlineData(91.0, 31.0)]
    [InlineData(-91.0, 31.0)]
    [InlineData(30.0, 181.0)]
    [InlineData(30.0, -181.0)]
    [InlineData(0.0, 0.0)]
    public void ValidatePaymentLocation_WhenCoordinatesAreInvalidOrTampered_ReturnsError(double lat, double lng)
    {
        var location = new PaymentLocationDto
        {
            Latitude = lat,
            Longitude = lng,
            Accuracy = 20,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        var result = GeolocationHelper.ValidatePaymentLocation(location, CairoCenterLat, CairoCenterLng);

        Assert.False(result.IsValid);
        Assert.Contains("غير صالحة", result.ErrorMessage);
    }

    [Fact]
    public void ValidatePaymentLocation_WhenTimestampIsStale_ReturnsError()
    {
        // Stale timestamp (15 minutes old, replay attack)
        var location = new PaymentLocationDto
        {
            Latitude = CairoCenterLat,
            Longitude = CairoCenterLng,
            Accuracy = 15,
            Timestamp = DateTimeOffset.UtcNow.AddMinutes(-15).ToUnixTimeMilliseconds()
        };

        var result = GeolocationHelper.ValidatePaymentLocation(location, CairoCenterLat, CairoCenterLng);

        Assert.False(result.IsValid);
        Assert.Contains("منتهية الصلاحية", result.ErrorMessage);
    }

    [Fact]
    public void ValidatePaymentLocation_WhenWithinRadius_ReturnsSuccess()
    {
        // 5 km away from Cairo center (within 25 km allowed radius)
        // Approx 0.04 degrees latitude is ~4.4 km
        var location = new PaymentLocationDto
        {
            Latitude = CairoCenterLat + 0.04,
            Longitude = CairoCenterLng,
            Accuracy = 10,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        var result = GeolocationHelper.ValidatePaymentLocation(location, CairoCenterLat, CairoCenterLng, maxAllowedRadiusKm: 25.0);

        Assert.True(result.IsValid);
        Assert.NotNull(result.DistanceKm);
        Assert.True(result.DistanceKm.Value <= 25.0);
    }

    [Fact]
    public void ValidatePaymentLocation_WhenOutsideRadius_ReturnsError()
    {
        // Alexandria coordinates (~180 km from Cairo)
        var alexLat = 31.2001;
        var alexLng = 29.9187;

        var location = new PaymentLocationDto
        {
            Latitude = alexLat,
            Longitude = alexLng,
            Accuracy = 15,
            Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        var result = GeolocationHelper.ValidatePaymentLocation(location, CairoCenterLat, CairoCenterLng, maxAllowedRadiusKm: 25.0);

        Assert.False(result.IsValid);
        Assert.NotNull(result.DistanceKm);
        Assert.True(result.DistanceKm.Value > 25.0);
        Assert.Contains("يبعد حوالي", result.ErrorMessage);
        Assert.Contains("الحد الأقصى المسموح به 25 كم", result.ErrorMessage);
    }

    [Fact]
    public void CalculateDistanceKm_KnownCities_ReturnsAccurateHaversineDistance()
    {
        // Cairo (30.0444, 31.2357) to Giza (29.9870, 31.2118) is approx 6.7 km
        var distance = GeolocationHelper.CalculateDistanceKm(CairoCenterLat, CairoCenterLng, 29.9870, 31.2118);

        Assert.InRange(distance, 6.0, 7.5);
    }
}
