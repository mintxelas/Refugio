using Refugio.Application.Contracts;

namespace Refugio.Actors.Messages;

// Settings-area actor messages.
public sealed record GetOrCreateSettings;
public sealed record SetLogo(string LogoUrl);

public sealed record UpdateSettings(string Name, string? Phrase)
{
    public static UpdateSettings From(UpdateSettingsRequest r) => new(r.Name, r.Phrase);
    public UpdateSettingsRequest ToRequest() => new(Name, Phrase);
}