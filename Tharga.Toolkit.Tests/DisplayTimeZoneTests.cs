using System;
using AwesomeAssertions;
using Xunit;

namespace Tharga.Toolkit.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public class DisplayTimeZoneCollection
{
    public const string Name = "DisplayTimeZone";
}

[Collection(DisplayTimeZoneCollection.Name)]
public class DisplayTimeZoneTests : IDisposable
{
    private static readonly DateTime WinterUtc = new(2026, 11, 17, 13, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime SummerUtc = new(2026, 7, 1, 13, 0, 0, DateTimeKind.Utc);

    private static TimeZoneInfo Stockholm => TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");

    public void Dispose()
    {
        DisplayTimeZone.Current = null;
    }

    [Fact]
    public void Defaults_to_the_server_zone()
    {
        DisplayTimeZone.Current.Should().Be(TimeZoneInfo.Local);
    }

    [Fact]
    public void Setting_null_goes_back_to_the_server_zone()
    {
        DisplayTimeZone.Current = Stockholm;

        DisplayTimeZone.Current = null;

        DisplayTimeZone.Current.Should().Be(TimeZoneInfo.Local);
    }

    [Theory]
    [InlineData(DateTimeKind.Utc)]
    [InlineData(DateTimeKind.Unspecified)]
    [InlineData(DateTimeKind.Local)]
    public void Without_a_display_zone_the_strings_match_ToLocalTime(DateTimeKind kind)
    {
        var value = DateTime.SpecifyKind(WinterUtc, kind);

        value.ToLocalDateTimeString().Should().Be(value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"));
        value.ToLocalDateString().Should().Be(value.ToLocalTime().ToString("yyyy-MM-dd"));
        value.ToLocalTimeString().Should().Be(value.ToLocalTime().ToString("HH:mm:ss"));
    }

    [Fact]
    public void Shows_the_display_zone_in_winter()
    {
        DisplayTimeZone.Current = Stockholm;

        WinterUtc.ToLocalTimeString("HH:mm").Should().Be("14:00");
    }

    [Fact]
    public void Shows_the_display_zone_in_summer()
    {
        DisplayTimeZone.Current = Stockholm;

        SummerUtc.ToLocalTimeString("HH:mm").Should().Be("15:00");
    }

    [Fact]
    public void Reads_an_unspecified_value_as_utc()
    {
        DisplayTimeZone.Current = Stockholm;

        DateTime.SpecifyKind(WinterUtc, DateTimeKind.Unspecified).ToLocalTimeString("HH:mm").Should().Be("14:00");
    }

    [Fact]
    public void Converts_a_server_local_value_to_the_display_zone()
    {
        DisplayTimeZone.Current = Stockholm;

        WinterUtc.ToLocalTime().ToLocalTimeString("HH:mm").Should().Be("14:00");
    }

    [Fact]
    public void The_date_follows_the_display_zone_across_midnight()
    {
        DisplayTimeZone.Current = Stockholm;
        var lateEvening = new DateTime(2026, 11, 17, 23, 30, 0, DateTimeKind.Utc);

        lateEvening.ToLocalDateString().Should().Be("2026-11-18");
        ((DateTime?)lateEvening).ToLocalDateTimeString().Should().Be("2026-11-18 00:30:00");
    }

    [Fact]
    public void A_null_value_is_still_an_empty_string()
    {
        DisplayTimeZone.Current = Stockholm;

        ((DateTime?)null).ToLocalDateString().Should().BeEmpty();
        ((DateTime?)null).ToLocalTimeString().Should().BeEmpty();
        ((DateTime?)null).ToLocalDateTimeString().Should().BeEmpty();
        ((DateTime?)null).ToDisplayTime().Should().BeNull();
    }

    [Fact]
    public void The_smallest_value_does_not_throw_in_a_zone_behind_utc()
    {
        DisplayTimeZone.Current = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

        var act = () => DateTime.MinValue.ToDisplayTime();

        act.Should().NotThrow();
    }

    [Fact]
    public void Now_and_Today_are_in_the_display_zone()
    {
        DisplayTimeZone.Current = TimeZoneInfo.FindSystemTimeZoneById("Pacific/Kiritimati");

        var now = DisplayTimeZone.Now;
        var expected = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, DisplayTimeZone.Current);

        (expected - now).Duration().Should().BeLessThan(TimeSpan.FromMinutes(1));
        DisplayTimeZone.Today.Should().Be(DisplayTimeZone.Now.Date);
    }

    [Fact]
    public void Relative_times_are_not_affected()
    {
        var value = DateTime.UtcNow.AddHours(-3);
        var options = new DurationOptions { BaseValue = DateTime.UtcNow };
        var before = value.ToLocalDurationString(options);

        DisplayTimeZone.Current = Stockholm;

        value.ToLocalDurationString(new DurationOptions { BaseValue = options.BaseValue }).Should().Be(before);
    }
}
