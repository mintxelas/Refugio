using Refugio.Domain.Common;
using Refugio.Domain.Entities;

namespace Refugio.Tests.Unit.Domain;

/// <summary>Events and tasks are deleted for good, so they carry no soft-delete state.</summary>
public class HardDeleteEntityTests
{
    [Theory]
    [InlineData(typeof(ShelterEvent))]
    [InlineData(typeof(ShelterTask))]
    public void EventsAndTasks_AreNotSoftDeletable(Type entity)
        => Assert.False(typeof(ISoftDeletable).IsAssignableFrom(entity));

    [Theory]
    [InlineData(typeof(Dog))]
    [InlineData(typeof(Adoption))]
    [InlineData(typeof(Volunteer))]
    [InlineData(typeof(Donation))]
    public void OtherAggregates_StayRecoverable(Type entity)
        => Assert.True(typeof(ISoftDeletable).IsAssignableFrom(entity));
}
