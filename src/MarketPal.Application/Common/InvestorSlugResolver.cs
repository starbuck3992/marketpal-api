using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Investors;

namespace MarketPal.Application.Common;

public class InvestorSlugResolver(
    IPersonRepository personRepo,
    IFilerRepository filerRepo)
{
    public async Task<InvestorContext?> ResolveAsync(string slug, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(slug)) return null;

        var person = await personRepo.GetBySlugWithPrimaryFilerAsync(slug, ct);
        if (person is not null && person.PrimaryFiler is not null)
        {
            var others = (await personRepo.GetByPrimaryFilerIdAsync(person.PrimaryFiler.Id, ct))
                .Where(p => p.Id != person.Id)
                .ToList();

            return new InvestorContext(
                Kind: "person",
                Filer: person.PrimaryFiler,
                PrimaryPerson: person,
                OtherPersons: others);
        }

        var filer = await filerRepo.GetBySlugWithPerformanceAsync(slug, ct);
        if (filer is null) return null;

        var persons = await personRepo.GetByPrimaryFilerIdAsync(filer.Id, ct);

        return new InvestorContext(
            Kind: "filer",
            Filer: filer,
            PrimaryPerson: null,
            OtherPersons: persons);
    }
}

public record InvestorContext(
    string Kind,
    Filer Filer,
    Person? PrimaryPerson,
    List<Person> OtherPersons);
