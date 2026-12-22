using System.ComponentModel.DataAnnotations;

namespace ei_back.Core.Application.UseCase.Sparks.Dtos;

public sealed record PremiumSettingsRequest([Range(1, 100)] int Demand, [Range(0, 100)] int Margin);