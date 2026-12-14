using Refugio.Actors.Messages;
using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Tests.Actors;

/// <summary>
/// A record's default ToString prints every field, so a logged message (an Akka dead letter,
/// an exception message) would carry the password. These records mask it and still print
/// the other fields, so logs stay useful.
/// </summary>
public class SecretRenderingTests
{
    private const string Secret = "s3cr3t-value";

    public static TheoryData<object, string> RecordsWithSecrets => new()
    {
        { new Login("eve@t.com", Secret), "eve@t.com" },
        { new ChangePassword(7, Secret, Secret), "Id = 7" },
        { new RegisterVolunteer("Eve", "eve@t.com", null, "Manager", null, true, Secret, "es-ES"), "eve@t.com" },
        { new UpdateVolunteer(7, "Eve", "eve@t.com", null, "Manager", null, true, VolunteerStatus.Active, Secret, "es-ES"), "Id = 7" },
        { new CreateVolunteerRequest("Eve", "eve@t.com", null, "Manager", null, true, Secret, "es-ES"), "eve@t.com" },
        { new UpdateVolunteerRequest(7, "Eve", "eve@t.com", null, "Manager", null, true, VolunteerStatus.Active, Secret, "es-ES"), "Id = 7" },
    };

    [Theory]
    [MemberData(nameof(RecordsWithSecrets))]
    public void ToString_MasksThePassword_AndKeepsTheOtherFields(object record, string visibleField)
    {
        var text = record.ToString()!;
        Assert.DoesNotContain(Secret, text);
        Assert.Contains("***", text);
        Assert.Contains(visibleField, text);
    }
}