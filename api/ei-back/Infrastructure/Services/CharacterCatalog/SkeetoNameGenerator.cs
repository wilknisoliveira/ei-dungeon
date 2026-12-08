namespace ei_back.Infrastructure.Services.CharacterCatalog;

// Port of the fixed fantasy patterns FANTASY_H_L, FANTASY_K_J_Y and FANTASY_S_E.
// Source: https://github.com/skeeto/fantasyname/blob/e5a475287902457dac09284fb681c13dfdd96715/ts/namegen.ts
internal static class SkeetoNameGenerator
{
    private static readonly string[][] Soft =
    [
        "ch|ch't|sh|cal|val|ell|har|shar|shal|rel|laen|ral|jh't|alr|ch|ch't|av".Split('|'),
        "is|al|ow|ish|ul|el|ar|iel".Split('|'),
        "aren|aeish|aith|even|adur|ulash|alith|atar|aia|erin|aera|ael|ira|iel|ahur|ishul".Split('|')
    ];

    private static readonly string[][] Sturdy =
    [
        "yi|shu|a|be|na|chi|cha|cho|ksa|yi|shu".Split('|'),
        "th|dd|jj|sh|rr|mk|n|rk|y|jj|th".Split('|'),
        "us|ash|eni|akra|nai|ral|ect|are|el|urru|aja|al|uz|ict|arja|ichi|ural|iru|aki|esh".Split('|')
    ];

    private static readonly string[][] Flowing =
    [
        "syth|sith|srr|sen|yth|ssen|then|fen|ssth|kel|syn|est|bess|inth|nen|tin|cor|sv|iss|ith|sen|slar|ssil|sthen|svis|s|ss|s|ss".Split('|'),
        "tys|eus|yn|of|es|en|ath|elth|al|ell|ka|ith|yrrl|is|isl|yr|ast|iy".Split('|'),
        "us|yn|en|ens|ra|rg|le|en|ith|ast|zon|in|yn|ys".Split('|')
    ];

    public static IReadOnlyList<string> Generate(string? style, int quantity)
    {
        var parts = style switch
        {
            null or "soft" => Soft,
            "sturdy" => Sturdy,
            "flowing" => Flowing,
            _ => throw new ArgumentOutOfRangeException(nameof(style))
        };

        // Enumerate the small set of outcomes once per request so even a large batch
        // contains unique values and the generator never has to retry indefinitely.
        var middles = parts == Sturdy ? parts[1] : parts[1].Prepend(string.Empty);
        var names = (from start in parts[0]
                     from middle in middles
                     from end in parts[2]
                     let name = start + middle + end
                     where name.Length >= 4
                     select char.ToUpperInvariant(name[0]) + name[1..])
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        Random.Shared.Shuffle(names);
        return names.Take(quantity).ToArray();
    }
}
