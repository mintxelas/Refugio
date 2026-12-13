using Refugio.Actors.Messages;
using Refugio.Application.Contracts;

namespace Refugio.Tests.Actors;

/// <summary>
/// Actor command messages carry their own flat fields. These round trips
/// (request -> message -> request) prove the two mappings drop or swap no field:
/// every value in each request is distinct, so a swap would show.
/// </summary>
public class MessageMappingTests
{
    private static readonly DateTime Day1 = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void CreateTask_RoundTrips()
    {
        var request = new CreateTaskRequest("Walk", Day1, "notes", 7, "Park");
        Assert.Equal(request, CreateTask.From(request).ToRequest());
    }

    [Fact]
    public void ScheduleShelterEvent_RoundTrips()
    {
        var request = new CreateShelterEventRequest("Walk", Day1, Day1.AddHours(1), "Park", "desc", "Walk", 4);
        Assert.Equal(request, ScheduleShelterEvent.From(request).ToRequest());
    }

    [Fact]
    public void UpdateShelterEvent_RoundTrips_WithTheRouteId()
    {
        var request = new UpdateShelterEventRequest(0, "Walk", Day1, Day1.AddHours(1), "Park", "desc", "Walk", 4);
        Assert.Equal(request with { Id = 9 }, UpdateShelterEvent.From(9, request).ToRequest());
    }

    [Fact]
    public void CreateGoal_RoundTrips()
    {
        var request = new CreateGoalRequest("Van", "desc", 1000m, 250m, Day1);
        Assert.Equal(request, CreateGoal.From(request).ToRequest());
    }

    [Fact]
    public void UpdateGoal_RoundTrips_WithTheRouteId()
    {
        var request = new UpdateGoalRequest(0, "Van", "desc", 1000m, 250m, Day1);
        Assert.Equal(request with { Id = 9 }, UpdateGoal.From(9, request).ToRequest());
    }

    [Fact]
    public void RecordDonation_RoundTrips()
    {
        var request = new CreateDonationRequest("Ana", 50m, Refugio.Domain.Entities.DonationCategory.Monthly, "notes", "12345678Z", Day1);
        Assert.Equal(request, RecordDonation.From(request).ToRequest());
    }

    [Fact]
    public void UpdateDonation_RoundTrips_WithTheRouteId()
    {
        var request = new UpdateDonationRequest(0, "Ana", 50m, Refugio.Domain.Entities.DonationCategory.Monthly, "notes", "12345678Z", Day1);
        Assert.Equal(request with { Id = 9 }, UpdateDonation.From(9, request).ToRequest());
    }

    private static List<TaxLineRequest> TwoTaxLines() => [new(21m, 100m, 21m), new(10m, 50m, 5m)];

    // Lists compare by reference, so these round trips compare structure.
    [Fact]
    public void RecordExpense_RoundTrips_IncludingTaxLines()
    {
        var request = new CreateExpenseRequest("Vet", 176m, Refugio.Domain.Entities.ExpenseCategory.Medical, "notes", TwoTaxLines(), Day1);
        Assert.Equivalent(request, RecordExpense.From(request).ToRequest(), strict: true);
    }

    [Fact]
    public void UpdateExpense_RoundTrips_WithTheRouteId()
    {
        var request = new UpdateExpenseRequest(0, "Vet", 176m, Refugio.Domain.Entities.ExpenseCategory.Medical, "notes", TwoTaxLines(), Day1);
        Assert.Equivalent(request with { Id = 9 }, UpdateExpense.From(9, request).ToRequest(), strict: true);
    }

    // A missing list must stay missing, so the service still answers "Tax lines are required."
    [Fact]
    public void RecordExpense_KeepsMissingTaxLinesAsNull()
    {
        var request = new CreateExpenseRequest("Vet", 1m, Refugio.Domain.Entities.ExpenseCategory.Medical, null, TaxLines: null);
        Assert.Null(RecordExpense.From(request).ToRequest().TaxLines);
    }

    [Fact]
    public void RegisterVolunteer_RoundTrips()
    {
        var request = new CreateVolunteerRequest("Eve", "eve@t.com", "555", "Manager", "notes", true, "secret123", "es-ES");
        Assert.Equal(request, RegisterVolunteer.From(request).ToRequest());
    }

