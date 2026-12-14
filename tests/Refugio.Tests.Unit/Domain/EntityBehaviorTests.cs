using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Events;
using Refugio.Domain.Helpers;

using Refugio.Infrastructure.Security;

namespace Refugio.Tests.Domain;

public class AdoptionBehaviorTests
{
    private static Adoption NewAdoption(string? email = "a@t.com")
        => Adoption.Submit(1, "Alice", email, null, AdoptionType.Adoption, null);

    [Fact]
    public void Submit_DefaultsToApplied_WithoutUpdatedAt()
    {
        var adoption = NewAdoption();
        Assert.Equal(AdoptionStatus.Applied, adoption.Status);
        Assert.Null(adoption.UpdatedAt);
        Assert.Empty(adoption.DequeueDomainEvents());
    }

    [Fact]
    public void ChangeStatus_SetsStatusAndUpdatedAt_AndRaisesEvent()
    {
        var adoption = NewAdoption();
        adoption.ChangeStatus(AdoptionStatus.Interview);

        Assert.Equal(AdoptionStatus.Interview, adoption.Status);
        Assert.NotNull(adoption.UpdatedAt);

        var events = adoption.DequeueDomainEvents();
        var statusChanged = Assert.IsType<AdoptionStatusChanged>(Assert.Single(events));
        Assert.Equal("Alice", statusChanged.ApplicantName);
        Assert.Equal("a@t.com", statusChanged.ApplicantEmail);
        Assert.Equal(AdoptionStatus.Interview, statusChanged.NewStatus);
    }

    [Fact]
    public void ChangeStatus_KeepsNotes_WhenNullPassed()
    {
        var adoption = Adoption.Submit(1, "Alice", null, null, AdoptionType.Adoption, "original");
        adoption.ChangeStatus(AdoptionStatus.Interview, null);
        Assert.Equal("original", adoption.Notes);
    }

    [Fact]
    public void UpdateDetails_RaisesEvent_WhenStatusChanges()
    {
        var adoption = NewAdoption();
        adoption.UpdateDetails("Bob", "b@t.com", null, AdoptionType.Foster, AdoptionStatus.Approved, "edited", null);
        Assert.Equal(AdoptionStatus.Approved, adoption.Status);
        var statusChanged = Assert.IsType<AdoptionStatusChanged>(Assert.Single(adoption.DequeueDomainEvents()));
        Assert.Equal("Bob", statusChanged.ApplicantName);
        Assert.Equal("b@t.com", statusChanged.ApplicantEmail);
        Assert.Equal(AdoptionStatus.Approved, statusChanged.NewStatus);
    }

    [Fact]
    public void UpdateDetails_DoesNotRaiseEvent_WhenStatusUnchanged()
    {
        var adoption = NewAdoption();
        adoption.UpdateDetails("Bob", "b@t.com", null, AdoptionType.Foster, adoption.Status, "edited", null);
        Assert.Empty(adoption.DequeueDomainEvents());
    }

    // The fee fields travel together as one parameter group.
    [Fact]
    public void Submit_WithFees_AppliesAllSixFields()
    {
        var fees = new AdoptionFees(
            PreAdoptionDate: new DateTime(2026, 1, 10),
            AdoptionDate: new DateTime(2026, 2, 15),
            PreAdoptionFeeCharged: true,
            AdoptionFeeCharged: true,
            PreAdoptionFeePaymentMethod: FeePaymentMethod.Bizum,
            AdoptionFeePaymentMethod: FeePaymentMethod.Transfer);

        var adoption = Adoption.Submit(1, "X", null, null, AdoptionType.Adoption, null, fees);

        Assert.Equal(new DateTime(2026, 1, 10), adoption.PreAdoptionDate);
        Assert.Equal(new DateTime(2026, 2, 15), adoption.AdoptionDate);
        Assert.True(adoption.PreAdoptionFeeCharged);
        Assert.True(adoption.AdoptionFeeCharged);
        Assert.Equal(FeePaymentMethod.Bizum, adoption.PreAdoptionFeePaymentMethod);
        Assert.Equal(FeePaymentMethod.Transfer, adoption.AdoptionFeePaymentMethod);
    }

