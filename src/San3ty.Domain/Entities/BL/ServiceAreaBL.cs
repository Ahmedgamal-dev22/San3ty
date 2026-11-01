using San3ty.Domain.Entities.Models;

namespace San3ty.Domain.Entities.BL;

public static class ServiceAreaBL
{
    public static bool Covers(ServiceArea area, string governorate, string district) =>
        area.Governorate.Equals(governorate, StringComparison.OrdinalIgnoreCase) &&
        area.District.Equals(district, StringComparison.OrdinalIgnoreCase);

    public static bool IsAreaServed(IEnumerable<ServiceArea> areas, string governorate, string district) =>
        areas.Any(a => Covers(a, governorate, district));
}
