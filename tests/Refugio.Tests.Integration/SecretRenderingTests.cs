using Refugio.Web.Endpoints;

namespace Refugio.Tests.Integration;

/// <summary>The auth request bodies mask their passwords in ToString, like the actor messages do.</summary>
public class SecretRenderingTests
{
    private const string Secret = "s3cr3t-value";

    [Fact]
    public void LoginRequest_MasksThePassword()
    {
        var text = new LoginRequest("eve@t.com", Secret).ToString();
        Assert.DoesNotContain(Secret, text);
        Assert.Contains("eve@t.com", text);
    }

    [Fact]
    public void ChangePasswordJsonRequest_MasksAllThreePasswords()
    {
        var text = new ChangePasswordJsonRequest(Secret, Secret, Secret).ToString();
        Assert.DoesNotContain(Secret, text);
        Assert.Contains("***", text);
    }
}