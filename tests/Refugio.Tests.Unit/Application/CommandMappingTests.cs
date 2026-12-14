using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Tests.Application;

/// <summary>
/// HTTP requests are mapped into application commands once, by From(...). Each test builds a
/// request with distinct values and states the exact command expected, so a dropped or swapped
/// field fails. Route ids/dog ids passed to From must win over the body.
/// </summary>
public class CommandMappingTests
{
    private static readonly DateTime Day1 = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Day2 = Day1.AddDays(30);

    [Fact]
    public void CreateTask_From() =>
        Assert.Equal(new CreateTask("Walk", Day1, "notes", 7, "Park"),
            CreateTask.From(new CreateTaskRequest("Walk", Day1, "notes", 7, "Park")));

    [Fact]
    public void UpdateSettings_From() =>
        Assert.Equal(new UpdateSettings("Haven", "Main branch"),
            UpdateSettings.From(new UpdateSettingsRequest("Haven", "Main branch")));

    [Fact]
    public void ScheduleShelterEvent_From() =>
        Assert.Equal(new ScheduleShelterEvent("Walk", Day1, Day2, "Park", "desc", "Walk", 4),
            ScheduleShelterEvent.From(new CreateShelterEventRequest("Walk", Day1, Day2, "Park", "desc", "Walk", 4)));

    [Fact]
    public void UpdateShelterEvent_From_UsesTheRouteId() =>
        Assert.Equal(new UpdateShelterEvent(9, "Walk", Day1, Day2, "Park", "desc", "Walk", 4),
            UpdateShelterEvent.From(9, new UpdateShelterEventRequest(0, "Walk", Day1, Day2, "Park", "desc", "Walk", 4)));

    [Fact]
    public void CreateGoal_From() =>
        Assert.Equal(new CreateGoal("Van", "desc", 1000m, 250m, Day1),
            CreateGoal.From(new CreateGoalRequest("Van", "desc", 1000m, 250m, Day1)));

    [Fact]
    public void UpdateGoal_From_UsesTheRouteId() =>
        Assert.Equal(new UpdateGoal(9, "Van", "desc", 1000m, 250m, Day1),
            UpdateGoal.From(9, new UpdateGoalRequest(0, "Van", "desc", 1000m, 250m, Day1)));

    [Fact]
    public void RecordDonation_From() =>
        Assert.Equal(new RecordDonation("Ana", 50m, DonationCategory.Monthly, "notes", "12345678Z", Day1),
            RecordDonation.From(new CreateDonationRequest("Ana", 50m, DonationCategory.Monthly, "notes", "12345678Z", Day1)));

    [Fact]
    public void UpdateDonation_From_UsesTheRouteId() =>
        Assert.Equal(new UpdateDonation(9, "Ana", 50m, DonationCategory.Monthly, "notes", "12345678Z", Day1),
            UpdateDonation.From(9, new UpdateDonationRequest(0, "Ana", 50m, DonationCategory.Monthly, "notes", "12345678Z", Day1)));

    private static List<TaxLineRequest> TwoTaxLineRequests() => [new(21m, 100m, 21m), new(10m, 50m, 5m)];
    private static List<TaxLineInput> TwoTaxLineInputs() => [new(21m, 100m, 21m), new(10m, 50m, 5m)];

    // Lists compare by reference, so these compare structure.
    [Fact]
    public void RecordExpense_From_MapsTaxLines() =>
        Assert.Equivalent(new RecordExpense("Vet", 176m, ExpenseCategory.Medical, "notes", TwoTaxLineInputs(), Day1),
            RecordExpense.From(new CreateExpenseRequest("Vet", 176m, ExpenseCategory.Medical, "notes", TwoTaxLineRequests(), Day1)),
            strict: true);

    [Fact]
    public void UpdateExpense_From_UsesTheRouteId() =>
        Assert.Equivalent(new UpdateExpense(9, "Vet", 176m, ExpenseCategory.Medical, "notes", TwoTaxLineInputs(), Day1),
            UpdateExpense.From(9, new UpdateExpenseRequest(0, "Vet", 176m, ExpenseCategory.Medical, "notes", TwoTaxLineRequests(), Day1)),
            strict: true);

    // A missing list must stay missing, so the service still answers "Tax lines are required."
    [Fact]
    public void RecordExpense_From_KeepsMissingTaxLinesAsNull() =>
        Assert.Null(RecordExpense.From(new CreateExpenseRequest("Vet", 1m, ExpenseCategory.Medical, null, TaxLines: null)).TaxLines);

