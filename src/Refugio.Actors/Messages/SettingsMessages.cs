namespace Refugio.Actors.Messages;

// Settings-area actor messages. UpdateSettings is an application command.
public sealed record GetOrCreateSettings;
public sealed record SetLogo(string LogoUrl);