    [Fact]
    public void DequeueDomainEvents_EmptiesTheQueue()
    {
        var adoption = NewAdoption();
        adoption.ChangeStatus(AdoptionStatus.Interview);
        Assert.Single(adoption.DequeueDomainEvents());
        Assert.Empty(adoption.DequeueDomainEvents());
    }

    [Theory]
    [InlineData(AdoptionStatus.Applied, AdoptionStatus.Interview)]
    [InlineData(AdoptionStatus.Interview, AdoptionStatus.HomeCheck)]
    [InlineData(AdoptionStatus.HomeCheck, AdoptionStatus.Approved)]
    [InlineData(AdoptionStatus.Approved, AdoptionStatus.Finalized)]
    [InlineData(AdoptionStatus.Finalized, AdoptionStatus.Finalized)]
    [InlineData(AdoptionStatus.Rejected, AdoptionStatus.Rejected)]
    public void NextStatus_FollowsPipeline(AdoptionStatus current, AdoptionStatus expected)
    {
        var adoption = Adoption.Submit(1, "X", null, null, AdoptionType.Adoption, null, status: current);
        Assert.Equal(expected, adoption.NextStatus());
    }

    [Theory]
    [InlineData(AdoptionStatus.Finalized, AdoptionStatus.Applied)]
    [InlineData(AdoptionStatus.Rejected, AdoptionStatus.Interview)]
    public void ChangeStatus_ThrowsWhenLeavingATerminalStatus(AdoptionStatus terminal, AdoptionStatus attempted)
    {
        var adoption = Adoption.Submit(1, "X", null, null, AdoptionType.Adoption, null, status: terminal);
        Assert.Throws<DomainRuleViolation>(() => adoption.ChangeStatus(attempted));
    }

    [Theory]
    [InlineData(AdoptionStatus.Applied)]
    [InlineData(AdoptionStatus.Finalized)]
    [InlineData(AdoptionStatus.Rejected)]
    public void ChangeStatus_ToTheSameStatus_IsANoOp(AdoptionStatus status)
    {
        var adoption = Adoption.Submit(1, "X", null, null, AdoptionType.Adoption, null, status: status);

        adoption.ChangeStatus(status);

        Assert.Equal(status, adoption.Status);
        Assert.Empty(adoption.DequeueDomainEvents());
        Assert.Null(adoption.UpdatedAt);
    }

    [Theory]
    [InlineData(AdoptionStatus.Finalized, AdoptionStatus.Applied)]
    [InlineData(AdoptionStatus.Rejected, AdoptionStatus.Interview)]
    public void UpdateDetails_ThrowsWhenLeavingATerminalStatus(AdoptionStatus terminal, AdoptionStatus attempted)
    {
        var adoption = Adoption.Submit(1, "X", null, null, AdoptionType.Adoption, null, status: terminal);
        Assert.Throws<DomainRuleViolation>(() =>
            adoption.UpdateDetails("X", null, null, AdoptionType.Adoption, attempted, null, null));
        Assert.Equal(terminal, adoption.Status);
    }

    [Fact]
    public void UpdateDetails_OnTerminalAdoption_KeepingStatus_EditsSilently()
    {
        var adoption = Adoption.Submit(1, "X", null, null, AdoptionType.Adoption, null, status: AdoptionStatus.Finalized);
        adoption.UpdateDetails("X", null, null, AdoptionType.Adoption, AdoptionStatus.Finalized, "late note", null);
        Assert.Equal("late note", adoption.Notes);
        Assert.Empty(adoption.DequeueDomainEvents());
    }

    // F23: FinalizedAt is set once, when the status enters Finalized.
    [Fact]
    public void ChangeStatus_ToFinalized_SetsFinalizedAt_AndLaterEditsKeepIt()
    {
        var adoption = NewAdoption();
        adoption.ChangeStatus(AdoptionStatus.Finalized);
        var finalizedAt = adoption.FinalizedAt;
        Assert.NotNull(finalizedAt);

        adoption.UpdateDetails("Alice", null, null, AdoptionType.Adoption, AdoptionStatus.Finalized, "late note", null);

        Assert.Equal(finalizedAt, adoption.FinalizedAt);
    }

