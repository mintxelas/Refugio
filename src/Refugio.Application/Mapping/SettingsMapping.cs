using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Application.Mapping;

/// <summary>ShelterSettings aggregate → DTO.</summary>
public static class SettingsMapping
{
    public static ShelterSettingsDto ToDto(this ShelterSettings settings)
        => new(settings.Id, settings.Name, settings.Phrase, settings.LogoUrl);
}