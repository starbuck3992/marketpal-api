using FluentAssertions;
using MarketPal.Application.Common;

namespace MarketPal.Application.Tests.Common;

public class AvatarUrlsTests
{
    [Fact]
    public void Discord_IdAndAvatarPresent_BuildsCdnUrl()
    {
        AvatarUrls.Discord("123456789", "abc123def")
            .Should().Be("https://cdn.discordapp.com/avatars/123456789/abc123def.png");
    }

    [Theory]
    [InlineData(null, "abc123def")]   // no Discord id (email-only user)
    [InlineData("123456789", null)]   // linked, but no avatar set
    [InlineData(null, null)]
    public void Discord_MissingIdOrAvatar_ReturnsNull(string? discordId, string? avatar)
    {
        AvatarUrls.Discord(discordId, avatar).Should().BeNull();
    }
}