    [Fact]
    public void UpdateDetails_IntoFinalized_SetsFinalizedAt()
    {
        var adoption = NewAdoption();
        adoption.UpdateDetails("Alice", null, null, AdoptionType.Adoption, AdoptionStatus.Finalized, null, null);
        Assert.NotNull(adoption.FinalizedAt);
    }

    [Fact]
    public void Submit_AsFinalized_SetsFinalizedAtToCreatedAt()
    {
        var createdAt = new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        var adoption = Adoption.Submit(1, "X", null, null, AdoptionType.Adoption, null, status: AdoptionStatus.Finalized, createdAt: createdAt);
        Assert.Equal(createdAt, adoption.FinalizedAt);
    }

    [Fact]
    public void NonFinalizedAdoption_HasNoFinalizedAt()
    {
        var adoption = NewAdoption();
        adoption.ChangeStatus(AdoptionStatus.Approved);
        Assert.Null(adoption.FinalizedAt);
    }

    [Fact]
    public void ChangeStatus_AllowsSkippingStepsBetweenNonTerminalStatuses()
    {
        var adoption = NewAdoption();
        adoption.ChangeStatus(AdoptionStatus.Approved);
        Assert.Equal(AdoptionStatus.Approved, adoption.Status);
    }
}

public class VolunteerBehaviorTests
{
    private readonly Pbkdf2PasswordHasher hasher = new();

    [Fact]
    public void Register_WithLogin_HashesPassword()
    {
        var volunteer = Volunteer.Register(hasher, "Eve", "eve@t.com", null, Roles.Manager, null, canLogin: true, password: "secret123");
        Assert.True(volunteer.CanLogin);
        Assert.True(volunteer.VerifyPassword("secret123", hasher));
        Assert.False(volunteer.VerifyPassword("wrong", hasher));
    }

    [Fact]
    public void Register_WithoutLogin_HasNoHashOrLanguage()
    {
        var volunteer = Volunteer.Register(hasher, "Dave", "dave@t.com", null, Roles.Volunteer, null,
            canLogin: false, password: "ignored", preferredLanguage: "es-ES");
        Assert.False(volunteer.CanLogin);
        Assert.Null(volunteer.PasswordHash);
        Assert.Null(volunteer.PreferredLanguage);
    }

    [Fact]
    public void Update_DisablingLogin_ClearsHashAndLanguage()
    {
        var volunteer = Volunteer.Register(hasher, "Eve", "eve@t.com", null, Roles.Manager, null,
            canLogin: true, password: "secret123", preferredLanguage: "pt-BR");
        volunteer.Update(hasher, "Eve", "eve@t.com", null, Roles.Manager, null, VolunteerStatus.Active, canLogin: false);
        Assert.Null(volunteer.PasswordHash);
        Assert.Null(volunteer.PreferredLanguage);
    }

    [Fact]
    public void ChangePassword_FailsOnWrongCurrent_SucceedsOnRight()
    {
        var volunteer = Volunteer.Register(hasher, "Eve", "eve@t.com", null, Roles.Manager, null, canLogin: true, password: "oldpass");
        Assert.False(volunteer.ChangePassword("wrong", "newpass", hasher));
        Assert.True(volunteer.VerifyPassword("oldpass", hasher));
        Assert.True(volunteer.ChangePassword("oldpass", "newpass", hasher));
        Assert.True(volunteer.VerifyPassword("newpass", hasher));
    }

    [Fact]
    public void ChangePassword_WithShortNewPassword_ThrowsAndKeepsOld()
    {
        var volunteer = Volunteer.Register(hasher, "Eve", "eve@t.com", null, Roles.Manager, null, canLogin: true, password: "oldpass");
        Assert.Throws<InvalidInputException>(() => volunteer.ChangePassword("oldpass", "12345", hasher));
        Assert.True(volunteer.VerifyPassword("oldpass", hasher));
    }

    // Register and Update share one credentials rule: no login without a password.
    [Fact]
    public void Register_EnablingLogin_WithoutPassword_Throws()
        => Assert.Throws<InvalidInputException>(() =>
            Volunteer.Register(hasher, "Eve", "eve@t.com", null, Roles.Manager, null, canLogin: true));

