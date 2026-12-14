namespace Refugio.Domain.Common;

/// <summary>
/// Thrown when user input fails a shape the domain requires (negative amount, missing
/// password, end date before start). The API maps it to 400. It derives from
/// ArgumentException so existing catches and tests keep working; any other
/// ArgumentException (BCL, internal bug) is not mapped and surfaces as 500.
/// </summary>
public class InvalidInputException : ArgumentException
{
    public InvalidInputException(string message) : base(message) { }
    public InvalidInputException(string message, string paramName) : base(message, paramName) { }
}