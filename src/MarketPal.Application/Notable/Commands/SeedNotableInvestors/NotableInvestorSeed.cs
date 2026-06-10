namespace MarketPal.Application.Notable.Commands.SeedNotableInvestors;

internal record NotableInvestorSeedRecord(
    string Cik,
    string Slug,
    string Name,
    string FundName,
    string Style,
    string? StyleLabel,
    string? Bio,
    string? BioCs,
    string? AvatarColor
);

internal static class NotableInvestorSeed
{
    public static readonly IReadOnlyList<NotableInvestorSeedRecord> Records =
    [
        new(
            Cik: "0001067983",
            Slug: "warren-buffett",
            Name: "Warren Buffett",
            FundName: "Berkshire Hathaway",
            Style: "value",
            StyleLabel: "Value compounder",
            Bio: "Chairman and CEO of Berkshire Hathaway. Long-term value investor known for concentrated bets on durable competitive advantages and a multi-decade compounding track record.",
            BioCs: "Předseda a CEO Berkshire Hathaway. Dlouhodobý hodnotový investor známý koncentrovanými sázkami na trvalé konkurenční výhody a desetiletími úspěšného zhodnocování kapitálu.",
            AvatarColor: "#1f6feb"
        ),
        new(
            Cik: "0001336528",
            Slug: "bill-ackman",
            Name: "Bill Ackman",
            FundName: "Pershing Square Capital Management",
            Style: "activist",
            StyleLabel: "Activist concentration",
            Bio: "Founder of Pershing Square. Runs a highly concentrated activist portfolio with public campaigns for governance and capital allocation changes.",
            BioCs: "Zakladatel Pershing Square. Spravuje vysoce koncentrované aktivistické portfolio s veřejnými kampaněmi za změny správy a alokace kapitálu.",
            AvatarColor: "#7c3aed"
        ),
        new(
            Cik: "0001649339",
            Slug: "michael-burry",
            Name: "Michael Burry",
            FundName: "Scion Asset Management",
            Style: "value",
            StyleLabel: "Contrarian deep value",
            Bio: "Founder of Scion Asset Management. Best known for shorting the 2008 housing market; runs a concentrated contrarian book with frequent macro hedges.",
            BioCs: "Zakladatel Scion Asset Management. Nejznámější díky shortu trhu s nemovitostmi v roce 2008; spravuje koncentrované kontrariánské portfolio s častými makro zajištěními.",
            AvatarColor: "#e3613a"
        ),
        new(
            Cik: "0001173334",
            Slug: "mohnish-pabrai",
            Name: "Mohnish Pabrai",
            FundName: "Pabrai Investment Funds",
            Style: "value",
            StyleLabel: "Heads-I-win value",
            Bio: "Founder of Pabrai Investment Funds. Disciple of Buffett and Munger; runs a deeply concentrated low-risk, high-uncertainty value portfolio.",
            BioCs: "Zakladatel Pabrai Investment Funds. Žák Buffetta a Mungera; spravuje hluboce koncentrované portfolio s nízkým rizikem a vysokou neurčitostí.",
            AvatarColor: "#0e7490"
        ),
        new(
            Cik: "0001061768",
            Slug: "seth-klarman",
            Name: "Seth Klarman",
            FundName: "The Baupost Group",
            Style: "value",
            StyleLabel: "Margin-of-safety value",
            Bio: "President of Baupost Group. Author of \"Margin of Safety\" — deep-value investing across distressed credit and special situations, willing to hold large cash positions.",
            BioCs: "Prezident Baupost Group. Autor knihy \"Margin of Safety\" — hluboké hodnotové investování v distressed dluhu a special situations, ochota držet velké hotovostní pozice.",
            AvatarColor: "#15803d"
        ),
        new(
            Cik: "0001079114",
            Slug: "david-einhorn",
            Name: "David Einhorn",
            FundName: "Greenlight Capital",
            Style: "value",
            StyleLabel: "Long/short value",
            Bio: "President of Greenlight Capital. Long/short value investor known for forensic short theses and a public history of calling out accounting irregularities.",
            BioCs: "Prezident Greenlight Capital. Long/short hodnotový investor známý forenzními short tezemi a veřejnou historií odhalování účetních nesrovnalostí.",
            AvatarColor: "#0891b2"
        ),
        new(
            Cik: "0001656456",
            Slug: "david-tepper",
            Name: "David Tepper",
            FundName: "Appaloosa LP",
            Style: "macro",
            StyleLabel: "Distressed & macro",
            Bio: "Founder of Appaloosa Management. Macro-driven investor with deep distressed-debt expertise; concentrated, opportunistic positioning across cycles.",
            BioCs: "Zakladatel Appaloosa Management. Makroekonomicky orientovaný investor s hlubokou expertízou v distressed dluhu; koncentrované, oportunistické pozicování napříč cykly.",
            AvatarColor: "#d97706"
        ),
        new(
            Cik: "0001412093",
            Slug: "carl-icahn",
            Name: "Carl Icahn",
            FundName: "Icahn Capital",
            Style: "activist",
            StyleLabel: "Corporate raider",
            Bio: "Founder of Icahn Enterprises. One of the original corporate raiders; large activist positions with frequent public campaigns for breakups, buybacks, and board change.",
            BioCs: "Zakladatel Icahn Enterprises. Jeden z původních corporate raiderů; velké aktivistické pozice s častými veřejnými kampaněmi za rozdělení, buybacky a změny ve vedení.",
            AvatarColor: "#be123c"
        ),
        new(
            Cik: "0001040273",
            Slug: "daniel-loeb",
            Name: "Daniel Loeb",
            FundName: "Third Point",
            Style: "activist",
            StyleLabel: "Event-driven activist",
            Bio: "Founder and CEO of Third Point. Event-driven activist known for sharp public letters and a multi-strategy approach across equities, credit, and special situations.",
            BioCs: "Zakladatel a CEO Third Point. Event-driven aktivista známý ostrými veřejnými dopisy a multi-strategy přístupem napříč akciemi, dluhem a special situations.",
            AvatarColor: "#a21caf"
        ),
        new(
            Cik: "0001167483",
            Slug: "chase-coleman",
            Name: "Chase Coleman",
            FundName: "Tiger Global Management",
            Style: "growth",
            StyleLabel: "Public & private growth",
            Bio: "Founder of Tiger Global. Tiger Cub running a public/private growth strategy with heavy exposure to internet, software, and consumer disruptors.",
            BioCs: "Zakladatel Tiger Global. Tiger Cub spravující veřejně-soukromou growth strategii s těžkou expozicí v internetových, softwarových a spotřebitelských disruptorech.",
            AvatarColor: "#16a34a"
        ),
        new(
            Cik: "0001536411",
            Slug: "stanley-druckenmiller",
            Name: "Stanley Druckenmiller",
            FundName: "Duquesne Family Office",
            Style: "macro",
            StyleLabel: "Top-down macro",
            Bio: "Former Soros CIO, now manages personal capital via Duquesne Family Office. Top-down macro investor with a long record of asymmetric currency and rate bets.",
            BioCs: "Bývalý CIO Sorosova fondu, nyní spravuje vlastní kapitál přes Duquesne Family Office. Top-down makro investor s dlouhou historií asymetrických sázek na měny a sazby.",
            AvatarColor: "#ca8a04"
        ),
        new(
            Cik: "0001029160",
            Slug: "george-soros",
            Name: "George Soros",
            FundName: "Soros Fund Management",
            Style: "macro",
            StyleLabel: "Reflexive macro",
            Bio: "Founder of Soros Fund Management. Architect of the \"reflexivity\" framework and famous for breaking the Bank of England in 1992; macro and political-economy driven.",
            BioCs: "Zakladatel Soros Fund Management. Architekt teorie \"reflexivity\" a slavný díky shortu britské libry v roce 1992; makro a politicko-ekonomicky orientovaný.",
            AvatarColor: "#b91c1c"
        ),
        new(
            Cik: "0001350694",
            Slug: "ray-dalio",
            Name: "Ray Dalio",
            FundName: "Bridgewater Associates",
            Style: "macro",
            StyleLabel: "Risk-parity macro",
            Bio: "Founder of Bridgewater Associates. Author of \"Principles\"; systematic global macro and architect of the All Weather / risk-parity approach.",
            BioCs: "Zakladatel Bridgewater Associates. Autor knihy \"Principy\"; systematický globální makro investor a architekt přístupu All Weather / risk-parity.",
            AvatarColor: "#ea580c"
        ),
        new(
            Cik: "0001096343",
            Slug: "tom-gayner",
            Name: "Tom Gayner",
            FundName: "Markel Group",
            Style: "value",
            StyleLabel: "Insurance-float compounder",
            Bio: "Co-CEO of Markel Group. Long-term value investor deploying insurance float across high-quality public equities — often described as a \"baby Berkshire.\"",
            BioCs: "Spolu-CEO Markel Group. Dlouhodobý hodnotový investor alokující pojistný float do kvalitních veřejných akcií — často nazýváno \"baby Berkshire.\"",
            AvatarColor: "#047857"
        ),
        new(
            Cik: "0001103804",
            Slug: "ole-andreas-halvorsen",
            Name: "O. Andreas Halvorsen",
            FundName: "Viking Global Investors",
            Style: "growth",
            StyleLabel: "Quality growth",
            Bio: "Co-founder and CEO of Viking Global. Tiger Cub running a long/short global equity strategy focused on high-quality compounders.",
            BioCs: "Spoluzakladatel a CEO Viking Global. Tiger Cub spravující long/short globální akciovou strategii zaměřenou na kvalitní compoundery.",
            AvatarColor: "#2563eb"
        ),
        new(
            Cik: "0001541617",
            Slug: "brad-gerstner",
            Name: "Brad Gerstner",
            FundName: "Altimeter Capital",
            Style: "growth",
            StyleLabel: "Tech-growth concentration",
            Bio: "Founder and CEO of Altimeter Capital. Long-term technology growth investor; concentrated public/private book and frequent public commentary on big-tech strategy.",
            BioCs: "Zakladatel a CEO Altimeter Capital. Dlouhodobý technologický růstový investor; koncentrované veřejně-soukromé portfolio a častý veřejný komentář k strategii big tech.",
            AvatarColor: "#c026d3"
        ),
        new(
            Cik: "0001112520",
            Slug: "chuck-akre",
            Name: "Chuck Akre",
            FundName: "Akre Capital Management",
            Style: "value",
            StyleLabel: "Three-legged stool",
            Bio: "Founder of Akre Capital. Quality-compounder investor; popularized the \"three-legged stool\" framework (great business, great management, great reinvestment opportunity).",
            BioCs: "Zakladatel Akre Capital. Investor do kvalitních compounderů; zpopularizoval framework \"three-legged stool\" (skvělý byznys, skvělé vedení, skvělá příležitost k reinvestici).",
            AvatarColor: "#0d9488"
        ),
        new(
            Cik: "0001510387",
            Slug: "joel-greenblatt",
            Name: "Joel Greenblatt",
            FundName: "Gotham Asset Management",
            Style: "quant",
            StyleLabel: "Magic-formula quant",
            Bio: "Co-CIO of Gotham Asset Management. Author of \"The Little Book That Beats the Market\"; systematic value investing combining earnings yield and return on capital.",
            BioCs: "Spolu-CIO Gotham Asset Management. Autor knihy \"The Little Book That Beats the Market\"; systematické hodnotové investování kombinující earnings yield a return on capital.",
            AvatarColor: "#1e40af"
        ),
        new(
            Cik: "0001407382",
            Slug: "bill-miller",
            Name: "Bill Miller",
            FundName: "Miller Value Partners",
            Style: "value",
            StyleLabel: "Eclectic value",
            Bio: "Chairman of Miller Value Partners. Beat the S&P 500 for 15 consecutive years at Legg Mason; eclectic value approach with significant tech and crypto exposure.",
            BioCs: "Předseda Miller Value Partners. Porazil S&P 500 patnáct let v řadě v Legg Mason; eklektický hodnotový přístup s významnou expozicí v technologiích a kryptu.",
            AvatarColor: "#b45309"
        ),
        new(
            Cik: "0001697748",
            Slug: "cathie-wood",
            Name: "Cathie Wood",
            FundName: "ARK Invest",
            Style: "growth",
            StyleLabel: "Disruptive innovation",
            Bio: "Founder and CEO of ARK Invest. Thematic growth investor concentrated on disruptive innovation: AI, genomics, fintech, autonomous mobility, and digital assets.",
            BioCs: "Zakladatelka a CEO ARK Invest. Tematická růstová investorka zaměřená na disruptivní inovace: AI, genomika, fintech, autonomní mobilita a digitální aktiva.",
            AvatarColor: "#6366f1"
        ),
        new(
            Cik: "0001048445",
            Slug: "paul-singer",
            Name: "Paul Singer",
            FundName: "Elliott Investment Management",
            Style: "activist",
            StyleLabel: "Hard-edged activist",
            Bio: "Founder and co-CEO of Elliott. Multi-strategy activist with deep distressed-debt and sovereign-restructuring experience; known for relentless campaigns.",
            BioCs: "Zakladatel a spolu-CEO Elliott. Multi-strategy aktivista s hlubokou expertízou v distressed dluhu a restrukturalizaci suverénního dluhu; známý vytrvalými kampaněmi.",
            AvatarColor: "#db2777"
        ),
        new(
            Cik: "0001603466",
            Slug: "steve-cohen",
            Name: "Steve Cohen",
            FundName: "Point72 Asset Management",
            Style: "quant",
            StyleLabel: "Multi-PM platform",
            Bio: "Founder of Point72 (formerly SAC Capital). Runs a multi-manager platform combining fundamental, quantitative, and systematic equity strategies.",
            BioCs: "Zakladatel Point72 (dříve SAC Capital). Spravuje multi-manager platformu kombinující fundamentální, kvantitativní a systematické akciové strategie.",
            AvatarColor: "#4338ca"
        ),
        new(
            Cik: "0001423053",
            Slug: "ken-griffin",
            Name: "Ken Griffin",
            FundName: "Citadel Advisors",
            Style: "quant",
            StyleLabel: "Multi-strategy quant",
            Bio: "Founder and CEO of Citadel. One of the largest multi-strategy hedge funds globally; quantitative equities, fixed income, commodities, and credit.",
            BioCs: "Zakladatel a CEO Citadel. Jeden z největších multi-strategy hedge fondů na světě; kvantitativní akcie, fixed income, komodity a kreditní strategie.",
            AvatarColor: "#5b21b6"
        ),
        new(
            Cik: "0001037389",
            Slug: "jim-simons",
            Name: "Jim Simons",
            FundName: "Renaissance Technologies",
            Style: "quant",
            StyleLabel: "Systematic quant",
            Bio: "Founder of Renaissance Technologies. Mathematician who pioneered fully systematic, signal-driven quantitative investing — Medallion is among the most successful funds ever.",
            BioCs: "Zakladatel Renaissance Technologies. Matematik, který odstartoval plně systematické, signálem řízené kvantitativní investování — fond Medallion patří k nejúspěšnějším v historii.",
            AvatarColor: "#312e81"
        ),
        new(
            Cik: "0001009207",
            Slug: "david-shaw",
            Name: "David Shaw",
            FundName: "D.E. Shaw",
            Style: "quant",
            StyleLabel: "Computational quant",
            Bio: "Founder of D.E. Shaw. Computer scientist who built one of the earliest computational quant funds; multi-strategy across equities, credit, and statistical arbitrage.",
            BioCs: "Zakladatel D.E. Shaw. Počítačový vědec, který vybudoval jeden z prvních výpočetních kvantových fondů; multi-strategy napříč akciemi, kreditem a statistickou arbitráží.",
            AvatarColor: "#831843"
        ),
        new(
            Cik: "0001179392",
            Slug: "two-sigma",
            Name: "Two Sigma",
            FundName: "Two Sigma Investments",
            Style: "quant",
            StyleLabel: "Data-driven quant",
            Bio: "Founded by John Overdeck and David Siegel. Data-driven quant manager combining machine learning, distributed computing, and large alternative datasets.",
            BioCs: "Založeno Johnem Overdeckem a Davidem Siegelem. Datově orientovaný kvantový manažer kombinující machine learning, distribuované výpočty a velké alternativní datasety.",
            AvatarColor: "#1e3a8a"
        ),
        new(
            Cik: "0001035674",
            Slug: "john-paulson",
            Name: "John Paulson",
            FundName: "Paulson & Co",
            Style: "activist",
            StyleLabel: "Event-driven",
            Bio: "Founder of Paulson & Co. Made one of the most profitable trades in history shorting subprime mortgages in 2007; event-driven and merger-arbitrage strategies.",
            BioCs: "Zakladatel Paulson & Co. Provedl jednu z nejziskovějších transakcí v historii — short subprime hypoték v roce 2007; event-driven a merger-arbitrage strategie.",
            AvatarColor: "#9f1239"
        ),
        new(
            Cik: "0000915191",
            Slug: "prem-watsa",
            Name: "Prem Watsa",
            FundName: "Fairfax Financial Holdings",
            Style: "value",
            StyleLabel: "Insurance-float value",
            Bio: "Founder and CEO of Fairfax Financial. Canadian value investor often called the \"Buffett of the North\"; insurance float deployed across deep value and emerging markets.",
            BioCs: "Zakladatel a CEO Fairfax Financial. Kanadský hodnotový investor často přezdívaný \"Buffett severu\"; pojistný float alokovaný do hluboké hodnoty a rozvíjejících se trhů.",
            AvatarColor: "#166534"
        ),
        new(
            Cik: "0000807985",
            Slug: "mason-hawkins",
            Name: "Mason Hawkins",
            FundName: "Southeastern Asset Management",
            Style: "value",
            StyleLabel: "Concentrated value",
            Bio: "Founder of Southeastern Asset Management. Long-term, concentrated value investor with a disciplined intrinsic-value framework and long holding periods.",
            BioCs: "Zakladatel Southeastern Asset Management. Dlouhodobý, koncentrovaný hodnotový investor s disciplinovaným frameworkem vnitřní hodnoty a dlouhými dobami držení.",
            AvatarColor: "#14532d"
        ),
        new(
            Cik: "0000883965",
            Slug: "wallace-weitz",
            Name: "Wallace Weitz",
            FundName: "Weitz Investment Management",
            Style: "value",
            StyleLabel: "Owner-mindset value",
            Bio: "Founder of Weitz Investment Management. Value investor in the Graham-and-Dodd tradition; owner-mindset approach with focus on free cash flow and management quality.",
            BioCs: "Zakladatel Weitz Investment Management. Hodnotový investor v tradici Grahama a Dodda; přístup vlastníka se zaměřením na free cash flow a kvalitu vedení.",
            AvatarColor: "#064e3b"
        )
    ];
}
