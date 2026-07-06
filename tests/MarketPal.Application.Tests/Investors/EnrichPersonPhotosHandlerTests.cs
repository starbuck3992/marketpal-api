using FluentAssertions;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Commands.EnrichPersonPhotos;
using MarketPal.Domain.Investors;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace MarketPal.Application.Tests.Investors;

public class EnrichPersonPhotosHandlerTests
{
    private readonly Mock<IPersonRepository> _personRepo = new();
    private readonly Mock<IWikipediaClient> _wikipedia = new();

    private EnrichPersonPhotosHandler CreateHandler() =>
        new(_personRepo.Object, _wikipedia.Object, NullLogger<EnrichPersonPhotosHandler>.Instance);

    private static Person CreatePerson(string slug, string name, string? photoUrl = null) => new()
    {
        Slug = slug,
        Name = name,
        PhotoUrl = photoUrl,
    };

    [Fact]
    public async Task FillsMissingPhotos_SkipsExisting_ReportsNoMatch()
    {
        var buffett = CreatePerson("warren-buffett", "Warren Buffett");
        var ackman = CreatePerson("bill-ackman", "Bill Ackman", photoUrl: "https://existing.png");
        var obscure = CreatePerson("mark-hillman", "Mark Hillman");

        _personRepo
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([buffett, ackman, obscure]);
        _wikipedia
            .Setup(w => w.GetLeadImageAsync("Warren Buffett", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WikipediaImage(
                "https://upload.wikimedia.org/buffett.jpg",
                "https://en.wikipedia.org/wiki/Warren_Buffett",
                "Warren Buffett"));
        _wikipedia
            .Setup(w => w.GetLeadImageAsync("Mark Hillman", It.IsAny<CancellationToken>()))
            .ReturnsAsync((WikipediaImage?)null); // no article / ambiguous

        var result = await CreateHandler().Handle(new EnrichPersonPhotosCommand(), CancellationToken.None);

        result.Scanned.Should().Be(3);
        result.Updated.Should().Be(1);
        result.Skipped.Should().Be(1);
        result.NoMatchSlugs.Should().Equal("mark-hillman");

        buffett.PhotoUrl.Should().Be("https://upload.wikimedia.org/buffett.jpg");
        buffett.PhotoAttribution.Should().Be("Wikipedia: https://en.wikipedia.org/wiki/Warren_Buffett");
        ackman.PhotoUrl.Should().Be("https://existing.png"); // untouched
        obscure.PhotoUrl.Should().BeNull();

        // Ackman must not even be looked up without force.
        _wikipedia.Verify(w => w.GetLeadImageAsync("Bill Ackman", It.IsAny<CancellationToken>()), Times.Never);
        _personRepo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Force_RefreshesExistingPhotos()
    {
        var ackman = CreatePerson("bill-ackman", "Bill Ackman", photoUrl: "https://old.png");
        _personRepo
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([ackman]);
        _wikipedia
            .Setup(w => w.GetLeadImageAsync("Bill Ackman", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WikipediaImage(
                "https://upload.wikimedia.org/ackman.jpg",
                "https://en.wikipedia.org/wiki/Bill_Ackman",
                "Bill Ackman"));

        var result = await CreateHandler().Handle(new EnrichPersonPhotosCommand(Force: true), CancellationToken.None);

        result.Updated.Should().Be(1);
        ackman.PhotoUrl.Should().Be("https://upload.wikimedia.org/ackman.jpg");
    }

    [Fact]
    public async Task Force_ClearsPhotoThatNoLongerValidates()
    {
        // An earlier wrong-person match must be wiped when the (now stricter)
        // lookup finds no valid article.
        var person = CreatePerson("john-burbank", "John Burbank", photoUrl: "https://wrong-politician.jpg");
        _personRepo
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([person]);
        _wikipedia
            .Setup(w => w.GetLeadImageAsync("John Burbank", It.IsAny<CancellationToken>()))
            .ReturnsAsync((WikipediaImage?)null);

        var result = await CreateHandler().Handle(new EnrichPersonPhotosCommand(Force: true), CancellationToken.None);

        person.PhotoUrl.Should().BeNull();
        person.PhotoAttribution.Should().BeNull();
        result.NoMatchSlugs.Should().Equal("john-burbank");
        _personRepo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task NothingToUpdate_DoesNotSave()
    {
        _personRepo
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([CreatePerson("bill-ackman", "Bill Ackman", photoUrl: "https://existing.png")]);

        var result = await CreateHandler().Handle(new EnrichPersonPhotosCommand(), CancellationToken.None);

        result.Updated.Should().Be(0);
        _personRepo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
