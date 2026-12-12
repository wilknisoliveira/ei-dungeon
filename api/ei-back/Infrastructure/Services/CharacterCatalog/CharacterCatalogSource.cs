using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using ei_back.Core.Application.UseCase.GameInfo;
using ei_back.Core.Domain.Enums;
using ei_back.Infrastructure.Exceptions.ExceptionTypes;

namespace ei_back.Infrastructure.Services.CharacterCatalog;

public sealed partial class CharacterCatalogSource(HttpClient httpClient) : ICharacterCatalogSource
{
    private const string IpipUrl = "https://ipip.ori.org/newBigFive5broadKey.htm";
    private const string SkeetoReference = "https://github.com/skeeto/fantasyname/tree/e5a475287902457dac09284fb681c13dfdd96715";
    private const string SrdResource = "ei_back.Infrastructure.Utils.CharacterCatalogSrd.json";

    private static readonly Lazy<IReadOnlyList<GameInfoCandidate>> SrdCandidates = new(LoadSrd);

    public async Task<IReadOnlyList<GameInfoCandidate>> PreviewAsync(string source, string? style, int? quantity,
        CancellationToken cancellationToken)
    {
        return source switch
        {
            "skeeto" => GenerateNames(style, quantity ?? 20),
            "ipip" => await LoadIpipAsync(cancellationToken),
            "srd" => SrdCandidates.Value,
            _ => throw new BadRequestException("Choose a supported catalog source.")
        };
    }

    private static IReadOnlyList<GameInfoCandidate> GenerateNames(string? style, int quantity)
    {
        if (quantity is < 1 or > 100 || style is not (null or "soft" or "sturdy" or "flowing"))
            throw new BadRequestException("Choose a supported name style and a quantity from 1 to 100.");

        return SkeetoNameGenerator.Generate(style, quantity)
            .Select(name => new GameInfoCandidate(InfoType.CharacterName, name, "skeeto", SkeetoReference, null))
            .ToArray();
    }

    private async Task<IReadOnlyList<GameInfoCandidate>> LoadIpipAsync(CancellationToken cancellationToken)
    {
        try
        {
            var html = await httpClient.GetStringAsync(IpipUrl, cancellationToken);
            var candidates = IpipRows().Matches(html)
                .Select(row => Spaces().Replace(WebUtility.HtmlDecode(row.Groups[1].Value), " ").Trim())
                .Where(text => text.EndsWith('.') && text.Length >= 4)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(text => new GameInfoCandidate(InfoType.PersonalityTrait, text, "ipip", IpipUrl, "IPIP public-domain item"))
                .ToArray();

            return candidates.Length > 0
                ? candidates
                : throw new BadGatewayException("The IPIP source returned no supported items.");
        }
        catch (HttpRequestException)
        {
            throw new BadGatewayException("The IPIP source could not be reached.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new BadGatewayException("The IPIP request timed out.");
        }
    }

    private static IReadOnlyList<GameInfoCandidate> LoadSrd()
    {
        using var stream = typeof(CharacterCatalogSource).Assembly.GetManifestResourceStream(SrdResource)
            ?? throw new InvalidOperationException("Missing Character Catalog SRD data.");
        var document = JsonSerializer.Deserialize<SrdDocument>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException("Invalid Character Catalog SRD data.");

        return document.Backgrounds.Select(background =>
            new GameInfoCandidate(InfoType.Background, background, "srd", document.Reference, document.Attribution))
            .ToArray();
    }

    private sealed record SrdDocument(string Reference, string Attribution, string[] Backgrounds);

    [GeneratedRegex(@"<tr>\s*<td\b[^>]*>[^<]*</td>\s*<td\b[^>]*>([^<]*)</td>\s*</tr>", RegexOptions.IgnoreCase)]
    private static partial Regex IpipRows();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
