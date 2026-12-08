using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ei_back.Core.Application.UseCase.GameInfo;
using ei_back.Core.Application.UseCase.GameInfo.Dtos;
using ei_back.Core.Domain.Enums;
using ei_back.Infrastructure.Context;
using ei_back.Infrastructure.Exceptions;
using ei_back.Infrastructure.Exceptions.ExceptionTypes;
using ei_back.Infrastructure.Extensions;
using ei_back.UserInterface.Api;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ei_back.Tests.Infrastructure;

public sealed class GameInfoApiTests
{
    private const string Path = "/api/game/GameInfo";
    private const string Issuer = "catalog-tests";
    private static readonly SymmetricSecurityKey SigningKey = new(Encoding.UTF8.GetBytes(new string('s', 64)));
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [VerificationDatabaseFact]
    public async Task CatalogFlow_ImportsEditsFiltersAndDeletesOnlySelectedRecords()
    {
        var marker = Guid.NewGuid().ToString("N");
        var sourceValue = $"{marker} É curioso";
        var source = A.Fake<ICharacterCatalogSource>();
        A.CallTo(() => source.PreviewAsync("ipip", null, null, A<CancellationToken>._))
            .Returns(Task.FromResult<IReadOnlyList<GameInfoCandidate>>(
                [new(InfoType.PersonalityTrait, sourceValue, "ipip", "https://ipip.ori.org/", null)]));
        A.CallTo(() => source.PreviewAsync("srd", null, null, A<CancellationToken>._))
            .Throws(new BadGatewayException("Source unavailable."));

        await using var app = await StartAsync(source);
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        try
        {
            (await client.GetAsync(Path)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            Authenticate(client, "CommonUser");
            (await client.GetAsync(Path)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await client.PostAsJsonAsync($"{Path}/import/preview", new { source = "ipip" }))
                .StatusCode.Should().Be(HttpStatusCode.Forbidden);
            Authenticate(client, "Admin");

            var previewResponse = await client.PostAsJsonAsync($"{Path}/import/preview", new { source = "ipip" });
            previewResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var preview = (await previewResponse.Content.ReadFromJsonAsync<GameInfoCandidate[]>(Json))!;
            preview.Should().ContainSingle().Which.Value.Should().Be(sourceValue);
            (await ReadPageAsync(client, marker)).Total.Should().Be(0);

            var batch = new GameInfoImportBatch
            {
                Items =
                [
                    new() { Type = "PersonalityTrait", Value = $"  {sourceValue}  ", Source = "ipip", Reference = preview[0].Reference },
                    new() { Type = "PersonalityTrait", Value = $"{marker} E\u0301 CURIOSO" },
                    new() { Type = "PersonalityTrait", Value = "   " },
                    new() { Type = "Unknown", Value = sourceValue },
                    new() { Type = "PersonalityTrait", Value = $"{marker} Pregunta con frecuencia" },
                    new() { Type = "PersonalityTrait", Value = $"{marker} Friendly" },
                    new() { Type = "PersonalityTrait", Value = $"{marker} Decisive" },
                    new() { Type = "PersonalityTrait", Value = $"{marker} Quiet" },
                    new() { Type = "PersonalityTrait", Value = $"{marker} Brave" }
                ]
            };
            var imported = await ImportAsync(client, batch);
            imported.Inserted.Should().Be(6);
            imported.Skipped.Should().Equal(new GameInfoImportSkip(1, "duplicate"),
                new GameInfoImportSkip(2, "blank"), new GameInfoImportSkip(3, "invalid_type"));
            (await ImportAsync(client, batch)).Inserted.Should().Be(0);

            var initial = await ReadPageAsync(client, marker, pageSize: 5);
            initial.Total.Should().Be(6);
            initial.Items.Should().HaveCount(5);
            var complete = await ReadPageAsync(client, marker);
            var sourced = complete.Items.Single(entry => entry.Source == "ipip");
            sourced.Value.Should().Be(sourceValue);
            var replacement = $"{marker} Escuta com atenção";
            var editedResponse = await client.PutAsJsonAsync($"{Path}/{sourced.Id}", new { value = replacement });
            editedResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var edited = (await editedResponse.Content.ReadFromJsonAsync<GameInfoItem>(Json))!;
            edited.Value.Should().Be(replacement);
            edited.Source.Should().Be("ipip");
            edited.Reference.Should().Be(preview[0].Reference);

            var wrongType = await client.GetFromJsonAsync<GameInfoPage>($"{Path}?type=Background&search={marker}", Json);
            wrongType!.Total.Should().Be(0);
            (await client.PostAsJsonAsync($"{Path}/import/preview", new { source = "srd" }))
                .StatusCode.Should().Be(HttpStatusCode.BadGateway);

            var ids = complete.Items.Where(entry => entry.Id != sourced.Id).Select(entry => entry.Id).ToArray();
            var deletionResponse = await client.PostAsJsonAsync($"{Path}/bulk-delete", new { ids });
            deletionResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            (await deletionResponse.Content.ReadFromJsonAsync<GameInfoDeletionResult>(Json))!.Deleted.Should().Be(5);
            (await ReadPageAsync(client, marker)).Items.Should().ContainSingle().Which.Id.Should().Be(sourced.Id);

            var concurrent = new GameInfoImportBatch
            {
                Items = [new() { Type = "PersonalityTrait", Value = $"{marker} Ridged" }]
            };
            var competing = await Task.WhenAll(ImportAsync(client, concurrent), ImportAsync(client, concurrent));
            competing.Select(result => result.Inserted).Order().Should().Equal(0, 1);
        }
        finally
        {
            await using var context = VerificationTestSupport.Open();
            await context.GameInfos.Where(entry => entry.Value.StartsWith(marker)).ExecuteDeleteAsync();
        }
    }

    private static async Task<GameInfoPage> ReadPageAsync(HttpClient client, string marker, int pageSize = 25) =>
        (await client.GetFromJsonAsync<GameInfoPage>($"{Path}?type=PersonalityTrait&search={marker}&pageSize={pageSize}", Json))!;

    private static async Task<GameInfoImportResult> ImportAsync(HttpClient client, GameInfoImportBatch batch)
    {
        var response = await client.PostAsJsonAsync($"{Path}/import", batch);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<GameInfoImportResult>(Json))!;
    }

