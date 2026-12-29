using ProsumerAuctionPlatform.Services;
using Xunit;

namespace ProsumerAuctionPlatform.Tests;

public class CarSpecTests
{
    // 8 kW = 2 kWh per tick; away from period 30 up to and including 91, so 4 ticks at home in the evening.
    private static CarSpec Car(double dailyEnergy) => new(dailyEnergy, DeparturePeriod: 30, ArrivalPeriod: 92, ChargerKw: 8);

    [Theory]
    [InlineData(0, true)]
    [InlineData(29, true)]
    [InlineData(30, false)]
    [InlineData(91, false)]
    [InlineData(92, true)]
    [InlineData(95, true)]
    public void Is_home_before_departure_and_from_arrival_on(int period, bool home) =>
        Assert.Equal(home, Car(5).IsHome(period));

    [Theory]
    [InlineData(5, 0)]   // fits into the evening
    [InlineData(8, 0)]   // exactly fills it
    [InlineData(11, 3)]  // the rest is charged after midnight
    public void Only_what_the_evening_cannot_deliver_is_missing_at_midnight(double dailyEnergy, double missing) =>
        Assert.Equal(missing, Car(dailyEnergy).MissingAtMidnight, precision: 9);
}
