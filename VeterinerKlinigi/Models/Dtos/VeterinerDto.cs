namespace VeterinerKlinigi.Models.Dtos;

// Hekim listesi: telefon, kullanıcı hesabı, müsaitlik kayıtları gibi iç bilgiler dışarı verilmez.
public record VeterinerDto(
    int Id,
    string AdSoyad,
    string Klinik,
    List<string> Uzmanliklar,
    List<string> Hizmetler);

// Belirli bir tarihte boş saati olan hekim ve o günkü boş başlangıç saatleri ("09:00", "09:15" ...)
public record UygunVeterinerDto(
    int VeterinerId,
    string AdSoyad,
    int BosSaatSayisi,
    List<string> Saatler);