    private static void Authenticate(HttpClient client, string role)
    {
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Issuer,
            Subject = new ClaimsIdentity([new(ClaimTypes.Role, role), new("sub", Guid.NewGuid().ToString())]),
            SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256)
        });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private static async Task<WebApplication> StartAsync(ICharacterCatalogSource source)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.Host.UseDefaultServiceProvider(options => options.ValidateOnBuild = false);
        builder.Logging.ClearProviders();
        builder.Services.AddApplicationLocalization();
        builder.Services.AddControllers().AddApplicationPart(typeof(GameInfoController).Assembly)
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        builder.Services.AddDbContext<EIContext>(options =>
            options.UseNpgsql(Environment.GetEnvironmentVariable("VERIFICATION_TEST_CONNECTION")));
        builder.Services.AddRepositories();
        builder.Services.AddUseCases(builder.Configuration);
        builder.Services.AddSingleton(source);
        builder.Services.AddExceptionHandler<AppExceptionHandler>();
        builder.Services.AddRateLimitingPolicies();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
            options.TokenValidationParameters = new()
            {
                ValidIssuer = Issuer,
                ValidAudience = Issuer,
                IssuerSigningKey = SigningKey
            });
        builder.Services.AddAuthorization();

        var app = builder.Build();
        app.UseExceptionHandler(_ => { });
        app.UseRouting();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.Urls.Add("http://127.0.0.1:0");
        await app.StartAsync();
        return app;
    }
}
