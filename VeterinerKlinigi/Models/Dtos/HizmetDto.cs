namespace VeterinerKlinigi.Models.Dtos;

// DTO (Data Transfer Object): API'nin dışarıya verdiği sade veri. Entity'nin kendisi değil.
public record HizmetDto(int Id, string Ad, string Klinik, int SureDakika, decimal Ucret);