namespace MarketPal.Application.Investors.Commands.SeedFeaturedPersons.Seed;

internal record FeaturedPersonSeedRecord(
    string Slug,
    string Name,
    string PrimaryFilerCik,
    string? Role,
    string? Style,
    string? StyleLabel,
    string? Bio,
    string? BioCs,
    // Optional manual portrait override. Null = leave whatever the Wikipedia
    // enricher filled (the seed never clears an enriched photo).
    string? PhotoUrl = null,
    string? PhotoAttribution = null
);

internal static class FeaturedPersonSeed
{
    // The subset of curated persons currently shown as featured (Filer.IsFeatured=true).
    // Everyone else in Records stays fully defined and their synced 13F data is kept — they
    // are only un-featured. Re-featuring is just adding a slug here; nothing is ever deleted,
    // so an un-featured investor can be re-featured and re-synced at any time.
    public static readonly HashSet<string> ActiveFeaturedSlugs =
    [
        "ray-dalio", "bill-ackman", "howard-marks", "ken-griffin", "warren-buffett",
        "alexander-sacerdote", "leopold-aschenbrenner", "jpmorgan-am", "capital-research", "jeff-yass",
    ];

    public static readonly IReadOnlyList<FeaturedPersonSeedRecord> Records =
    [
        new(
            Slug: "warren-buffett",
            Name: "Warren Buffett",
            PrimaryFilerCik: "0001067983",
            Role: null,
            Style: "value",
            StyleLabel: "Value compounder",
            Bio: "Chairman and CEO of Berkshire Hathaway. Long-term value investor known for concentrated bets on durable competitive advantages and a multi-decade compounding track record.",
            BioCs: "Předseda a CEO Berkshire Hathaway. Dlouhodobý hodnotový investor známý koncentrovanými sázkami na trvalé konkurenční výhody a desetiletími úspěšného zhodnocování kapitálu."
        ),
        new(
            Slug: "bill-ackman",
            Name: "Bill Ackman",
            PrimaryFilerCik: "0001336528",
            Role: null,
            Style: "activist",
            StyleLabel: "Activist concentration",
            Bio: "Founder of Pershing Square. Runs a highly concentrated activist portfolio with public campaigns for governance and capital allocation changes.",
            BioCs: "Zakladatel Pershing Square. Spravuje vysoce koncentrované aktivistické portfolio s veřejnými kampaněmi za změny správy a alokace kapitálu."
        ),
        new(
            Slug: "michael-burry",
            Name: "Michael Burry",
            PrimaryFilerCik: "0001649339",
            Role: null,
            Style: "value",
            StyleLabel: "Contrarian deep value",
            Bio: "Founder of Scion Asset Management. Best known for shorting the 2008 housing market; runs a concentrated contrarian book with frequent macro hedges.",
            BioCs: "Zakladatel Scion Asset Management. Nejznámější díky shortu trhu s nemovitostmi v roce 2008; spravuje koncentrované kontrariánské portfolio s častými makro zajištěními."
        ),
        new(
            Slug: "mohnish-pabrai",
            Name: "Mohnish Pabrai",
            // Dalal Street, LLC — his firm's active filer. The personal CIK
            // 0001173334 stopped filing 13Fs in 2012.
            PrimaryFilerCik: "0001549575",
            Role: null,
            Style: "value",
            StyleLabel: "Heads-I-win value",
            Bio: "Founder of Pabrai Investment Funds. Disciple of Buffett and Munger; runs a deeply concentrated low-risk, high-uncertainty value portfolio.",
            BioCs: "Zakladatel Pabrai Investment Funds. Žák Buffetta a Mungera; spravuje hluboce koncentrované portfolio s nízkým rizikem a vysokou neurčitostí."
        ),
        new(
            Slug: "seth-klarman",
            Name: "Seth Klarman",
            PrimaryFilerCik: "0001061768",
            Role: null,
            Style: "value",
            StyleLabel: "Margin-of-safety value",
            Bio: "President of Baupost Group. Author of \"Margin of Safety\" — deep-value investing across distressed credit and special situations, willing to hold large cash positions.",
            BioCs: "Prezident Baupost Group. Autor knihy \"Margin of Safety\" — hluboké hodnotové investování v distressed dluhu a special situations, ochota držet velké hotovostní pozice."
        ),
        new(
            Slug: "david-einhorn",
            Name: "David Einhorn",
            PrimaryFilerCik: "0001079114",
            Role: null,
            Style: "value",
            StyleLabel: "Long/short value",
            Bio: "President of Greenlight Capital. Long/short value investor known for forensic short theses and a public history of calling out accounting irregularities.",
            BioCs: "Prezident Greenlight Capital. Long/short hodnotový investor známý forenzními short tezemi a veřejnou historií odhalování účetních nesrovnalostí."
        ),
        new(
            Slug: "david-tepper",
            Name: "David Tepper",
            PrimaryFilerCik: "0001656456",
            Role: null,
            Style: "macro",
            StyleLabel: "Distressed & macro",
            Bio: "Founder of Appaloosa Management. Macro-driven investor with deep distressed-debt expertise; concentrated, opportunistic positioning across cycles.",
            BioCs: "Zakladatel Appaloosa Management. Makroekonomicky orientovaný investor s hlubokou expertízou v distressed dluhu; koncentrované, oportunistické pozicování napříč cykly."
        ),
        new(
            Slug: "carl-icahn",
            Name: "Carl Icahn",
            PrimaryFilerCik: "0001412093",
            Role: null,
            Style: "activist",
            StyleLabel: "Corporate raider",
            Bio: "Founder of Icahn Enterprises. One of the original corporate raiders; large activist positions with frequent public campaigns for breakups, buybacks, and board change.",
            BioCs: "Zakladatel Icahn Enterprises. Jeden z původních corporate raiderů; velké aktivistické pozice s častými veřejnými kampaněmi za rozdělení, buybacky a změny ve vedení."
        ),
        new(
            Slug: "daniel-loeb",
            Name: "Daniel Loeb",
            PrimaryFilerCik: "0001040273",
            Role: null,
            Style: "activist",
            StyleLabel: "Event-driven activist",
            Bio: "Founder and CEO of Third Point. Event-driven activist known for sharp public letters and a multi-strategy approach across equities, credit, and special situations.",
            BioCs: "Zakladatel a CEO Third Point. Event-driven aktivista známý ostrými veřejnými dopisy a multi-strategy přístupem napříč akciemi, dluhem a special situations."
        ),
        new(
            Slug: "chase-coleman",
            Name: "Chase Coleman",
            PrimaryFilerCik: "0001167483",
            Role: null,
            Style: "growth",
            StyleLabel: "Public & private growth",
            Bio: "Founder of Tiger Global. Tiger Cub running a public/private growth strategy with heavy exposure to internet, software, and consumer disruptors.",
            BioCs: "Zakladatel Tiger Global. Tiger Cub spravující veřejně-soukromou growth strategii s těžkou expozicí v internetových, softwarových a spotřebitelských disruptorech."
        ),
        new(
            Slug: "stanley-druckenmiller",
            Name: "Stanley Druckenmiller",
            PrimaryFilerCik: "0001536411",
            Role: null,
            Style: "macro",
            StyleLabel: "Top-down macro",
            Bio: "Former Soros CIO, now manages personal capital via Duquesne Family Office. Top-down macro investor with a long record of asymmetric currency and rate bets.",
            BioCs: "Bývalý CIO Sorosova fondu, nyní spravuje vlastní kapitál přes Duquesne Family Office. Top-down makro investor s dlouhou historií asymetrických sázek na měny a sazby."
        ),
        new(
            Slug: "george-soros",
            Name: "George Soros",
            PrimaryFilerCik: "0001029160",
            Role: null,
            Style: "macro",
            StyleLabel: "Reflexive macro",
            Bio: "Founder of Soros Fund Management. Architect of the \"reflexivity\" framework and famous for breaking the Bank of England in 1992; macro and political-economy driven.",
            BioCs: "Zakladatel Soros Fund Management. Architekt teorie \"reflexivity\" a slavný díky shortu britské libry v roce 1992; makro a politicko-ekonomicky orientovaný."
        ),
        new(
            Slug: "ray-dalio",
            Name: "Ray Dalio",
            PrimaryFilerCik: "0001350694",
            Role: null,
            Style: "macro",
            StyleLabel: "Risk-parity macro",
            Bio: "Founder of Bridgewater Associates. Author of \"Principles\"; systematic global macro and architect of the All Weather / risk-parity approach.",
            BioCs: "Zakladatel Bridgewater Associates. Autor knihy \"Principy\"; systematický globální makro investor a architekt přístupu All Weather / risk-parity."
        ),
        new(
            Slug: "tom-gayner",
            Name: "Tom Gayner",
            PrimaryFilerCik: "0001096343",
            Role: null,
            Style: "value",
            StyleLabel: "Insurance-float compounder",
            Bio: "Co-CEO of Markel Group. Long-term value investor deploying insurance float across high-quality public equities — often described as a \"baby Berkshire.\"",
            BioCs: "Spolu-CEO Markel Group. Dlouhodobý hodnotový investor alokující pojistný float do kvalitních veřejných akcií — často nazýváno \"baby Berkshire.\""
        ),
        new(
            Slug: "ole-andreas-halvorsen",
            Name: "O. Andreas Halvorsen",
            PrimaryFilerCik: "0001103804",
            Role: null,
            Style: "growth",
            StyleLabel: "Quality growth",
            Bio: "Co-founder and CEO of Viking Global. Tiger Cub running a long/short global equity strategy focused on high-quality compounders.",
            BioCs: "Spoluzakladatel a CEO Viking Global. Tiger Cub spravující long/short globální akciovou strategii zaměřenou na kvalitní compoundery."
        ),
        new(
            Slug: "brad-gerstner",
            Name: "Brad Gerstner",
            PrimaryFilerCik: "0001541617",
            Role: null,
            Style: "growth",
            StyleLabel: "Tech-growth concentration",
            Bio: "Founder and CEO of Altimeter Capital. Long-term technology growth investor; concentrated public/private book and frequent public commentary on big-tech strategy.",
            BioCs: "Zakladatel a CEO Altimeter Capital. Dlouhodobý technologický růstový investor; koncentrované veřejně-soukromé portfolio a častý veřejný komentář k strategii big tech."
        ),
        new(
            Slug: "chuck-akre",
            Name: "Chuck Akre",
            PrimaryFilerCik: "0001112520",
            Role: null,
            Style: "value",
            StyleLabel: "Three-legged stool",
            Bio: "Founder of Akre Capital. Quality-compounder investor; popularized the \"three-legged stool\" framework (great business, great management, great reinvestment opportunity).",
            BioCs: "Zakladatel Akre Capital. Investor do kvalitních compounderů; zpopularizoval framework \"three-legged stool\" (skvělý byznys, skvělé vedení, skvělá příležitost k reinvestici)."
        ),
        new(
            Slug: "joel-greenblatt",
            Name: "Joel Greenblatt",
            PrimaryFilerCik: "0001510387",
            Role: null,
            Style: "quant",
            StyleLabel: "Magic-formula quant",
            Bio: "Co-CIO of Gotham Asset Management. Author of \"The Little Book That Beats the Market\"; systematic value investing combining earnings yield and return on capital.",
            BioCs: "Spolu-CIO Gotham Asset Management. Autor knihy \"The Little Book That Beats the Market\"; systematické hodnotové investování kombinující earnings yield a return on capital."
        ),
        new(
            Slug: "bill-miller",
            Name: "Bill Miller",
            PrimaryFilerCik: "0001407382",
            Role: null,
            Style: "value",
            StyleLabel: "Eclectic value",
            Bio: "Chairman of Miller Value Partners. Beat the S&P 500 for 15 consecutive years at Legg Mason; eclectic value approach with significant tech and crypto exposure.",
            BioCs: "Předseda Miller Value Partners. Porazil S&P 500 patnáct let v řadě v Legg Mason; eklektický hodnotový přístup s významnou expozicí v technologiích a kryptu."
        ),
        new(
            Slug: "cathie-wood",
            Name: "Cathie Wood",
            PrimaryFilerCik: "0001697748",
            Role: null,
            Style: "growth",
            StyleLabel: "Disruptive innovation",
            Bio: "Founder and CEO of ARK Invest. Thematic growth investor concentrated on disruptive innovation: AI, genomics, fintech, autonomous mobility, and digital assets.",
            BioCs: "Zakladatelka a CEO ARK Invest. Tematická růstová investorka zaměřená na disruptivní inovace: AI, genomika, fintech, autonomní mobilita a digitální aktiva."
        ),
        new(
            Slug: "paul-singer",
            Name: "Paul Singer",
            PrimaryFilerCik: "0001048445",
            Role: null,
            Style: "activist",
            StyleLabel: "Hard-edged activist",
            Bio: "Founder and co-CEO of Elliott. Multi-strategy activist with deep distressed-debt and sovereign-restructuring experience; known for relentless campaigns.",
            BioCs: "Zakladatel a spolu-CEO Elliott. Multi-strategy aktivista s hlubokou expertízou v distressed dluhu a restrukturalizaci suverénního dluhu; známý vytrvalými kampaněmi."
        ),
        new(
            Slug: "steve-cohen",
            Name: "Steve Cohen",
            PrimaryFilerCik: "0001603466",
            Role: null,
            Style: "quant",
            StyleLabel: "Multi-PM platform",
            Bio: "Founder of Point72 (formerly SAC Capital). Runs a multi-manager platform combining fundamental, quantitative, and systematic equity strategies.",
            BioCs: "Zakladatel Point72 (dříve SAC Capital). Spravuje multi-manager platformu kombinující fundamentální, kvantitativní a systematické akciové strategie."
        ),
        new(
            Slug: "ken-griffin",
            Name: "Ken Griffin",
            PrimaryFilerCik: "0001423053",
            Role: null,
            Style: "quant",
            StyleLabel: "Multi-strategy quant",
            Bio: "Founder and CEO of Citadel. One of the largest multi-strategy hedge funds globally; quantitative equities, fixed income, commodities, and credit.",
            BioCs: "Zakladatel a CEO Citadel. Jeden z největších multi-strategy hedge fondů na světě; kvantitativní akcie, fixed income, komodity a kreditní strategie."
        ),
        new(
            // Institution entry (Jim Simons died in 2024; the firm keeps filing).
            Slug: "renaissance-technologies",
            Name: "Renaissance Technologies",
            PrimaryFilerCik: "0001037389",
            Role: null,
            Style: "quant",
            StyleLabel: "Systematic quant",
            Bio: "Quantitative manager founded by mathematician Jim Simons (1938–2024). Pioneered fully systematic, signal-driven investing — its Medallion fund is among the most successful ever.",
            BioCs: "Kvantitativní správce založený matematikem Jimem Simonsem (1938–2024). Průkopník plně systematického, signálem řízeného investování — fond Medallion patří k nejúspěšnějším v historii."
        ),
        new(
            Slug: "david-shaw",
            Name: "David Shaw",
            PrimaryFilerCik: "0001009207",
            Role: null,
            Style: "quant",
            StyleLabel: "Computational quant",
            Bio: "Founder of D.E. Shaw. Computer scientist who built one of the earliest computational quant funds; multi-strategy across equities, credit, and statistical arbitrage.",
            BioCs: "Zakladatel D.E. Shaw. Počítačový vědec, který vybudoval jeden z prvních výpočetních kvantových fondů; multi-strategy napříč akciemi, kreditem a statistickou arbitráží."
        ),
        new(
            Slug: "two-sigma",
            Name: "Two Sigma",
            PrimaryFilerCik: "0001179392",
            Role: null,
            Style: "quant",
            StyleLabel: "Data-driven quant",
            Bio: "Founded by John Overdeck and David Siegel. Data-driven quant manager combining machine learning, distributed computing, and large alternative datasets.",
            BioCs: "Založeno Johnem Overdeckem a Davidem Siegelem. Datově orientovaný kvantový manažer kombinující machine learning, distribuované výpočty a velké alternativní datasety."
        ),
        new(
            Slug: "john-paulson",
            Name: "John Paulson",
            PrimaryFilerCik: "0001035674",
            Role: null,
            Style: "activist",
            StyleLabel: "Event-driven",
            Bio: "Founder of Paulson & Co. Made one of the most profitable trades in history shorting subprime mortgages in 2007; event-driven and merger-arbitrage strategies.",
            BioCs: "Zakladatel Paulson & Co. Provedl jednu z nejziskovějších transakcí v historii — short subprime hypoték v roce 2007; event-driven a merger-arbitrage strategie."
        ),
        new(
            Slug: "prem-watsa",
            Name: "Prem Watsa",
            PrimaryFilerCik: "0000915191",
            Role: null,
            Style: "value",
            StyleLabel: "Insurance-float value",
            Bio: "Founder and CEO of Fairfax Financial. Canadian value investor often called the \"Buffett of the North\"; insurance float deployed across deep value and emerging markets.",
            BioCs: "Zakladatel a CEO Fairfax Financial. Kanadský hodnotový investor často přezdívaný \"Buffett severu\"; pojistný float alokovaný do hluboké hodnoty a rozvíjejících se trhů."
        ),
        new(
            Slug: "mason-hawkins",
            Name: "Mason Hawkins",
            PrimaryFilerCik: "0000807985",
            Role: null,
            Style: "value",
            StyleLabel: "Concentrated value",
            Bio: "Founder of Southeastern Asset Management. Long-term, concentrated value investor with a disciplined intrinsic-value framework and long holding periods.",
            BioCs: "Zakladatel Southeastern Asset Management. Dlouhodobý, koncentrovaný hodnotový investor s disciplinovaným frameworkem vnitřní hodnoty a dlouhými dobami držení."
        ),
        new(
            Slug: "wallace-weitz",
            Name: "Wallace Weitz",
            PrimaryFilerCik: "0000883965",
            Role: null,
            Style: "value",
            StyleLabel: "Owner-mindset value",
            Bio: "Founder of Weitz Investment Management. Value investor in the Graham-and-Dodd tradition; owner-mindset approach with focus on free cash flow and management quality.",
            BioCs: "Zakladatel Weitz Investment Management. Hodnotový investor v tradici Grahama a Dodda; přístup vlastníka se zaměřením na free cash flow a kvalitu vedení."
        ),
        new(
            Slug: "stephen-mandel",
            Name: "Stephen Mandel",
            PrimaryFilerCik: "0001061165",
            Role: null,
            Style: "growth",
            StyleLabel: "Quality growth",
            Bio: "Founder of Lone Pine Capital. Tiger Cub running a long-biased global equity strategy focused on best-in-class businesses with durable growth.",
            BioCs: "Zakladatel Lone Pine Capital. Tiger Cub spravující long-biased globální akciovou strategii zaměřenou na nejlepší firmy s trvalým růstem."
        ),
        new(
            Slug: "philippe-laffont",
            Name: "Philippe Laffont",
            PrimaryFilerCik: "0001135730",
            Role: null,
            Style: "growth",
            StyleLabel: "Tech growth",
            Bio: "Founder of Coatue Management. Tiger Cub focused on technology, media, and telecommunications across public and private markets.",
            BioCs: "Zakladatel Coatue Management. Tiger Cub zaměřený na technologie, média a telekomunikace napříč veřejnými i soukromými trhy."
        ),
        new(
            Slug: "daniel-sundheim",
            Name: "Daniel Sundheim",
            PrimaryFilerCik: "0001747057",
            Role: null,
            Style: "growth",
            StyleLabel: "Public-private growth",
            Bio: "Founder of D1 Capital Partners. Former Viking Global CIO running a hybrid public/private long-biased equity book.",
            BioCs: "Zakladatel D1 Capital Partners. Bývalý CIO Viking Global spravující hybridní veřejně-soukromé long-biased akciové portfolio."
        ),
        new(
            Slug: "lee-ainslie",
            Name: "Lee Ainslie",
            PrimaryFilerCik: "0000934639",
            Role: null,
            Style: "growth",
            StyleLabel: "Sector-specialist long/short",
            Bio: "Managing partner of Maverick Capital. Tiger Cub running a long/short fundamental equity strategy organized around sector specialists.",
            BioCs: "Řídící partner Maverick Capital. Tiger Cub spravující long/short fundamentální akciovou strategii organizovanou kolem sektorových specialistů."
        ),
        new(
            Slug: "stephen-feinberg",
            Name: "Stephen Feinberg",
            PrimaryFilerCik: "0001525907",
            Role: null,
            Style: "activist",
            StyleLabel: "Distressed & PE",
            Bio: "Founder of Cerberus Capital. Multi-strategy firm specializing in distressed debt, special situations, and private equity buyouts.",
            BioCs: "Zakladatel Cerberus Capital. Multi-strategy firma specializující se na distressed dluh, special situations a private equity akvizice."
        ),
        new(
            Slug: "howard-marks",
            Name: "Howard Marks",
            PrimaryFilerCik: "0000949509",
            Role: null,
            Style: "value",
            StyleLabel: "Credit & cycle awareness",
            Bio: "Co-founder of Oaktree Capital. Known for distressed debt expertise and influential memos on market cycles, risk, and contrarian thinking.",
            BioCs: "Spoluzakladatel Oaktree Capital. Známý expertízou v distressed dluhu a vlivnými memorandy o tržních cyklech, riziku a kontrariánském myšlení."
        ),
        new(
            Slug: "larry-robbins",
            Name: "Larry Robbins",
            PrimaryFilerCik: "0001138995",
            Role: null,
            Style: "activist",
            StyleLabel: "Constructivist activist",
            Bio: "Founder of Glenview Capital. Constructivist activist with significant healthcare exposure; known for engaging boards on capital allocation.",
            BioCs: "Zakladatel Glenview Capital. Konstruktivní aktivista s významnou expozicí v healthcare; známý zapojováním boardů do otázek alokace kapitálu."
        ),
        new(
            Slug: "david-abrams",
            Name: "David Abrams",
            PrimaryFilerCik: "0001358706",
            Role: null,
            Style: "value",
            StyleLabel: "Concentrated value",
            Bio: "Founder of Abrams Capital. Reclusive value investor running an extremely concentrated portfolio with multi-year holding periods.",
            BioCs: "Zakladatel Abrams Capital. Skrytý hodnotový investor spravující extrémně koncentrované portfolio s víceletými dobami držení."
        ),
        new(
            Slug: "jeffrey-smith",
            Name: "Jeffrey Smith",
            PrimaryFilerCik: "0001517137",
            Role: null,
            Style: "activist",
            StyleLabel: "Operational activist",
            Bio: "CEO of Starboard Value. Activist investor known for operational turnarounds, board-level pressure, and detailed value-creation playbooks.",
            BioCs: "CEO Starboard Value. Aktivistický investor známý operačními turnaroundy, tlakem na úrovni boardu a detailními playbooky pro tvorbu hodnoty."
        ),
        new(
            Slug: "francois-rochon",
            Name: "Francois Rochon",
            PrimaryFilerCik: "0001641864",
            Role: null,
            Style: "value",
            StyleLabel: "Long-term quality",
            Bio: "Founder of Giverny Capital. Quebec-based long-term value investor known for the \"Rochon-Rule\" approach and decades of compounding.",
            BioCs: "Zakladatel Giverny Capital. Quebecký dlouhodobý hodnotový investor známý přístupem \"Rochon-Rule\" a desetiletími zhodnocování."
        ),
        new(
            Slug: "glenn-greenberg",
            Name: "Glenn Greenberg",
            PrimaryFilerCik: "0001553733",
            Role: null,
            Style: "value",
            StyleLabel: "High-conviction value",
            Bio: "Founder of Brave Warrior Advisors. Concentrated value investor running a 10–15 position book with deep due diligence per name.",
            BioCs: "Zakladatel Brave Warrior Advisors. Koncentrovaný hodnotový investor spravující 10–15 pozic s hlubokou analýzou každé."
        ),
        new(
            Slug: "bruce-berkowitz",
            Name: "Bruce Berkowitz",
            PrimaryFilerCik: "0001056831",
            Role: null,
            Style: "value",
            StyleLabel: "Contrarian concentrated",
            Bio: "Founder of Fairholme Capital. Contrarian value investor known for extreme concentration in out-of-favor businesses (financials, real estate).",
            BioCs: "Zakladatel Fairholme Capital. Kontrariánský hodnotový investor známý extrémní koncentrací do nepopulárních byznysů (finance, nemovitosti)."
        ),
        new(
            Slug: "tom-russo",
            Name: "Tom Russo",
            PrimaryFilerCik: "0000860643",
            Role: null,
            Style: "value",
            StyleLabel: "Global brands",
            Bio: "Partner at Gardner Russo & Quinn. Long-term value investor focused on global consumer-brand franchises (Nestlé, Heineken, Berkshire).",
            BioCs: "Partner Gardner Russo & Quinn. Dlouhodobý hodnotový investor zaměřený na globální spotřebitelské značky (Nestlé, Heineken, Berkshire)."
        ),
        new(
            Slug: "donald-yacktman",
            Name: "Donald Yacktman",
            PrimaryFilerCik: "0000905567",
            Role: null,
            Style: "value",
            StyleLabel: "Free-cash-flow value",
            Bio: "Founder of Yacktman Asset Management. Long-running value investor focused on free cash flow yield and management capital allocation discipline.",
            BioCs: "Zakladatel Yacktman Asset Management. Dlouhodobý hodnotový investor zaměřený na výnos volného cash flow a disciplinu alokace kapitálu vedení."
        ),
        new(
            Slug: "mark-hillman",
            Name: "Mark Hillman",
            PrimaryFilerCik: "0001314620",
            Role: null,
            Style: "value",
            StyleLabel: "Small-cap value",
            Bio: "Founder of Hillman Capital. Value investor focused on small- and mid-cap businesses with sustainable competitive advantages.",
            BioCs: "Zakladatel Hillman Capital. Hodnotový investor zaměřený na small- a mid-cap firmy s udržitelnými konkurenčními výhodami."
        ),
        new(
            Slug: "leon-cooperman",
            Name: "Leon Cooperman",
            PrimaryFilerCik: "0000898382",
            Role: null,
            Style: "value",
            StyleLabel: "Family-office value",
            Bio: "Former head of Goldman Sachs Asset Management; now runs Omega Family Office after closing his hedge fund in 2018. Value-focused with vocal market commentary.",
            BioCs: "Bývalý šéf Goldman Sachs Asset Management; nyní vede Omega Family Office po zavření hedge fondu v roce 2018. Hodnotově orientovaný s hlasitým komentářem k trhu."
        ),
        new(
            Slug: "bill-nygren",
            Name: "Bill Nygren",
            PrimaryFilerCik: "0000813917",
            Role: null,
            Style: "value",
            StyleLabel: "Quality value",
            Bio: "Long-tenured portfolio manager of Oakmark Funds at Harris Associates. Value investor focused on quality businesses trading at meaningful discounts to intrinsic value.",
            BioCs: "Dlouholetý portfolio manažer Oakmark Funds v Harris Associates. Hodnotový investor zaměřený na kvalitní byznysy obchodující s významnou slevou vůči vnitřní hodnotě."
        ),
        new(
            Slug: "paul-tudor-jones",
            Name: "Paul Tudor Jones",
            PrimaryFilerCik: "0000923093",
            Role: null,
            Style: "macro",
            StyleLabel: "Global macro",
            Bio: "Founder of Tudor Investment Corporation. Legendary global macro trader famous for predicting Black Monday 1987; combines technical and fundamental approaches.",
            BioCs: "Zakladatel Tudor Investment Corporation. Legendární globální makro obchodník proslavený předpovědí Black Monday 1987; kombinuje technický a fundamentální přístup."
        ),
        new(
            Slug: "cliff-asness",
            Name: "Cliff Asness",
            PrimaryFilerCik: "0001167557",
            Role: null,
            Style: "quant",
            StyleLabel: "Factor quant",
            Bio: "Founder and CIO of AQR Capital. Pioneer of factor investing combining value, momentum, quality, and carry signals across asset classes.",
            BioCs: "Zakladatel a CIO AQR Capital. Průkopník faktorového investování kombinujícího value, momentum, quality a carry signály napříč třídami aktiv."
        ),
        new(
            Slug: "mario-gabelli",
            Name: "Mario Gabelli",
            PrimaryFilerCik: "0000807249",
            Role: null,
            Style: "value",
            StyleLabel: "Catalyst value",
            Bio: "Founder of GAMCO Investors. Long-running value investor famous for the Private Market Value with a Catalyst (PMV-with-a-catalyst) framework.",
            BioCs: "Zakladatel GAMCO Investors. Dlouholetý hodnotový investor proslavený rámcem Private Market Value with a Catalyst (PMV-with-a-catalyst)."
        ),
        new(
            Slug: "israel-englander",
            Name: "Israel Englander",
            PrimaryFilerCik: "0001273087",
            Role: null,
            Style: "quant",
            StyleLabel: "Multi-manager platform",
            Bio: "Founder of Millennium Management. Pioneer of the multi-manager platform model with hundreds of independent trading teams under strict risk parameters.",
            BioCs: "Zakladatel Millennium Management. Průkopník modelu multi-manager platformy se stovkami nezávislých obchodních týmů pod přísnými rizikovými parametry."
        ),
        new(
            Slug: "nelson-peltz",
            Name: "Nelson Peltz",
            PrimaryFilerCik: "0001345472",
            Role: null,
            Style: "activist",
            StyleLabel: "Constructive activist",
            Bio: "Founding partner of Trian Fund Management. Constructive activist with significant consumer-brand exposure; known for proxy fights at Disney and P&G.",
            BioCs: "Zakládající partner Trian Fund Management. Konstruktivní aktivista s významnou expozicí ve spotřebitelských značkách; známý proxy bitvami v Disney a P&G."
        ),
        new(
            Slug: "mason-morfit",
            Name: "Mason Morfit",
            PrimaryFilerCik: "0001418814",
            Role: null,
            Style: "activist",
            StyleLabel: "Engaged value",
            Bio: "CEO of ValueAct Capital. Engaged value investor running concentrated long-term positions; works closely with management instead of public campaigns.",
            BioCs: "CEO ValueAct Capital. Angažovaný hodnotový investor s koncentrovanými dlouhodobými pozicemi; spolupracuje s vedením místo veřejných kampaní."
        ),
        new(
            Slug: "barry-rosenstein",
            Name: "Barry Rosenstein",
            PrimaryFilerCik: "0001998597",
            Role: null,
            Style: "activist",
            StyleLabel: "Event-driven activist",
            Bio: "Founder of JANA Partners. Event-driven activist combining hedge-fund tactics with deep operational due diligence.",
            BioCs: "Zakladatel JANA Partners. Event-driven aktivista kombinující taktiky hedge fondů s hlubokou operační analýzou."
        ),
        new(
            Slug: "robert-citrone",
            Name: "Robert Citrone",
            PrimaryFilerCik: "0001389507",
            Role: null,
            Style: "macro",
            StyleLabel: "EM macro",
            Bio: "Founder of Discovery Capital Management. Tiger Cub focused on global macro with significant emerging-markets exposure.",
            BioCs: "Zakladatel Discovery Capital Management. Tiger Cub zaměřený na globální makro s významnou expozicí v rozvíjejících se trzích."
        ),
        new(
            Slug: "henry-ellenbogen",
            Name: "Henry Ellenbogen",
            PrimaryFilerCik: "0001798849",
            Role: null,
            Style: "growth",
            StyleLabel: "Compounder growth",
            Bio: "Founder and CIO of Durable Capital Partners. Former T. Rowe Price star manager; focuses on durable growth compounders across public and private markets.",
            BioCs: "Zakladatel a CIO Durable Capital Partners. Bývalý hvězdný manažer T. Rowe Price; zaměřuje se na trvalé růstové compoundery napříč veřejnými a soukromými trhy."
        ),
        new(
            Slug: "gates-foundation-trust",
            Name: "Gates Foundation Trust",
            PrimaryFilerCik: "0001166559",
            Role: null,
            Style: "value",
            StyleLabel: "Endowment long-term",
            Bio: "Investment trust supporting the Bill & Melinda Gates Foundation. Long-term institutional portfolio with significant Berkshire Hathaway holdings and broad value tilt.",
            BioCs: "Investiční trust podporující Bill & Melinda Gates Foundation. Dlouhodobé institucionální portfolio s významnými pozicemi v Berkshire Hathaway a širokým hodnotovým náklonem."
        ),
        new(
            Slug: "boaz-weinstein",
            Name: "Boaz Weinstein",
            PrimaryFilerCik: "0001510281",
            Role: null,
            Style: "quant",
            StyleLabel: "Credit volatility",
            Bio: "Founder of Saba Capital. Credit and volatility specialist known for capturing dislocations in CDS, closed-end funds, and tail-risk events.",
            BioCs: "Zakladatel Saba Capital. Specialista na kredit a volatilitu známý zachycováním dislokací v CDS, closed-end fondech a tail-risk událostech."
        ),
        new(
            Slug: "roberto-mignone",
            Name: "Roberto Mignone",
            PrimaryFilerCik: "0001166309",
            Role: null,
            Style: "growth",
            StyleLabel: "Long/short growth",
            Bio: "Founder of Bridger Management. Tiger Cub running a long/short equity strategy with deep fundamental analysis per name.",
            BioCs: "Zakladatel Bridger Management. Tiger Cub spravující long/short akciovou strategii s hlubokou fundamentální analýzou každé pozice."
        ),
        new(
            Slug: "anthony-bozza",
            Name: "Anthony Bozza",
            PrimaryFilerCik: "0001424381",
            Role: null,
            Style: "value",
            StyleLabel: "Concentrated long/short",
            Bio: "Founder of Lakewood Capital Management. Long/short value investor running a concentrated book with detailed company-level theses.",
            BioCs: "Zakladatel Lakewood Capital Management. Long/short hodnotový investor s koncentrovaným portfoliem a detailními tezemi na úrovni firem."
        ),
        new(
            Slug: "li-lu",
            Name: "Li Lu",
            PrimaryFilerCik: "0001709323",
            Role: null,
            Style: "value",
            StyleLabel: "Concentrated value",
            Bio: "Founder of Himalaya Capital. Charlie Munger's chosen manager, often called the \"Chinese Buffett\"; ultra-concentrated long-term value portfolio spanning US and Asian equities.",
            BioCs: "Zakladatel Himalaya Capital. Manažer vybraný Charliem Mungerem, často nazývaný \"čínský Buffett\"; ultra-koncentrované dlouhodobé hodnotové portfolio napříč americkými a asijskými akciemi."
        ),
        new(
            Slug: "terry-smith",
            Name: "Terry Smith",
            PrimaryFilerCik: "0001569205",
            Role: null,
            Style: "quality",
            StyleLabel: "Quality compounder",
            Bio: "Founder of Fundsmith. \"Buy good companies, don't overpay, do nothing\" — concentrated global quality-growth portfolio held for the very long term.",
            BioCs: "Zakladatel Fundsmith. \"Kupuj dobré firmy, nepřeplácej, nic nedělej\" — koncentrované globální portfolio kvalitních rostoucích firem držené velmi dlouhodobě."
        ),
        new(
            Slug: "chris-hohn",
            Name: "Chris Hohn",
            PrimaryFilerCik: "0001647251",
            Role: null,
            Style: "activist",
            StyleLabel: "Concentrated activist",
            Bio: "Founder of TCI Fund Management. Runs one of the world's largest and most concentrated activist books — roughly a dozen high-moat positions held with an owner's mindset.",
            BioCs: "Zakladatel TCI Fund Management. Spravuje jedno z největších a nejkoncentrovanějších aktivistických portfolií na světě — zhruba tucet pozic s vysokým příkopem držených s mentalitou vlastníka."
        ),
        new(
            Slug: "rajiv-jain",
            Name: "Rajiv Jain",
            PrimaryFilerCik: "0001697233",
            Role: null,
            Style: "quality",
            StyleLabel: "Adaptive quality growth",
            Bio: "Founder and CIO of GQG Partners. Quality-growth investor known for pragmatically rotating between sectors and geographies rather than sticking to a fixed style box.",
            BioCs: "Zakladatel a CIO GQG Partners. Investor do kvalitního růstu známý pragmatickou rotací mezi sektory a regiony namísto držení fixního stylu."
        ),
        new(
            Slug: "alexander-sacerdote",
            Name: "Alexander Sacerdote",
            PrimaryFilerCik: "0001387322",
            Role: null,
            Style: "growth",
            StyleLabel: "Technology growth",
            Bio: "Founder and CIO of Whale Rock Capital Management, a technology-focused hedge fund investing in TMT growth companies across public and private markets.",
            BioCs: "Zakladatel a CIO Whale Rock Capital Management, technologicky zaměřeného hedge fondu investujícího do růstových firem z oblasti TMT na veřejných i soukromých trzích."
        ),
        new(
            Slug: "leopold-aschenbrenner",
            Name: "Leopold Aschenbrenner",
            PrimaryFilerCik: "0002045724",
            Role: null,
            Style: "growth",
            StyleLabel: "AI thematic",
            Bio: "Founder of Situational Awareness LP, an investment firm focused on artificial intelligence and its second-order effects; a former OpenAI researcher.",
            BioCs: "Zakladatel Situational Awareness LP, investiční firmy zaměřené na umělou inteligenci a její druhotné dopady; bývalý výzkumník OpenAI."
        ),
        new(
            Slug: "jpmorgan-am",
            Name: "JP Morgan AM",
            PrimaryFilerCik: "0000019617",
            Role: null,
            Style: "quality",
            StyleLabel: "Diversified institutional",
            Bio: "The asset-management arm of JPMorgan Chase — one of the world's largest institutional investors, running broadly diversified equity strategies.",
            BioCs: "Divize správy aktiv JPMorgan Chase — jeden z největších institucionálních investorů na světě se široce diverzifikovanými akciovými strategiemi."
        ),
        new(
            Slug: "capital-research",
            Name: "Capital Research",
            PrimaryFilerCik: "0001422848",
            Role: null,
            Style: "growth",
            StyleLabel: "Long-term active",
            Bio: "Capital Research Global Investors, part of Capital Group — one of the oldest and largest active managers, known for deep fundamental research and long holding periods.",
            BioCs: "Capital Research Global Investors, součást Capital Group — jeden z nejstarších a největších aktivních správců, známý hloubkovým fundamentálním výzkumem a dlouhými drženími."
        ),
        new(
            Slug: "jeff-yass",
            Name: "Jeff Yass",
            PrimaryFilerCik: "0001446194",
            Role: null,
            Style: "quant",
            StyleLabel: "Quantitative market maker",
            Bio: "Co-founder and managing director of Susquehanna International Group (SIG), a global quantitative trading firm and one of the largest options market makers.",
            BioCs: "Spoluzakladatel a managing director Susquehanna International Group (SIG), globální kvantitativní obchodní firmy a jednoho z největších tvůrců trhu s opcemi."
        )
    ];
}
