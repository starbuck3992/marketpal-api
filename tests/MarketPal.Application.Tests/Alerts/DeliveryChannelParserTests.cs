using FluentAssertions;
using MarketPal.Application.Alerts;

namespace MarketPal.Application.Tests.Alerts;

public class DeliveryChannelParserTests
{
    [Fact]
    public void TryNormalize_Null_FailsWithError()
    {
        var ok = DeliveryChannelParser.TryNormalize(null, out var csv, out var error);

        ok.Should().BeFalse();
        csv.Should().BeEmpty();
        error.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void TryNormalize_Empty_FailsWithError()
    {
        var ok = DeliveryChannelParser.TryNormalize([], out _, out var error);

        ok.Should().BeFalse();
        error.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void TryNormalize_UnknownToken_FailsWithError()
    {
        var ok = DeliveryChannelParser.TryNormalize(["Email", "Sms"], out _, out var error);

        ok.Should().BeFalse();
        error.Should().Contain("Sms");
    }

    [Fact]
    public void TryNormalize_SingleValid_ReturnsCanonicalCsv()
    {
        var ok = DeliveryChannelParser.TryNormalize(["Email"], out var csv, out var error);

        ok.Should().BeTrue();
        csv.Should().Be("Email");
        error.Should().BeNull();
    }

    [Fact]
    public void TryNormalize_MultipleValid_ReturnsCommaSeparated()
    {
        var ok = DeliveryChannelParser.TryNormalize(["Email", "Discord"], out var csv, out _);

        ok.Should().BeTrue();
        csv.Should().Be("Email,Discord");
    }

    [Fact]
    public void TryNormalize_MixedCase_NormalizesToEnumName()
    {
        var ok = DeliveryChannelParser.TryNormalize(["  discord  "], out var csv, out _);

        ok.Should().BeTrue();
        csv.Should().Be("Discord");
    }

    [Fact]
    public void TryNormalize_Duplicates_AreDeduped()
    {
        // Two tokens (within the cap) that collapse to one channel case-insensitively.
        var ok = DeliveryChannelParser.TryNormalize(["Email", "email"], out var csv, out _);

        ok.Should().BeTrue();
        csv.Should().Be("Email");
    }

    [Fact]
    public void TryNormalize_MoreTokensThanChannels_FailsWithError()
    {
        // Guards the uncapped-collection vector: reject before iterating an oversized array.
        var ok = DeliveryChannelParser.TryNormalize(["Email", "Discord", "Email"], out _, out var error);

        ok.Should().BeFalse();
        error.Should().NotBeNullOrEmpty();
    }
}