    [Fact]
    public void RegisterVolunteer_From() =>
        Assert.Equal(new RegisterVolunteer("Eve", "eve@t.com", "555", "Manager", "notes", true, "secret123", "es-ES"),
            RegisterVolunteer.From(new CreateVolunteerRequest("Eve", "eve@t.com", "555", "Manager", "notes", true, "secret123", "es-ES")));

    [Fact]
    public void UpdateVolunteer_From_UsesTheRouteId() =>
        Assert.Equal(new UpdateVolunteer(9, "Eve", "eve@t.com", "555", "Manager", "notes", true, VolunteerStatus.Pending, "newpass1", "es-ES"),
            UpdateVolunteer.From(9, new UpdateVolunteerRequest(0, "Eve", "eve@t.com", "555", "Manager", "notes", true, VolunteerStatus.Pending, "newpass1", "es-ES")));

    // Every fee field differs from its twin, so a pre/final swap would show.
    private static readonly AdoptionFees Fees = new(Day1, Day2, true, false, FeePaymentMethod.Bizum, FeePaymentMethod.Transfer);

    [Fact]
    public void SubmitAdoption_From_GroupsTheFees() =>
        Assert.Equal(new SubmitAdoption(3, "Ana", "ana@t.com", "555", AdoptionType.Foster, "notes", Fees),
            SubmitAdoption.From(new CreateAdoptionRequest(3, "Ana", "ana@t.com", "555", AdoptionType.Foster, "notes",
                Day1, Day2, true, false, FeePaymentMethod.Bizum, FeePaymentMethod.Transfer)));

    [Fact]
    public void UpdateAdoption_From_UsesTheRouteId() =>
        Assert.Equal(new UpdateAdoption(9, "Ana", "ana@t.com", "555", AdoptionType.Foster, AdoptionStatus.HomeCheck, "notes", Fees),
            UpdateAdoption.From(9, new UpdateAdoptionRequest(0, "Ana", "ana@t.com", "555", AdoptionType.Foster, AdoptionStatus.HomeCheck, "notes",
                Day1, Day2, true, false, FeePaymentMethod.Bizum, FeePaymentMethod.Transfer)));

    [Fact]
    public void ChangeAdoptionStatus_From_UsesTheRouteId() =>
        Assert.Equal(new ChangeAdoptionStatus(9, AdoptionStatus.Approved, "notes"),
            ChangeAdoptionStatus.From(9, new UpdateAdoptionStatusRequest(0, AdoptionStatus.Approved, "notes")));

    [Fact]
    public void CheckInDog_From() =>
        Assert.Equal(new CheckInDog("Rex", "Lab", 12, "Male", 10.5m, "/p.jpg", "calm", "notes", Day1),
            CheckInDog.From(new CreateDogRequest("Rex", "Lab", 12, "Male", 10.5m, "/p.jpg", "calm", "notes", Day1)));

    [Fact]
    public void UpdateDog_From_UsesTheRouteId() =>
        Assert.Equal(new UpdateDog(9, "Rex", "Lab", 12, "Male", DogStatus.Foster, 10.5m, "calm", "notes", Day1),
            UpdateDog.From(9, new UpdateDogRequest(0, "Rex", "Lab", 12, "Male", DogStatus.Foster, 10.5m, "calm", "notes", Day1)));

    [Fact]
    public void AddMedicalRecord_From_UsesTheRouteDogId() =>
        Assert.Equal(new AddMedicalRecord(9, "Dr. A", "Flu", "Rest", "notes", Day2, Day1),
            AddMedicalRecord.From(9, new CreateMedicalRecordRequest(0, "Dr. A", "Flu", "Rest", "notes", Day2, Day1)));

    [Fact]
    public void UpdateMedicalRecord_From_UsesTheRouteId() =>
        Assert.Equal(new UpdateMedicalRecord(9, "Dr. A", "Flu", "Rest", "notes", Day1, Day2),
            UpdateMedicalRecord.From(9, new UpdateMedicalRecordRequest(0, "Dr. A", "Flu", "Rest", "notes", Day1, Day2)));

    [Fact]
    public void AddMedication_From_UsesTheRouteDogId() =>
        Assert.Equal(new AddMedication(9, "Pill", "1mg", "Daily", Day1, Day2),
            AddMedication.From(9, new CreateMedicationRequest(0, "Pill", "1mg", "Daily", Day1, Day2)));

    [Fact]
    public void UpdateMedication_From_UsesTheRouteId() =>
        Assert.Equal(new UpdateMedication(9, "Pill", "1mg", "Daily", Day1, Day2, false),
            UpdateMedication.From(9, new UpdateMedicationRequest(0, "Pill", "1mg", "Daily", Day1, Day2, false)));
}