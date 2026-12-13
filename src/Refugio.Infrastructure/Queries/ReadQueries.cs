using Microsoft.EntityFrameworkCore;
using Refugio.Application.Contracts;
using Refugio.Application.Queries;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Helpers;
using Refugio.Infrastructure.Data;

namespace Refugio.Infrastructure.Queries;

internal static class AdoptionReportFilters
{
    /// <summary>The Adoption aggregate also holds fosters; reports about adoptions leave them out.</summary>
    public static IQueryable<Adoption> ExcludingFosters(this IQueryable<Adoption> adoptions) =>
        adoptions.Where(a => a.Type == AdoptionType.Adoption);
}

public class DashboardQueries(ShelterDbContext db) : IDashboardQueries
{
    public async Task<DashboardStats> GetStatsAsync()
    {
        var totalDogs = await db.Dogs.CountAsync();
        var adoptionsThisWeek = await db.Adoptions.ExcludingFosters()
            .Where(a => a.FinalizedAt >= DateTime.UtcNow.AddDays(-7))
            .CountAsync();
        var urgentMeds = await UrgentMedicationsQuery(db).CountAsync();
        var today = DateTime.UtcNow.Date;
        var activeGoals = db.Goals.Where(g => g.Deadline == null || g.Deadline >= today);
        var goalsRaised = await activeGoals.SumAsync(g => (decimal?)g.CurrentAmount) ?? 0;
        var goalsTarget = await activeGoals.SumAsync(g => (decimal?)g.TargetAmount) ?? 0;
        var goalsPercent = new Money(goalsRaised).PercentOf(new Money(goalsTarget));
        return new DashboardStats(totalDogs, adoptionsThisWeek, urgentMeds, goalsRaised, goalsTarget, goalsPercent);
    }

    public Task<List<UrgentMedicationDto>> GetUrgentMedicationsAsync() =>
        UrgentMedicationsQuery(db)
            .Select(m => new UrgentMedicationDto(m.DogId, m.Dog.Name, m.Id, m.Name, m.Dosage, m.Frequency, m.EndDate))
            .ToListAsync();

    /// <summary>Urgent: an active course that ends within 3 days. A course that already ended is not urgent.</summary>
    private static IQueryable<Medication> UrgentMedicationsQuery(ShelterDbContext db) =>
        db.Medications.Where(m => m.IsActive && m.Dog.DeletedAt == null
                                  && m.EndDate >= DateTime.UtcNow.Date && m.EndDate <= DateTime.UtcNow.AddDays(3));
}

public class FinanceQueries(ShelterDbContext db) : IFinanceQueries
{
    public async Task<FinanceSummary> GetSummaryAsync(int year)
    {
        var donationsByMonth = await db.Donations
            .Where(d => d.Date.Year == year)
            .GroupBy(d => d.Date.Month)
            .Select(g => new { Month = g.Key, Total = g.Sum(d => d.Amount) })
            .ToDictionaryAsync(g => g.Month, g => g.Total);

        var expensesByMonth = await db.Expenses
            .Where(e => e.Date.Year == year)
            .GroupBy(e => e.Date.Month)
            .Select(g => new { Month = g.Key, Total = g.Sum(e => e.Amount) })
            .ToDictionaryAsync(g => g.Month, g => g.Total);

        var monthly = Enumerable.Range(1, 12).Select(m => new MonthSummary(
            m,
            donationsByMonth.GetValueOrDefault(m),
            expensesByMonth.GetValueOrDefault(m))).ToList();

        return new FinanceSummary(
            donationsByMonth.Values.Sum(),
            expensesByMonth.Values.Sum(),
            monthly);
    }
}

public class AdoptionQueries(ShelterDbContext db) : IAdoptionQueries
{
    public async Task<AdoptionConversionStats> GetConversionStatsAsync(int year)
    {
        var applied = await db.Adoptions.ExcludingFosters()
            .Where(a => a.CreatedAt.Year == year)
            .GroupBy(a => a.CreatedAt.Month)
            .Select(g => new { Month = g.Key, Count = g.Count() })
            .ToListAsync();

        var finalized = await db.Adoptions.ExcludingFosters()
            .Where(a => a.FinalizedAt != null && a.FinalizedAt.Value.Year == year)
            .GroupBy(a => a.FinalizedAt!.Value.Month)
            .Select(g => new { Month = g.Key, Count = g.Count() })
            .ToListAsync();

        var appliedByMonth = applied.ToDictionary(x => x.Month, x => x.Count);
        var finalizedByMonth = finalized.ToDictionary(x => x.Month, x => x.Count);
        var monthly = Enumerable.Range(1, 12)
            .Select(m => new MonthlyConversionData(m, appliedByMonth.GetValueOrDefault(m), finalizedByMonth.GetValueOrDefault(m)))
            .ToList();

        return new AdoptionConversionStats(monthly, applied.Sum(x => x.Count), finalized.Sum(x => x.Count));
    }

    public async Task<ShelterStayStats> GetShelterStayStatsAsync()
    {
        var data = await db.Adoptions.ExcludingFosters()
            .Where(a => a.FinalizedAt != null)
            .Join(db.Dogs, a => a.DogId, d => d.Id,
                (a, d) => new { d.Breed, d.ArrivalDate, FinalizedAt = a.FinalizedAt!.Value })
            .ToListAsync();

        var byBreed = data
            .GroupBy(x => x.Breed)
            .Select(g => new BreedStayData(
                g.Key,
                g.Average(x => (x.FinalizedAt - x.ArrivalDate).TotalDays),
                g.Count()))
            .OrderByDescending(s => s.Count)
            .ToList();

        return new ShelterStayStats(byBreed);
    }
}

public class VolunteerQueries(ShelterDbContext db) : IVolunteerQueries
{
    public async Task<VolunteerCounts> GetCountsAsync()
    {
        var total = await db.Volunteers.CountAsync();
        var active = await db.Volunteers.CountAsync(v => v.Status == VolunteerStatus.Active);
        var pending = await db.Volunteers.CountAsync(v => v.Status == VolunteerStatus.Pending);
        return new VolunteerCounts(total, active, pending);
    }

    public Task<List<string>> GetManagerEmailsAsync()
        => db.Volunteers
            .Where(v => v.Role == Roles.Manager && v.Status == VolunteerStatus.Active && v.CanLogin && v.Email != null)
            .Select(v => v.Email!)
            .ToListAsync();
}

public class MedicalQueries(ShelterDbContext db) : IMedicalQueries
{
    public Task<List<UpcomingVisit>> GetUpcomingVisitsAsync(int daysAhead)
    {
        var today = DateTime.UtcNow.Date;
        var horizon = today.AddDays(daysAhead);
        return db.MedicalRecords
            .Where(r => r.NextVisitDate.HasValue
                && r.NextVisitDate.Value.Date >= today
                && r.NextVisitDate.Value.Date <= horizon)
            .Select(r => new UpcomingVisit(r.Dog.Name, r.NextVisitDate!.Value, r.VetName, r.Diagnosis))
            .ToListAsync();
    }
}
