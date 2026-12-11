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
            taxLines = new[] { new { ivaPercent = 21m, @base = 100m, importe = 21m } }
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

    private async Task<bool> PhotoExistsAsync(string galleryUrl, int photoId)
        => (await _m.GetFromJsonAsync<List<JsonElement>>(galleryUrl))!.Any(p => p.GetProperty("id").GetInt32() == photoId);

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
            Assert.Equal(HttpStatusCode.Found, (await _m.PostAsync($"/api/adoptions/{adoptionId}/advance", null)).StatusCode);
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

    // F20 (P08): the API answers 401 to anonymous callers and 403 to forbidden ones, never 302.
    [Fact]
    public async Task F20_Api_Answers401And403()
    {
        var anon = await Anon().GetAsync("/api/volunteers");
        Assert.Equal(HttpStatusCode.Unauthorized, anon.StatusCode);
        var vol = await NewVolunteerClientAsync();
        var forbidden = await vol.DeleteAsync("/api/dogs/1");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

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

    // F07: restore answers 409 when the parent-liveness guard refuses, 204 on success, 404 when missing.
    [Fact]
    public async Task F07_RestoreMedicalRecord_OfDeletedDog_Answers409()
    {
        var dogId = await DogAsync();
        var recId = await MedicalRecordAsync(dogId);
        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/medical/{recId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/dogs/{dogId}")).StatusCode);

        var refused = await _m.PostAsync($"/api/medical/{recId}/restore", null);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await _m.PostAsync($"/api/dogs/{dogId}/restore", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _m.PostAsync($"/api/medical/{recId}/restore", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _m.PostAsync($"/api/medical/{recId}/restore", null)).StatusCode);
    }

    // F01 (P15, photo part): a volunteer cannot permanently delete gallery photos.
    [Theory]
    [InlineData("dogs")]
    [InlineData("expenses")]
    [InlineData("adoptions")]
    public async Task F01_Volunteer_CannotDeletePhotos(string area)
    {
        var dogId = await DogAsync();
        var parentId = area switch
        {
            "dogs" => dogId,
            "expenses" => await ExpenseAsync(),
            _ => await AdoptionAsync(dogId),
        };
        var gallery = $"/api/{area}/{parentId}/photos";
        var photoId = await GalleryPhotoAsync(gallery);

        var vol = await NewVolunteerClientAsync();
        var r = await vol.PostAsync($"/api/{area}/photos/{photoId}/delete", null);

        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
        Assert.True(await PhotoExistsAsync(gallery, photoId));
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

    // F04 (P14): the legacy delete endpoints accept only local returnUrl values.
    [Theory]
    [InlineData("medical", "//evil.example", "/dogs/5")]
    [InlineData("medications", "//evil.example", "/dogs/5")]
    [InlineData("medical", "/\\evil.example", "/dogs/5")]
    [InlineData("medical", "https://evil.example", "/dogs/5")]
    [InlineData("medical", "/dogs/5/edit", "/dogs/5/edit")]
    public async Task F04_LegacyDelete_RedirectsOnlyToLocalUrls(string area, string returnUrl, string expected)
    {
        var r = await _m.PostAsync($"/api/{area}/999999/delete?dogId=5&returnUrl={Uri.EscapeDataString(returnUrl)}", null);
        Assert.Equal(HttpStatusCode.Found, r.StatusCode);
        Assert.Equal(expected, r.Headers.Location?.OriginalString);
    }

    // F14 (P11): a short password is refused, and an email that differs only in case is a duplicate.
    [Fact]
    public async Task F14_Volunteer_ShortPasswordAndDuplicateEmail_Refused()
    {
        var email = $"dup-{Guid.NewGuid():N}@x.org";
        var weak = await _m.PostAsJsonAsync("/api/volunteers", new
        { Name = "A", Email = email, Role = "Volunteer", CanLogin = true, Password = "x" });
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);

        var first = await _m.PostAsJsonAsync("/api/volunteers", new
        { Name = "A", Email = email, Role = "Volunteer", CanLogin = true, Password = "first-pass" });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var twin = await _m.PostAsJsonAsync("/api/volunteers", new
        { Name = "B", Email = email.ToUpperInvariant(), Role = "Volunteer", CanLogin = true, Password = "second-pass" });
        Assert.Equal(HttpStatusCode.Conflict, twin.StatusCode);

        var otherId = Id(await (await _m.PostAsJsonAsync("/api/volunteers", new
        { Name = "C", Email = $"other-{Guid.NewGuid():N}@x.org", Role = "Volunteer" })).Content.ReadAsStringAsync());
        var steal = await _m.PutAsJsonAsync($"/api/volunteers/{otherId}", new
        { Id = otherId, Name = "C", Email = email, Role = "Volunteer", CanLogin = false, Status = "Active" });
        Assert.Equal(HttpStatusCode.Conflict, steal.StatusCode);
    }

    // F14 (P22): login ignores the email's case.
    [Fact]
    public async Task F14_Login_IgnoresEmailCase()
    {
        var c = Anon();
        await ShelterWebFactory.AttachCsrfTokenAsync(c);
        var r = await c.PostAsJsonAsync("/api/auth/login", new { email = "Elena@HavenSanctuary.org", password = "shelter123" });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
    }

    // F06 (P03): the full edit cannot move a Finalized adoption back into the pipeline.
    [Fact]
    public async Task F06_PutAdoption_FinalizedToApplied_Answers409()
    {
        var aId = await AdoptionAsync(await DogAsync());
        await FinalizeAsync(aId);

        var put = await _m.PutAsJsonAsync($"/api/adoptions/{aId}", new
        {
            Id = aId, ApplicantName = "Ana", ApplicantEmail = "ana@example.com", ApplicantPhone = (string?)null,
            Type = "Adoption", Status = "Applied", Notes = (string?)null
        });

        Assert.Equal(HttpStatusCode.Conflict, put.StatusCode);
        var a = await _m.GetFromJsonAsync<AdoptionDto>($"/api/adoptions/{aId}", J);
        Assert.Equal("Finalized", a!.Status.ToString());
    }

    // F05 (P02): restoring a soft-deleted expense keeps its tax lines.
    [Fact]
    public async Task F05_RestoreExpense_KeepsTaxLines()
    {
        var id = await ExpenseAsync("Restore keeps lines");

        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/expenses/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _m.PostAsync($"/api/expenses/{id}/restore", null)).StatusCode);

        var e = await _m.GetFromJsonAsync<ExpenseDto>($"/api/expenses/{id}", J);
        var line = Assert.Single(e!.TaxLines!);
        Assert.Equal(100m, line.Base);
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

    // F10: a dog with live adoptions, medical records or medications cannot be deleted.
    [Theory]
    [InlineData("adoption")]
    [InlineData("finalized adoption")]
    [InlineData("medical record")]
    [InlineData("medication")]
    public async Task F10_DeleteDog_WithLiveDependent_Answers409(string dependent)
    {
        var dogId = await DogAsync();
        switch (dependent)
        {
            case "adoption": await AdoptionAsync(dogId); break;
            case "finalized adoption": await FinalizeAsync(await AdoptionAsync(dogId)); break;
            case "medical record": await MedicalRecordAsync(dogId); break;
            default: await MedicationAsync(dogId); break;
        }

        var r = await _m.DeleteAsync($"/api/dogs/{dogId}");

        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _m.GetAsync($"/api/dogs/{dogId}")).StatusCode);
    }

    // F10: photos belong to the Dog aggregate and do not block; a dog with no dependents deletes.
    [Fact]
    public async Task F10_DeleteDog_WithOnlyPhotos_Deletes()
    {
        var dogId = await DogAsync();
        await GalleryPhotoAsync($"/api/dogs/{dogId}/photos");

        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/dogs/{dogId}")).StatusCode);
    }

    // F10: once its dependents are deleted, the dog deletes.
    [Fact]
    public async Task F10_DeleteDog_AfterDeletingDependents_Deletes()
    {
        var dogId = await DogAsync();
        var aId = await AdoptionAsync(dogId);
        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/adoptions/{aId}")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/dogs/{dogId}")).StatusCode);
    }

    // F24 (P20): an adoption cannot be restored while its dog is deleted.
    [Fact]
    public async Task F24_RestoreAdoption_OfDeletedDog_Answers409()
    {
        var dogId = await DogAsync();
        var aId = await AdoptionAsync(dogId);
        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/adoptions/{aId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/dogs/{dogId}")).StatusCode);

        var r = await _m.PostAsync($"/api/adoptions/{aId}/restore", null);

        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _m.GetAsync($"/api/adoptions/{aId}")).StatusCode);
    }

    private string WebRootFile(string url)
    {
        var env = _f.Services.GetRequiredService<IWebHostEnvironment>();
        return Path.Combine(env.WebRootPath, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
    }

    private async Task<int> RowsForDogAsync(int dogId, int adoptionId)
    {
        using var scope = _f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShelterDbContext>();
        return await db.Dogs.IgnoreQueryFilters().CountAsync(d => d.Id == dogId)
             + await db.DogPhotos.IgnoreQueryFilters().CountAsync(p => p.DogId == dogId)
             + await db.MedicalRecords.IgnoreQueryFilters().CountAsync(r => r.DogId == dogId)
             + await db.Medications.IgnoreQueryFilters().CountAsync(m => m.DogId == dogId)
             + await db.Adoptions.IgnoreQueryFilters().CountAsync(a => a.DogId == dogId)
             + await db.AdoptionPhotos.IgnoreQueryFilters().CountAsync(p => p.AdoptionId == adoptionId);
    }

    // Decision 7: purging a dog purges its soft-deleted children, their rows and their files.
    [Fact]
    public async Task PurgeDog_PurgesChildrenRowsAndFiles()
    {
        var dogId = await DogAsync();
        var aId = await AdoptionAsync(dogId);
        await GalleryPhotoAsync($"/api/adoptions/{aId}/photos");
        await GalleryPhotoAsync($"/api/dogs/{dogId}/photos");
        var urls = (await _m.GetFromJsonAsync<List<JsonElement>>($"/api/adoptions/{aId}/photos"))!
            .Concat((await _m.GetFromJsonAsync<List<JsonElement>>($"/api/dogs/{dogId}/photos"))!)
            .Select(p => p.GetProperty("url").GetString()!).ToList();
        Assert.All(urls, u => Assert.True(File.Exists(WebRootFile(u)), u));
        var recId = await MedicalRecordAsync(dogId);
        var medId = await MedicationAsync(dogId);
        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/adoptions/{aId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/medical/{recId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Found, (await _m.PostAsync($"/api/medications/{medId}/delete", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/dogs/{dogId}")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await _m.PostAsync($"/api/dogs/{dogId}/purge", null)).StatusCode);

        Assert.Equal(0, await RowsForDogAsync(dogId, aId));
        Assert.All(urls, u => Assert.False(File.Exists(WebRootFile(u)), u));
    }

    // F11 (P13, P23): an adoption for a deleted or missing dog is refused with 400.
    [Fact]
    public async Task F11_SubmitAdoption_ForDeletedOrMissingDog_Answers400()
    {
        var dogId = await DogAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await _m.DeleteAsync($"/api/dogs/{dogId}")).StatusCode);

        var deleted = await _m.PostAsJsonAsync("/api/adoptions", new { DogId = dogId, ApplicantName = "X", Type = "Adoption" });
        Assert.Equal(HttpStatusCode.BadRequest, deleted.StatusCode);

        var missing = await _m.PostAsJsonAsync("/api/adoptions", new { DogId = 999999, ApplicantName = "X", Type = "Adoption" });
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
    }

    // F16 (P06): a tax line with negative IVA or a zero Base is refused with 400.
    [Theory]
    [InlineData(-21, 100, -21, 79)]
    [InlineData(21, 0, 0, 0)]
    public async Task F16_TaxLine_NegativeIvaOrZeroBase_Answers400(decimal iva, decimal baseAmount, decimal importe, decimal amount)
    {
        var r = await _m.PostAsJsonAsync("/api/expenses", new
        {
            description = "bad line", amount, category = "Medical", notes = (string?)null,
            taxLines = new[] { new { ivaPercent = iva, @base = baseAmount, importe } }
        });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    // F17 (P05): a dog without an arrival date is refused with 400.
    [Fact]
    public async Task F17_CreateDog_WithoutArrivalDate_Answers400()
    {
        var r = await _m.PostAsJsonAsync("/api/dogs", new
        {
            Name = "NoDate", Breed = "Mix", AgeMonths = 12, Gender = "Male", WeightKg = 10m
        });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    // F22 (P18): events, medications and goals refuse an end date before their start.
    [Fact]
    public async Task F22_InvertedDateRanges_Answer400()
    {
        var ev = await _m.PostAsJsonAsync("/api/events", new
        {
            Title = "Inverted", StartDateTime = DateTime.UtcNow.AddDays(2), EndDateTime = DateTime.UtcNow,
            Location = (string?)null, Description = (string?)null, EventType = "Other", AssignedVolunteers = (int?)null
        });
        Assert.Equal(HttpStatusCode.BadRequest, ev.StatusCode);

        var dogId = await DogAsync();
        var med = await _m.PostAsJsonAsync($"/api/dogs/{dogId}/medications", new
        {
            DogId = dogId, Name = "M", Dosage = "1", Frequency = "daily",
            StartDate = DateTime.UtcNow.AddDays(10), EndDate = DateTime.UtcNow
        });
        Assert.Equal(HttpStatusCode.BadRequest, med.StatusCode);

        var goal = await _m.PostAsJsonAsync("/api/goals", new
        {
            Title = "Past goal", Description = (string?)null, TargetAmount = 100m, CurrentAmount = 0m,
            Deadline = DateTime.UtcNow.AddDays(-3)
        });
        Assert.Equal(HttpStatusCode.BadRequest, goal.StatusCode);
    }

    // F08 (P01): saving the dog edit form keeps the main photo, which only the gallery changes.
    [Fact]
    public async Task F08_PutDog_KeepsMainPhoto()
    {
        var dogId = await DogAsync();
        await GalleryPhotoAsync($"/api/dogs/{dogId}/photos");
        var before = await _m.GetFromJsonAsync<DogDto>($"/api/dogs/{dogId}", J);
        Assert.NotNull(before!.PhotoUrl);

        var put = await _m.PutAsJsonAsync($"/api/dogs/{dogId}", new
        {
            name = "Renamed", breed = "Mix", ageMonths = 12, gender = "Male", status = "Available",
            weightKg = 10m, traits = (string?)null, notes = (string?)null, arrivalDate = before.ArrivalDate
        });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        var after = await _m.GetFromJsonAsync<DogDto>($"/api/dogs/{dogId}", J);
        var photos = await _m.GetFromJsonAsync<List<DogPhotoDto>>($"/api/dogs/{dogId}/photos", J);
        Assert.Equal(photos!.Single(p => p.IsDefault).Url, after!.PhotoUrl);
    }

    // F15 (P07): 21% of 0.50 is 0.105; half-up gives 0.11, which the SPA also computes.
    [Fact]
    public async Task F15_TaxLine_HalfCent_RoundsHalfUp()
    {
        async Task<HttpStatusCode> PostAsync(decimal importe) => (await _m.PostAsJsonAsync("/api/expenses", new
        {
            description = "rounding", amount = 0.50m + importe, category = "Medical", notes = (string?)null,
            taxLines = new[] { new { ivaPercent = 21m, @base = 0.50m, importe } }
        })).StatusCode;

        Assert.Equal(HttpStatusCode.Created, await PostAsync(0.11m));
        Assert.Equal(HttpStatusCode.BadRequest, await PostAsync(0.10m));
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
    [InlineData("/api/dogs/987654/photos", "Photos", "/photos/dogs/987654")]
    [InlineData("/api/dogs/987654/photo", "Photo", "/photos/dogs/987654")]
    [InlineData("/api/expenses/987654/photos/upload", "Photos", "/photos/finance/expenses/987654")]
    [InlineData("/api/expenses/987654/photos", "Photos", "/photos/finance/expenses/987654")]
    [InlineData("/api/adoptions/987654/photos/upload", "Photos", "/photos/adoption/987654")]
    [InlineData("/api/adoptions/987654/photos", "Photos", "/photos/adoption/987654")]
    public async Task F19_UploadToMissingParent_Answers404_WritesNoFiles(string url, string field, string dir)
    {
        var r = await _m.PostAsync(url, Upload(field, Png, "a.png"));

        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
        Assert.False(Directory.Exists(WebRootFile(dir)));
    }

    private async Task<DateTime> DateOfAsync(string url) =>
        JsonDocument.Parse(await _m.GetStringAsync(url)).RootElement.GetProperty("date").GetDateTime();

    // F25: donations and expenses take an optional date on create and update.
    [Fact]
    public async Task F25_DonationAndExpense_KeepTheGivenDate()
    {
        var past = new DateTime(2025, 4, 15, 0, 0, 0, DateTimeKind.Utc);
        var later = new DateTime(2025, 5, 20, 0, 0, 0, DateTimeKind.Utc);
        var taxLines = new[] { new { ivaPercent = 21m, @base = 100m, importe = 21m } };

        var d = await _m.PostAsJsonAsync("/api/donations", new { donorName = "Dated", amount = 10m, category = "OneTime", notes = (string?)null, date = past });
        Assert.Equal(HttpStatusCode.Created, d.StatusCode);
        var dId = Id(await d.Content.ReadAsStringAsync());
        Assert.Equal(past, await DateOfAsync($"/api/donations/{dId}"));

        var e = await _m.PostAsJsonAsync("/api/expenses", new { description = "Dated", amount = 121m, category = "Medical", notes = (string?)null, taxLines, date = past });
        Assert.Equal(HttpStatusCode.Created, e.StatusCode);
        var eId = Id(await e.Content.ReadAsStringAsync());
        Assert.Equal(past, await DateOfAsync($"/api/expenses/{eId}"));

        await _m.PutAsJsonAsync($"/api/donations/{dId}", new { id = dId, donorName = "Dated", amount = 10m, category = "OneTime", notes = (string?)null, date = later });
        await _m.PutAsJsonAsync($"/api/expenses/{eId}", new { id = eId, description = "Dated", amount = 121m, category = "Medical", notes = (string?)null, taxLines, date = later });
        Assert.Equal(later, await DateOfAsync($"/api/donations/{dId}"));
        Assert.Equal(later, await DateOfAsync($"/api/expenses/{eId}"));
    }

    // F25: the SPA sends a date-only string from its date input.
    [Fact]
    public async Task F25_Donation_AcceptsDateOnlyString()
    {
        var d = await _m.PostAsJsonAsync("/api/donations", new { donorName = "DateOnly", amount = 10m, category = "OneTime", notes = (string?)null, date = "2025-03-01" });
        Assert.Equal(HttpStatusCode.Created, d.StatusCode);
        Assert.Equal(new DateTime(2025, 3, 1), await DateOfAsync($"/api/donations/{Id(await d.Content.ReadAsStringAsync())}"));
    }

    // F26 (P21): paging is clamped instead of unbounded.
    [Theory]
    [InlineData("page=1&pageSize=1000000", 1, 100)]
    [InlineData("page=1&pageSize=-5", 1, 1)]
    [InlineData("page=0&pageSize=10", 1, 10)]
    public async Task F26_Paging_IsClamped(string query, int expectedPage, int expectedSize)
    {
        var r = await _m.GetAsync($"/api/dogs/paged?{query}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var root = JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(expectedPage, root.GetProperty("pageNumber").GetInt32());
        Assert.Equal(expectedSize, root.GetProperty("pageSize").GetInt32());
    }
}
