using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Refugio.Application.Contracts;
using Refugio.Infrastructure.Data;

namespace Refugio.Tests.Integration;

/// <summary>
/// Regression tests for the bugs found in the inconsistency review (F01 to F26).
/// Each test started as a proof that passed while the bug existed, then was flipped.
/// </summary>
public class ReviewFixTests : IClassFixture<ShelterWebFactory>, IAsyncLifetime
{
    private static readonly JsonSerializerOptions J = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ShelterWebFactory _f;
    private HttpClient _m = null!;

    public ReviewFixTests(ShelterWebFactory f) { _f = f; }
    public async Task InitializeAsync() => _m = await _f.CreateAuthenticatedClientAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private static int Id(string json) => JsonDocument.Parse(json).RootElement.GetProperty("id").GetInt32();

    private static readonly byte[] Png =
    {
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
        0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01, 0x08, 0x02, 0x00, 0x00, 0x00, 0x90, 0x77, 0x53,
        0xDE, 0x00, 0x00, 0x00, 0x0C, 0x49, 0x44, 0x41, 0x54, 0x08, 0xD7, 0x63, 0xF8, 0xCF, 0xC0, 0x00,
        0x00, 0x00, 0x02, 0x00, 0x01, 0xE2, 0x21, 0xBC, 0x33, 0x00, 0x00, 0x00, 0x00, 0x49, 0x45, 0x4E,
        0x44, 0xAE, 0x42, 0x60, 0x82
    };