    [Fact]
    public void ChangeRole_WithUnknownRole_Throws()
    {
        var volunteer = Volunteer.Register(hasher, "Eve", "eve@t.com", null, Roles.Volunteer, null);
        Assert.Throws<InvalidInputException>(() => volunteer.ChangeRole("Boss"));
        Assert.Equal(Roles.Volunteer, volunteer.Role);
    }

    [Fact]
    public void Update_EnablingLogin_WithoutAnyPassword_Throws()
    {
        var volunteer = Volunteer.Register(hasher, "Eve", "eve@t.com", null, Roles.Volunteer, null);
        Assert.Throws<InvalidInputException>(() =>
            volunteer.Update(hasher, "Eve", "eve@t.com", null, Roles.Volunteer, null, VolunteerStatus.Active, canLogin: true));
        Assert.False(volunteer.CanLogin);
    }

    [Fact]
    public void Update_KeepingLogin_WithoutNewPassword_KeepsTheHash()
    {
        var volunteer = Volunteer.Register(hasher, "Eve", "eve@t.com", null, Roles.Volunteer, null, canLogin: true, password: "secret123");
        volunteer.Update(hasher, "Eve", "eve@t.com", null, Roles.Volunteer, null, VolunteerStatus.Active, canLogin: true);
        Assert.True(volunteer.VerifyPassword("secret123", hasher));
    }

    [Fact]
    public void Register_WithShortPassword_Throws()
        => Assert.Throws<InvalidInputException>(() =>
            Volunteer.Register(hasher, "Eve", "eve@t.com", null, Roles.Manager, null, canLogin: true, password: "x"));

    [Fact]
    public void Update_WithShortNewPassword_Throws()
    {
        var volunteer = Volunteer.Register(hasher, "Eve", "eve@t.com", null, Roles.Manager, null, canLogin: true, password: "secret123");
        Assert.Throws<InvalidInputException>(() =>
            volunteer.Update(hasher, "Eve", "eve@t.com", null, Roles.Manager, null, VolunteerStatus.Active, canLogin: true, newPassword: "12345"));
    }

    [Fact]
    public void Register_And_Update_StoreEmailLowerCase()
    {
        var volunteer = Volunteer.Register(hasher, "Eve", " Eve@T.com ", null, Roles.Manager, null);
        Assert.Equal("eve@t.com", volunteer.Email);
        volunteer.Update(hasher, "Eve", "EVE@Other.org", null, Roles.Manager, null, VolunteerStatus.Active, canLogin: false);
        Assert.Equal("eve@other.org", volunteer.Email);
    }
}

public class MiscBehaviorTests
{
    [Fact]
    public void Medication_Deactivate_SetsIsActiveFalse()
    {
        var medication = Medication.Create(1, "Pill", "1mg", "Daily", DateTime.UtcNow, null);
        Assert.True(medication.IsActive);
        medication.Deactivate();
        Assert.False(medication.IsActive);
    }

    [Fact]
    public void Entity_Restore_ClearsDeletedAt()
    {
        var dog = Dog.CheckIn("Rex", "Lab", 12, "M", 10m, arrivalDate: DateTime.UtcNow);
        dog.DeletedAt = DateTime.UtcNow;
        dog.Restore();
        Assert.Null(dog.DeletedAt);
    }

    [Fact]
    public void ShelterTask_Complete_SetsFlag()
    {
        var task = ShelterTask.Create("Feed", DateTime.UtcNow);
        Assert.False(task.IsCompleted);
        task.Complete();
        Assert.True(task.IsCompleted);
    }

    [Fact]
    public void Dog_CheckIn_DefaultsToAvailable_AndKeepsArrivalDate()
    {
        var arrival = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        var dog = Dog.CheckIn("Rex", "Lab", 12, "M", 10m, arrivalDate: arrival);
        Assert.Equal(DogStatus.Available, dog.Status);
        Assert.Equal(arrival, dog.ArrivalDate);
    }

