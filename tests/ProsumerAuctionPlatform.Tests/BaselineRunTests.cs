using ProsumerAuctionPlatform.DatabaseConnections;
using ProsumerAuctionPlatform.Services;
using Xunit;

namespace ProsumerAuctionPlatform.Tests;

/// <summary>Whole days of the baseline, with all agents and the real dataset.</summary>
public class BaselineRunTests
{
    private const double Tolerance = 1e-6; // kWh

    static BaselineRunTests() =>
        DatabaseConnection.Configure(Path.Combine(AppContext.BaseDirectory, "data", "gecad-community.db"));

    private static RunRecorder Run(bool cars, int days = 1)
    {
        var settings = new SimulationSettings { Simulation = new SimulationOptions { ElectricCars = cars, Days = days } };
        var households = Services.Community.Build(settings);
        var recorder = new RunRecorder(households, settings.TotalTicks);
        new World(settings, households, recorder).Start();
        return recorder;
    }

    // The expected totals come from tools/reference_model.py, which shares no code with the simulation.
    [Theory]
    [InlineData(false, 3398.087, 341.492, 596.1811)]
    [InlineData(true, 6056.585, 341.492, 1154.1227)]
    public void Matches_the_reference_model(bool cars, double import, double export, double billed)
    {
        var ticks = PerTick(Run(cars));
        Assert.Equal(import, ticks.Sum(t => t.Import), tolerance: 0.001);
        Assert.Equal(export, ticks.Sum(t => t.Export), tolerance: 0.001);
        Assert.Equal(billed, ticks.Sum(t => t.CostEur!.Value), tolerance: 0.0001);
    }

    [Fact]
    public void Every_car_regains_its_energy_every_day_and_only_at_home()
    {
        var recorder = Run(cars: true, days: 2);
        Assert.All(recorder.Households, household =>
        {
            var car = household.Car!;
            var ticks = recorder.TicksOf(household.Name).ToList();
            Assert.All(ticks, t => Assert.InRange(t.Values.Car, 0, car.IsHome(t.Tick % 96) ? car.MaxPerTick : 0));
            Assert.All(ticks.Chunk(96), day => Assert.Equal(car.DailyEnergyKWh, day.Sum(t => t.Values.Car), Tolerance));
        });
    }

    [Fact]
    public void Energy_balances_and_batteries_stay_within_their_capacity()
    {
        var recorder = Run(cars: true);
        Assert.All(recorder.Households, household =>
            Assert.All(recorder.TicksOf(household.Name), t =>
            {
                var v = t.Values;
                Assert.Equal(0, v.Generation - v.Load - v.Car - (v.Export - v.Import) - (v.BatteryIn - v.BatteryOut), Tolerance);
                Assert.InRange(v.BatteryCharge, 0, (household.Battery?.MaximumCapacity ?? 0) + Tolerance);
            }));
    }

    private static List<HouseholdTick> PerTick(RunRecorder recorder) =>
        Enumerable.Range(0, recorder.TotalTicks).Select(tick => recorder.CommunityTick(tick)!).ToList();
}
