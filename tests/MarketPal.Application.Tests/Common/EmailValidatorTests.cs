using FluentAssertions;
using MarketPal.Application.Common;

namespace MarketPal.Application.Tests.Common;

public class EmailValidatorTests
{
    [Theory]
    [InlineData("user@example.com")]
    [InlineData("a.b+tag@sub.domain.co")]
    [InlineData("USER@EXAMPLE.COM")]
    public void IsValid_WellFormed_ReturnsTrue(string email)
    {
        EmailValidator.IsValid(email).Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("notanemail")]
    [InlineData("@nolocalpart.com")]
    public void IsValid_Malformed_ReturnsFalse(string? email)
    {
        EmailValidator.IsValid(email).Should().BeFalse();
    }
}
