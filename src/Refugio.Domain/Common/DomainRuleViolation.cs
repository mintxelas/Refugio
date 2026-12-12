namespace Refugio.Domain.Common;

/// <summary>
/// A request was well formed but breaks a domain rule (an illegal transition, a guard that
/// refuses). The API maps it to 409 Conflict; input-shape errors stay ArgumentException (400).
/// </summary>
public class DomainRuleViolation(string message) : Exception(message);
