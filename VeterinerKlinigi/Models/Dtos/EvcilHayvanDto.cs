namespace VeterinerKlinigi.Models.Dtos;

// Evcil hayvan listesi (API ile randevu alırken hayvanın Id'sini bulmak için). Sahip bilgisi ve fotoğraf yolu verilmez.
public record EvcilHayvanDto(int Id, string Ad, string Tur, string? Irk, DateOnly DogumTarihi, decimal Kilo);