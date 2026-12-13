using System.ComponentModel.DataAnnotations;
using ei_back.Core.Domain.Enums;

namespace ei_back.Core.Application.UseCase.GameInfo.Dtos;

public sealed class GameInfoQuery
{
    public InfoType? Type { get; init; }

    [StringLength(300)]
    public string? Search { get; init; }

    [Range(1, 10_000_000)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 25;
}

public sealed record GameInfoItem(Guid Id, InfoType Type, string Value, string? Source, string? Reference,
    string? Attribution)
{
    public static GameInfoItem From(Domain.Entity.GameInfo entry) =>
        new(entry.Id, entry.Type, entry.Value, entry.Source, entry.Reference, entry.Attribution);
}

public sealed record GameInfoPage(IReadOnlyList<GameInfoItem> Items, int Total);

public sealed record GameInfoEdit(InfoType? Type, string? Value);

public sealed record GameInfoDeletion([Required, MinLength(1), MaxLength(1000)] Guid[] Ids);

public sealed record GameInfoDeletionResult(int Deleted);

public sealed record GameInfoImportPreview([Required] string Source, string? Style, [Range(1, 500)] int? Quantity);

public sealed class GameInfoImportBatch
{
    [Required, MinLength(1), MaxLength(1000)]
    public required GameInfoImportItem?[] Items { get; init; }
}

public sealed class GameInfoImportItem
{
    public string? Type { get; init; }
    public string? Value { get; init; }
    public string? Source { get; init; }
    public string? Reference { get; init; }
    public string? Attribution { get; init; }
}

public sealed record GameInfoImportSkip(int Index, string Reason);

public sealed record GameInfoImportResult(int Inserted, IReadOnlyList<GameInfoImportSkip> Skipped);
