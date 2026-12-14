using Refugio.Application.Contracts;
using Refugio.Domain.Entities;

namespace Refugio.Application.Mapping;

/// <summary>Adoption aggregate → DTO.</summary>
public static class AdoptionMapping
{
    public static AdoptionDto ToDto(this Adoption adoption) => new(
        adoption.Id, adoption.DogId, adoption.ApplicantName, adoption.ApplicantEmail,
        adoption.ApplicantPhone, adoption.Type, adoption.Status, adoption.Notes,
        adoption.PreAdoptionDate, adoption.AdoptionDate,
        adoption.PreAdoptionFeeCharged, adoption.AdoptionFeeCharged,
        adoption.PreAdoptionFeePaymentMethod, adoption.AdoptionFeePaymentMethod,
        adoption.CreatedAt, adoption.UpdatedAt, adoption.DeletedAt,
        adoption.Dog is not null ? adoption.Dog.ToDto() : null);
}