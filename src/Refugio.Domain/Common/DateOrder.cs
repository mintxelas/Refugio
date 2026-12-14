namespace Refugio.Domain.Common;

/// <summary>The invariant shared by events, medications and goals: an end never precedes its start.</summary>
public static class DateOrder
{
    public static void Ensure(DateTime start, DateTime? end, string what)
    {
        if (end < start)
            throw new InvalidInputException($"{what}: the end ({end:yyyy-MM-dd HH:mm}) is before the start ({start:yyyy-MM-dd HH:mm}).");
    }
}