    private static MultipartFormDataContent Upload(string field, byte[] bytes, string name)
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        content.Add(file, field, name);
        return content;
    }

    private async Task<int> ExpenseAsync(string description = "Review expense")
    {
        var r = await _m.PostAsJsonAsync("/api/expenses", new
        {
            description, amount = 121m, category = "Medical", notes = (string?)null,
            taxLines = new[] { new { ivaRate = 21m, taxBase = 100m, ivaAmount = 21m } }
        });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return Id(await r.Content.ReadAsStringAsync());
    }

    /// <summary>Uploads one photo to a gallery and returns the new photo's id.</summary>
    private async Task<int> GalleryPhotoAsync(string galleryUrl)
    {
        Assert.Equal(HttpStatusCode.OK, (await _m.PostAsync($"{galleryUrl}/upload", Upload("Photos", Png, "a.png"))).StatusCode);
        var photos = await _m.GetFromJsonAsync<List<JsonElement>>(galleryUrl);
        return photos!.Last().GetProperty("id").GetInt32();
    }

    private async Task<int> DogAsync(string name = "ReviewDog")
    {
        var r = await _m.PostAsJsonAsync("/api/dogs", new
        {
            Name = name, Breed = "Mix", AgeMonths = 12, Gender = "Male", WeightKg = 10m,
            Traits = (string?)null, Notes = (string?)null, ArrivalDate = DateTime.UtcNow
        });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return Id(await r.Content.ReadAsStringAsync());
    }

    private async Task<int> AdoptionAsync(int dogId)
    {
        var r = await _m.PostAsJsonAsync("/api/adoptions", new
        {
            DogId = dogId, ApplicantName = "Ana", ApplicantEmail = "ana@example.com",
            ApplicantPhone = (string?)null, Type = "Adoption", Notes = (string?)null
        });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return Id(await r.Content.ReadAsStringAsync());
    }

    private async Task FinalizeAsync(int adoptionId)
    {
        for (var i = 0; i < 4; i++)
            Assert.Equal(HttpStatusCode.OK, (await _m.PostAsync($"/api/adoptions/{adoptionId}/advance", null)).StatusCode);
        var a = await _m.GetFromJsonAsync<AdoptionDto>($"/api/adoptions/{adoptionId}", J);
        Assert.Equal("Finalized", a!.Status.ToString());
    }

    private HttpClient Anon() => _f.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private async Task<HttpClient> VolunteerClientAsync(string email)
    {
        var r = await _m.PostAsJsonAsync("/api/volunteers", new
        {
            Name = "Vol", Email = email, Phone = (string?)null, Role = "Volunteer", Notes = (string?)null,
            CanLogin = true, Password = "volpass123"
        });
        Assert.True(r.IsSuccessStatusCode, await r.Content.ReadAsStringAsync());
        var c = Anon();
        await ShelterWebFactory.AttachCsrfTokenAsync(c);
        var login = await c.PostAsJsonAsync("/api/auth/login", new { email, password = "volpass123" });
        Assert.True(login.IsSuccessStatusCode);
        await ShelterWebFactory.AttachCsrfTokenAsync(c);
        return c;
    }

    private Task<HttpClient> NewVolunteerClientAsync() => VolunteerClientAsync($"vol-{Guid.NewGuid():N}@x.org");

    private async Task<int> MedicalRecordAsync(int dogId)
    {
        var r = await _m.PostAsJsonAsync($"/api/dogs/{dogId}/medical", new
        {
            DogId = dogId, VetName = "Vet", Diagnosis = "Check", Treatment = "Rest",
            Notes = (string?)null, NextVisitDate = (DateTime?)null
        });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return Id(await r.Content.ReadAsStringAsync());
    }

    // F02 (P15, adoption part): status changes and full edits are manager actions; volunteers may still submit.
    [Fact]
    public async Task F02_Volunteer_CannotChangeAdoptionStatus()
    {
        var aId = await AdoptionAsync(await DogAsync());
        var vol = await NewVolunteerClientAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await vol.PostAsync($"/api/adoptions/{aId}/reject", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await vol.PostAsync($"/api/adoptions/{aId}/advance", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await vol.PutAsJsonAsync($"/api/adoptions/{aId}/status",
            new { Id = aId, NewStatus = "Rejected", Notes = (string?)null })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await vol.PutAsJsonAsync($"/api/adoptions/{aId}", new
        {
            Id = aId, ApplicantName = "Ana", ApplicantEmail = "ana@example.com", ApplicantPhone = (string?)null,
            Type = "Adoption", Status = "Rejected", Notes = (string?)null
        })).StatusCode);

        var a = await _m.GetFromJsonAsync<AdoptionDto>($"/api/adoptions/{aId}", J);
        Assert.Equal("Applied", a!.Status.ToString());

        var submit = await vol.PostAsJsonAsync("/api/adoptions", new { DogId = a.DogId, ApplicantName = "Vol app", Type = "Adoption" });
        Assert.Equal(HttpStatusCode.Created, submit.StatusCode);
    }

    // F03 (P16): volunteer contact data and CSV exports are for managers only.
    [Theory]
    [InlineData("/api/volunteers")]
    [InlineData("/api/volunteers/paged")]
    [InlineData("/api/volunteers/1")]
    [InlineData("/api/export/donations")]
    [InlineData("/api/export/expenses")]
    [InlineData("/api/export/adoptions")]
    public async Task F03_Volunteer_CannotReadContactDataOrExports(string url)
    {
        var vol = await NewVolunteerClientAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await vol.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _m.GetAsync(url)).StatusCode);
    }

    // A donor's tax ID is for managers only, and a volunteer's edit must not wipe it.
    [Fact]
    public async Task Volunteer_NeverSeesDonorTaxId_AndEditingKeepsIt()
    {
        const string taxId = "B-SECRET-1";
        var created = await _m.PostAsJsonAsync("/api/donations",
            new { DonorName = "Taxed donor", Amount = 10m, Category = "OneTime", TaxId = taxId });
        var id = Id(await created.Content.ReadAsStringAsync());
        var vol = await NewVolunteerClientAsync();

        foreach (var url in new[] { "/api/donations", "/api/donations/paged", $"/api/donations/{id}" })
        {
            Assert.DoesNotContain(taxId, await vol.GetStringAsync(url));
            Assert.Contains(taxId, await _m.GetStringAsync(url));
        }

        var edit = await vol.PutAsJsonAsync($"/api/donations/{id}",
            new { DonorName = "Taxed donor", Amount = 12m, Category = "OneTime", TaxId = (string?)null });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        Assert.DoesNotContain(taxId, await edit.Content.ReadAsStringAsync());
        Assert.Contains(taxId, await _m.GetStringAsync($"/api/donations/{id}"));
    }

    // A task names its assignee but carries none of their contact data.
    [Fact]
    public async Task Tasks_NameTheAssignee_WithoutContactData()
    {
        var created = await _m.PostAsJsonAsync("/api/tasks", new
        {
            Title = "Walk the dogs", DueDateTime = DateTime.UtcNow, Notes = (string?)null,
            AssignedVolunteerId = 1, Location = (string?)null
        });
        var id = Id(await created.Content.ReadAsStringAsync());
        var vol = await NewVolunteerClientAsync();

        var tasks = await vol.GetFromJsonAsync<List<JsonElement>>("/api/tasks");
        var assignee = tasks!.Single(t => t.GetProperty("id").GetInt32() == id).GetProperty("assignedVolunteer");

        Assert.Equal(new[] { "id", "name" }, assignee.EnumerateObject().Select(p => p.Name).ToArray());
    }

    private async Task<int> MedicationAsync(int dogId, DateTime? endDate = null)
    {
        var r = await _m.PostAsJsonAsync($"/api/dogs/{dogId}/medications", new
        {
            DogId = dogId, Name = "Pill", Dosage = "1", Frequency = "daily",
            StartDate = DateTime.UtcNow.AddDays(-5), EndDate = endDate
        });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return Id(await r.Content.ReadAsStringAsync());
    }

    private string WebRootFile(string url)
    {
        var env = _f.Services.GetRequiredService<IWebHostEnvironment>();
        return Path.Combine(env.WebRootPath, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
    }

    private async Task<int> RowsForDogAsync(int dogId)
    {
        using var scope = _f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShelterDbContext>();
        return await db.Dogs.IgnoreQueryFilters().CountAsync(d => d.Id == dogId)
             + await db.DogPhotos.IgnoreQueryFilters().CountAsync(p => p.DogId == dogId)
             + await db.MedicalRecords.IgnoreQueryFilters().CountAsync(r => r.DogId == dogId)
             + await db.Medications.IgnoreQueryFilters().CountAsync(m => m.DogId == dogId)
             + await db.Adoptions.IgnoreQueryFilters().CountAsync(a => a.DogId == dogId);
    }

    // Decision 7: purging a dog purges its soft-deleted children, their rows and their files.
    [Fact]
    public async Task PurgeDog_PurgesChildrenRowsAndFiles()
    {
        var dogId = await DogAsync();
        var aId = await AdoptionAsync(dogId);
        await GalleryPhotoAsync($"/api/dogs/{dogId}/photos");
        var urls = (await _m.GetFromJsonAsync<List<JsonElement>>($"/api/dogs/{dogId}/photos"))!
            .Select(p => p.GetProperty("url").GetString()!).ToList();
        Assert.All(urls, u => Assert.True(File.Exists(WebRootFile(u)), u));
        var recId = await MedicalRecordAsync(dogId);
        var medId = await MedicationAsync(dogId);
        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/adoptions/{aId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/medical/{recId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/medications/{medId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/dogs/{dogId}")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await _m.PostAsync($"/api/dogs/{dogId}/purge", null)).StatusCode);

        Assert.Equal(0, await RowsForDogAsync(dogId));
        Assert.All(urls, u => Assert.False(File.Exists(WebRootFile(u)), u));
    }

    // F18 (P10): an invalid logo upload keeps the current logo file.
    [Fact]
    public async Task F18_InvalidLogo_KeepsCurrentLogo()
    {
        Assert.Equal(HttpStatusCode.OK, (await _m.PostAsync("/api/settings/logo/upload", Upload("Logo", Png, "l.png"))).StatusCode);
        var logo = WebRootFile("/branding/logo.png");

        var bad = await _m.PostAsync("/api/settings/logo/upload", Upload("Logo", "garbage"u8.ToArray(), "bad.png"));

        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        Assert.True(File.Exists(logo));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(logo)!, "upload-*.tmp"));
    }

    // F12 (P04): an illegal transition is a domain rule violation and answers 409 with problem details.
    [Fact]
    public async Task F12_IllegalTransition_Answers409()
    {
        var aId = await AdoptionAsync(await DogAsync());
        await FinalizeAsync(aId);

        var put = await _m.PutAsJsonAsync($"/api/adoptions/{aId}/status",
            new { Id = aId, NewStatus = "Applied", Notes = (string?)null });
        Assert.Equal(HttpStatusCode.Conflict, put.StatusCode);
        Assert.Equal("application/problem+json", put.Content.Headers.ContentType?.MediaType);

        var reject = await _m.PostAsync($"/api/adoptions/{aId}/reject", null);
        Assert.Equal(HttpStatusCode.Conflict, reject.StatusCode);
    }

    // F19 (P09): a photo upload to a missing parent answers 404 and writes no files.
    [Theory]
    [InlineData("/api/dogs/987654/photos/upload", "Photos", "/photos/dogs/987654")]
    [InlineData("/api/expenses/987654/photos/upload", "Photos", "/photos/finance/expenses/987654")]
    public async Task F19_UploadToMissingParent_Answers404_WritesNoFiles(string url, string field, string dir)
    {
        var r = await _m.PostAsync(url, Upload(field, Png, "a.png"));

        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
        Assert.False(Directory.Exists(WebRootFile(dir)));
    }

    private async Task<DateTime> DateOfAsync(string url) =>
        JsonDocument.Parse(await _m.GetStringAsync(url)).RootElement.GetProperty("date").GetDateTime();

    // F25: the SPA sends a date-only string from its date input.
    [Fact]
    public async Task F25_Donation_AcceptsDateOnlyString()
    {
        var d = await _m.PostAsJsonAsync("/api/donations", new { donorName = "DateOnly", amount = 10m, category = "OneTime", notes = (string?)null, date = "2025-03-01" });
        Assert.Equal(HttpStatusCode.Created, d.StatusCode);
        Assert.Equal(new DateTime(2025, 3, 1), await DateOfAsync($"/api/donations/{Id(await d.Content.ReadAsStringAsync())}"));
    }

    // F01: gallery photo deletion is a manager action. The policy runs before the handler,
    // so any id proves the wiring; a manager asking for a missing photo gets 404.
    [Theory]
    [InlineData("dogs")]
    [InlineData("expenses")]
    public async Task F01_PhotoDelete_IsForManagers_AndAnswers404ForAMissingPhoto(string area)
    {
        var url = $"/api/{area}/photos/999999/delete";

        Assert.Equal(HttpStatusCode.Forbidden, (await (await NewVolunteerClientAsync()).PostAsync(url, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _m.PostAsync(url, null)).StatusCode);
    }

    // F46: the retired photo fields are gone from the wire contract.
    [Fact]
    public async Task F46_RetiredPhotoFields_AreNotInTheContract()
    {
        var aId = await AdoptionAsync(await DogAsync());

        var adoption = await _m.GetFromJsonAsync<JsonElement>($"/api/adoptions/{aId}");
        var volunteers = await _m.GetFromJsonAsync<List<JsonElement>>("/api/volunteers");

        Assert.False(adoption.TryGetProperty("photos", out _));
        Assert.NotEmpty(volunteers!);
        Assert.All(volunteers!, v => Assert.False(v.TryGetProperty("photoUrl", out _)));
    }

    // F07: every restore and purge endpoint answers 404 for an id that does not exist.
    [Theory]
    [InlineData("dogs")]
    [InlineData("medical")]
    [InlineData("medications")]
    [InlineData("adoptions")]
    [InlineData("donations")]
    [InlineData("expenses")]
    [InlineData("goals")]
    [InlineData("volunteers")]
    public async Task F07_RestoreAndPurge_OfAMissingRecord_Answer404(string area)
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _m.PostAsync($"/api/{area}/999999/restore", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _m.PostAsync($"/api/{area}/999999/purge", null)).StatusCode);
    }

    // F30: DELETE soft-deletes a medication like every other record; ending a course is a separate action.
    [Fact]
    public async Task F30_Medication_DeleteSoftDeletes_AndDeactivateEndsTheCourse()
    {
        var dogId = await DogAsync();
        var kept = await MedicationAsync(dogId);
        var gone = await MedicationAsync(dogId);

        Assert.Equal(HttpStatusCode.NoContent, (await _m.PostAsync($"/api/medications/{kept}/deactivate", null)).StatusCode);
        var course = await _m.GetFromJsonAsync<MedicationDto>($"/api/medications/{kept}", J);
        Assert.False(course!.IsActive);

        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/medications/{gone}")).StatusCode);
        var deleted = await _m.GetFromJsonAsync<List<MedicationDto>>("/api/medications/deleted", J);
        Assert.Contains(deleted!, m => m.Id == gone);
    }
}
