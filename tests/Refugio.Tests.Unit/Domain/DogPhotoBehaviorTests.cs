using Refugio.Domain.Common;
using Refugio.Domain.Entities;

namespace Refugio.Tests.Domain;

/// <summary>The Dog owns the Default photo rule: at most one default, and PhotoUrl follows it.</summary>
public class DogPhotoBehaviorTests
{
    private static Dog NewDog() =>
        Dog.CheckIn("Rex", "Mix", 12, "Male", 10m, arrivalDate: DateTime.UtcNow);

    private static readonly DateTime T0 = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void AddPhoto_TheFirstBecomesTheDefault_AndSetsPhotoUrl()
    {
        var dog = NewDog();

        var photo = dog.AddPhoto("/a.jpg");

        Assert.True(photo.IsDefault);
        Assert.Equal("/a.jpg", dog.PhotoUrl);
    }

    [Fact]
    public void AddPhoto_LaterPhotosAreNotDefault_AndKeepPhotoUrl()
    {
        var dog = NewDog();
        dog.AddPhoto("/a.jpg");

        var second = dog.AddPhoto("/b.jpg");

        Assert.False(second.IsDefault);
        Assert.Equal("/a.jpg", dog.PhotoUrl);
    }

    [Fact]
    public void MakeDefault_MovesTheDefaultFlag_AndPhotoUrl()
    {
        var dog = NewDog();
        var first = dog.AddPhoto("/a.jpg");
        var second = dog.AddPhoto("/b.jpg");

        dog.MakeDefault(second);

        Assert.False(first.IsDefault);
        Assert.True(second.IsDefault);
        Assert.Equal("/b.jpg", dog.PhotoUrl);
    }

    [Fact]
    public void MakeDefault_OfAPhotoOfAnotherDog_Throws()
    {
        var stranger = NewDog().AddPhoto("/x.jpg");

        Assert.Throws<InvalidInputException>(() => NewDog().MakeDefault(stranger));
    }

    [Fact]
    public void RemovePhoto_OfTheDefault_PromotesTheNewestRemaining()
    {
        var dog = NewDog();
        var first = dog.AddPhoto("/a.jpg", T0);
        dog.AddPhoto("/b.jpg", T0.AddMinutes(1));
        var newest = dog.AddPhoto("/c.jpg", T0.AddMinutes(2));

        dog.RemovePhoto(first);

        Assert.True(newest.IsDefault);
        Assert.Equal("/c.jpg", dog.PhotoUrl);
        Assert.DoesNotContain(first, dog.Photos);
    }

    [Fact]
    public void RemovePhoto_OfANonDefault_LeavesTheDefaultAlone()
    {
        var dog = NewDog();
        var first = dog.AddPhoto("/a.jpg");
        var second = dog.AddPhoto("/b.jpg");

        dog.RemovePhoto(second);

        Assert.True(first.IsDefault);
        Assert.Equal("/a.jpg", dog.PhotoUrl);
    }

    [Fact]
    public void RemovePhoto_OfTheLastOne_ClearsPhotoUrl()
    {
        var dog = NewDog();
        var only = dog.AddPhoto("/a.jpg");

        dog.RemovePhoto(only);

        Assert.Null(dog.PhotoUrl);
    }
}