    [Fact]
    public void UpdateVolunteer_RoundTrips_WithTheRouteId()
    {
        var request = new UpdateVolunteerRequest(0, "Eve", "eve@t.com", "555", "Manager", "notes", true,
            Refugio.Domain.Entities.VolunteerStatus.Pending, "newpass1", "es-ES");
        Assert.Equal(request with { Id = 9 }, UpdateVolunteer.From(9, request).ToRequest());
    }

    // Every fee field differs from its twin, so a pre/final swap would show.
    private static CreateAdoptionRequest FullAdoptionRequest() => new(
        3, "Ana", "ana@t.com", "555", Refugio.Domain.Entities.AdoptionType.Foster, "notes",
        Day1, Day1.AddDays(30), true, false,
        Refugio.Domain.Entities.FeePaymentMethod.Bizum, Refugio.Domain.Entities.FeePaymentMethod.Transfer);

    [Fact]
    public void SubmitAdoption_RoundTrips_IncludingFees()
    {
        var request = FullAdoptionRequest();
        Assert.Equal(request, SubmitAdoption.From(request).ToRequest());
    }

    [Fact]
    public void UpdateAdoption_RoundTrips_WithTheRouteId()
    {
        var request = new UpdateAdoptionRequest(
            0, "Ana", "ana@t.com", "555", Refugio.Domain.Entities.AdoptionType.Foster,
            Refugio.Domain.Entities.AdoptionStatus.HomeCheck, "notes",
            Day1, Day1.AddDays(30), true, false,
            Refugio.Domain.Entities.FeePaymentMethod.Bizum, Refugio.Domain.Entities.FeePaymentMethod.Transfer);
        Assert.Equal(request with { Id = 9 }, UpdateAdoption.From(9, request).ToRequest());
    }

    [Fact]
    public void ChangeAdoptionStatus_RoundTrips_WithTheRouteId()
    {
        var request = new UpdateAdoptionStatusRequest(0, Refugio.Domain.Entities.AdoptionStatus.Approved, "notes");
        Assert.Equal(request with { Id = 9 }, ChangeAdoptionStatus.From(9, request).ToRequest());
    }

    [Fact]
    public void CheckInDog_RoundTrips()
    {
        var request = new CreateDogRequest("Rex", "Lab", 12, "Male", 10.5m, "/p.jpg", "calm", "notes", Day1);
        Assert.Equal(request, CheckInDog.From(request).ToRequest());
    }

    [Fact]
    public void UpdateDog_RoundTrips_WithTheRouteId()
    {
        var request = new UpdateDogRequest(0, "Rex", "Lab", 12, "Male", Refugio.Domain.Entities.DogStatus.Foster, 10.5m, "calm", "notes", Day1);
        Assert.Equal(request with { Id = 9 }, UpdateDog.From(9, request).ToRequest());
    }

    [Fact]
    public void AddMedicalRecord_RoundTrips_WithTheRouteDogId()
    {
        var request = new CreateMedicalRecordRequest(0, "Dr. A", "Flu", "Rest", "notes", Day1.AddDays(7), Day1);
        Assert.Equal(request with { DogId = 9 }, AddMedicalRecord.From(9, request).ToRequest());
    }

    [Fact]
    public void UpdateMedicalRecord_RoundTrips_WithTheRouteId()
    {
        var request = new UpdateMedicalRecordRequest(0, "Dr. A", "Flu", "Rest", "notes", Day1, Day1.AddDays(7));
        Assert.Equal(request with { Id = 9 }, UpdateMedicalRecord.From(9, request).ToRequest());
    }

    [Fact]
    public void AddMedication_RoundTrips_WithTheRouteDogId()
    {
        var request = new CreateMedicationRequest(0, "Pill", "1mg", "Daily", Day1, Day1.AddDays(5));
        Assert.Equal(request with { DogId = 9 }, AddMedication.From(9, request).ToRequest());
    }

    [Fact]
    public void UpdateMedication_RoundTrips_WithTheRouteId()
    {
        var request = new UpdateMedicationRequest(0, "Pill", "1mg", "Daily", Day1, Day1.AddDays(5), false);
        Assert.Equal(request with { Id = 9 }, UpdateMedication.From(9, request).ToRequest());
    }

    [Fact]
    public void UpdateSettings_RoundTrips()
    {
        var request = new UpdateSettingsRequest("Haven", "Main branch");
        Assert.Equal(request, UpdateSettings.From(request).ToRequest());
    }
}