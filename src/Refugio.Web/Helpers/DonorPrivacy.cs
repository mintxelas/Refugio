using System.Security.Claims;
using Refugio.Application.Contracts;
using Refugio.Domain.Helpers;

namespace Refugio.Web.Helpers;

/// <summary>A donor's tax ID is personal data that only managers see.</summary>
public static class DonorPrivacy
{
    public static DonationDto VisibleTo(this DonationDto donation, ClaimsPrincipal user)
        => user.IsInRole(Roles.Manager) ? donation : donation with { TaxId = null };
}
