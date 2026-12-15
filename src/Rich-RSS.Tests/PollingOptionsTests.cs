using System;
using FluentAssertions;
using Rich_RSS.Feeding;
using Xunit;

namespace Rich_RSS.Tests;

/// <summary>
/// Tests for polling configuration options.
/// </summary>
public class PollingOptionsTests
{
    [Fact]
    public void Enabled_DefaultsToTrue()
    {
        var options = new PollingOptions();

        options.Enabled.Should().BeTrue();
    }

    [Fact]
    public void Interval_DefaultsTo30Minutes()
    {
        var options = new PollingOptions();

        options.Interval.Should().Be(TimeSpan.FromMinutes(30));
    }

    [Fact]
    public void InitialDelay_DefaultsTo1Minute()
    {
        var options = new PollingOptions();

        options.InitialDelay.Should().Be(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void Properties_CanBeSetAndRetrieved()
    {
        var options = new PollingOptions
        {
            Enabled = false,
            Interval = TimeSpan.FromSeconds(60),
            InitialDelay = TimeSpan.FromSeconds(5)
        };

        options.Enabled.Should().BeFalse();
        options.Interval.Should().Be(TimeSpan.FromSeconds(60));
        options.InitialDelay.Should().Be(TimeSpan.FromSeconds(5));
    }
}