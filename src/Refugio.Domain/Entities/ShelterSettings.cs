using Refugio.Domain.Common;

namespace Refugio.Domain.Entities;

/// <summary>Single-row aggregate holding the shelter's branding (name, phrase, logo). Never deleted.</summary>
public class ShelterSettings : Entity, IAggregateRoot
{
    public const string DefaultName = "Haven Sanctuary";
    public const string DefaultPhrase = "City Main Branch";

    public string Name { get; private set; } = DefaultName;
    public string? Phrase { get; private set; }
    public string? LogoUrl { get; private set; }

    private ShelterSettings() { }

    public static ShelterSettings CreateDefault() => new() { Name = DefaultName, Phrase = DefaultPhrase };

    public void Update(string name, string? phrase)
    {
        Name = name;
        Phrase = phrase;
    }

    public void SetLogo(string logoUrl) => LogoUrl = logoUrl;
}