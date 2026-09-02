using Aleefi.Api.Domain;

namespace Aleefi.Api.Application.DTOs;

public record PetDto(
    int Id, string Name, PetSpecies Species, string? Breed, int? AgeYears, PetSize Size,
    PetSex Sex, bool IsSpayedOrNeutered, string? Temperament, string? MedicalNotes, string? PhotoUrl, bool IsActive);

public record UpsertPetRequest(
    string Name, PetSpecies Species, string? Breed, int? AgeYears, PetSize Size,
    PetSex Sex, bool IsSpayedOrNeutered, string? Temperament, string? MedicalNotes, string? PhotoUrl);