    // F17: the arrival date is mandatory (dog-date-of-entry spec).
    [Fact]
    public void Dog_CheckIn_WithoutArrivalDate_Throws()
    {
        Assert.Throws<InvalidInputException>(() => Dog.CheckIn("Rex", "Lab", 12, "M", 10m));
        Assert.Throws<InvalidInputException>(() => Dog.CheckIn("Rex", "Lab", 12, "M", 10m, arrivalDate: default(DateTime)));
    }

    [Fact]
    public void Dog_UpdateDetails_WithoutArrivalDate_Throws()
    {
        var dog = Dog.CheckIn("Rex", "Lab", 12, "M", 10m, arrivalDate: new DateTime(2025, 4, 15));
        Assert.Throws<InvalidInputException>(() =>
            dog.UpdateDetails("Rex", "Lab", 12, "M", DogStatus.Available, 10m, null, null, default(DateTime?)));
        Assert.Throws<InvalidInputException>(() =>
            dog.UpdateDetails("Rex", "Lab", 12, "M", DogStatus.Available, 10m, null, null, default(DateTime)));
        Assert.Equal(new DateTime(2025, 4, 15), dog.ArrivalDate);
    }

    [Fact]
    public void Donation_Record_RejectsNegativeAmount() =>
        Assert.Throws<InvalidInputException>(() => Donation.Record("Alice", -10m, DonationCategory.OneTime));

    [Fact]
    public void Donation_Update_RejectsNegativeAmount()
    {
        var donation = Donation.Record("Alice", 10m, DonationCategory.OneTime);
        Assert.Throws<InvalidInputException>(() => donation.Update("Alice", -10m, DonationCategory.OneTime, null, null, null));
    }

    [Fact]
    public void Expense_Record_RejectsNegativeAmount() =>
        Assert.Throws<InvalidInputException>(() =>
            Expense.Record("Food", -10m, ExpenseCategory.Food, [new TaxLineInput(21m, -10m, -2.1m)]));

    [Fact]
    public void Goal_Create_RejectsNegativeTargetOrCurrentAmount()
    {
        Assert.Throws<InvalidInputException>(() => Goal.Create("Roof", null, -100m, 0m));
        Assert.Throws<InvalidInputException>(() => Goal.Create("Roof", null, 100m, -1m));
    }
}

// F22: an end date before its start date is refused.
public class DateOrderBehaviorTests
{
    private static readonly DateTime Start = new(2026, 5, 10, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void ShelterEvent_EndBeforeStart_Throws()
    {
        Assert.Throws<InvalidInputException>(() => ShelterEvent.Schedule("E", Start, Start.AddHours(-1)));
        var ev = ShelterEvent.Schedule("E", Start, Start.AddHours(1));
        Assert.Throws<InvalidInputException>(() => ev.Update("E", Start, Start.AddDays(-2), null, null, "General", null));
    }

    [Fact]
    public void Medication_EndBeforeStart_Throws()
    {
        Assert.Throws<InvalidInputException>(() => Medication.Create(1, "M", "1", "daily", Start, Start.AddDays(-1)));
        var med = Medication.Create(1, "M", "1", "daily", Start, null);
        Assert.Throws<InvalidInputException>(() => med.Update("M", "1", "daily", Start, Start.AddDays(-1), true));
    }

    [Fact]
    public void Medication_EndingTheDayItStarts_IsAllowed()
        => Assert.Equal(Start, Medication.Create(1, "M", "1", "daily", Start, Start).EndDate);

    [Fact]
    public void Goal_DeadlineBeforeCreation_Throws()
    {
        Assert.Throws<InvalidInputException>(() => Goal.Create("G", null, 100m, 0m, deadline: Start.AddDays(-1), createdAt: Start));
        var goal = Goal.Create("G", null, 100m, 0m, deadline: Start.AddDays(30), createdAt: Start);
        Assert.Throws<InvalidInputException>(() => goal.Update("G", null, 100m, 0m, Start.AddDays(-1)));
    }

    [Fact]
    public void Goal_DeadlineOnCreationDay_IsAllowed()
        => Assert.NotNull(Goal.Create("G", null, 100m, 0m, deadline: Start.Date, createdAt: Start).Deadline);
}
