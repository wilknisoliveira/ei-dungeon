using ei_back.Core.Application.UseCase.GameInfo;
using ei_back.Core.Application.UseCase.GameInfo.Dtos;
using ei_back.Core.Application.UseCase.GameInfo.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ei_back.UserInterface.Api;

[EnableRateLimiting("Authenticated")]
[Route("api/game/[controller]")]
[ApiController]
[Authorize(Roles = "Admin")]
public class GameInfoController(
    ICreateGameInfoUseCase createGameInfo,
    IListGameInfoUseCase listGameInfo,
    IUpdateGameInfoUseCase updateGameInfo,
    IDeleteGameInfoUseCase deleteGameInfo,
    IPreviewGameInfoImportUseCase previewGameInfoImport,
    IImportGameInfoUseCase importGameInfo) : ControllerBase
{
    /// <summary>Creates a batch using the original GameInfo import contract.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(IEnumerable<GameInfoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] IEnumerable<GameInfoDto> items, CancellationToken cancellationToken) =>
        Ok(await createGameInfo.Handler(items, cancellationToken));

    /// <summary>Lists catalog entries with type and text filters.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(GameInfoPage), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<GameInfoPage> List([FromQuery] GameInfoQuery query, CancellationToken cancellationToken) =>
        listGameInfo.Handler(query, cancellationToken);

    /// <summary>Updates a single catalog entry and preserves its existing provenance.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(GameInfoItem), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<GameInfoItem> Update(Guid id, [FromBody] GameInfoEdit edit, CancellationToken cancellationToken) =>
        updateGameInfo.Handler(id, edit, cancellationToken);

    /// <summary>Deletes only the catalog entries identified in the selection.</summary>
    [HttpPost("bulk-delete")]
    [ProducesResponseType(typeof(GameInfoDeletionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<GameInfoDeletionResult> DeleteSelected([FromBody] GameInfoDeletion request,
        CancellationToken cancellationToken) => deleteGameInfo.Handler(request, cancellationToken);

    /// <summary>Prepares source candidates for review.</summary>
    [HttpPost("import/preview")]
    [ProducesResponseType(typeof(IReadOnlyList<GameInfoCandidate>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public Task<IReadOnlyList<GameInfoCandidate>> PreviewImport([FromBody] GameInfoImportPreview request,
        CancellationToken cancellationToken) => previewGameInfoImport.Handler(request, cancellationToken);

    /// <summary>Imports reviewed entries and reports skipped rows by zero-based index.</summary>
    [HttpPost("import")]
    [ProducesResponseType(typeof(GameInfoImportResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<GameInfoImportResult> Import([FromBody] GameInfoImportBatch request,
        CancellationToken cancellationToken) => importGameInfo.Handler(request, cancellationToken);
}
