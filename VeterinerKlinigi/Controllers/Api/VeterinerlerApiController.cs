using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Helpers;
using VeterinerKlinigi.Models.Dtos;
using VeterinerKlinigi.Models.Entities;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

// Hekim listesi ve uygun hekim sorgusu herkese açık: randevu almadan önce bakılabilir.
[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly IVeterinerService _veterinerService;
    private readonly IHizmetService _hizmetService;
    private readonly IRandevuService _randevuService;

    public VeterinerlerApiController(IVeterinerService veterinerService, IHizmetService hizmetService, IRandevuService randevuService)
    {
        _veterinerService = veterinerService;
        _hizmetService = hizmetService;
        _randevuService = randevuService;
    }

    // GET /api/veterinerler?uzmanlikId=2&hizmetId=1&klinikId=1&ad=ayşe
    // Hepsi isteğe bağlı. Hiçbiri verilmezse bütün hekimler.
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(int? klinikId, int? uzmanlikId, int? hizmetId, string? ad)
    {
        // klinik / uzmanlık / hizmet filtreleri SQL'de (WHERE) çalışır
        var veterinerler = await _veterinerService.TumunuGetirAsync(klinikId, uzmanlikId, hizmetId);

        // Ad araması C# tarafında: SQLite "ayşe" ile "Ayşe"yi farklı sayar (6. gündeki arama gibi)
        if (!string.IsNullOrWhiteSpace(ad))
        {
            veterinerler = veterinerler.Where(v => Bicim.Iceriyor(v.AdSoyad, ad)).ToList();
        }

        return veterinerler.Select(VeterinerDtoOlustur).ToList();
    }

    // GET /api/veterinerler/5   → 200 ya da 404
    // ":int" kısıtı sayesinde /api/veterinerler/uygun bu metoda düşmez.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var veteriner = await _veterinerService.GetirAsync(id);
        if (veteriner is null)
        {
            return NotFound();
        }

        return VeterinerDtoOlustur(veteriner);
    }

    // GET /api/veterinerler/uygun?tarih=2026-12-16&hizmetId=1
    // TARİHE GÖRE UYGUN HEKİM: bu hizmeti veren ve o gün en az bir boş saati olan hekimler, boş saatleriyle.
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunVeterinerDto>>> Uygun([Required(ErrorMessage = "tarih zorunludur, ör. 2026-12-16")] DateOnly? tarih,
        [Required(ErrorMessage = "hizmetId zorunludur")] int? hizmetId)
    {
        if (await _hizmetService.GetirAsync(hizmetId!.Value) is null)
        {
            return NotFound(); // 404: böyle bir hizmet yok
        }

        var sonuc = new List<UygunVeterinerDto>();

        // Her hekim için 7. gündeki UygunSaatleriGetirAsync çağrılır: çakışma kuralları yine tek yerde.
        foreach (var veteriner in await _randevuService.HizmetiVerenVeterinerlerAsync(hizmetId.Value))
        {
            var saatler = await _randevuService.UygunSaatleriGetirAsync(veteriner.Id, hizmetId.Value, tarih!.Value);
            if (saatler.Count > 0)
            {
                sonuc.Add(new UygunVeterinerDto(veteriner.Id, veteriner.AdSoyad, saatler.Count, saatler.Select(Bicim.Saat).ToList()));
            }
        }

        // En çok boş saati olan hekim en üstte
        return sonuc.OrderByDescending(v => v.BosSaatSayisi).ThenBy(v => v.AdSoyad).ToList();
    }

    // GET /api/veterinerler/5/uygun-saatler?tarih=2026-12-16&hizmetId=1
    // Tek hekimin o günkü boş saatleri: ["09:00", "09:15", ...]. Boş liste = o gün uygun saat yok (hata değil, 200).
    [HttpGet("{id:int}/uygun-saatler")]
    public async Task<ActionResult<List<string>>> UygunSaatler(int id, [Required(ErrorMessage = "tarih zorunludur, ör. 2026-12-16")] DateOnly? tarih,
        [Required(ErrorMessage = "hizmetId zorunludur")] int? hizmetId)
    {
        var veteriner = await _veterinerService.GetirAsync(id);
        if (veteriner is null)
        {
            return NotFound();
        }

        if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
        {
            return Problem(detail: $"{veteriner.AdSoyad} bu hizmeti vermiyor.", statusCode: StatusCodes.Status400BadRequest);
        }

        var saatler = await _randevuService.UygunSaatleriGetirAsync(id, hizmetId!.Value, tarih!.Value);
        return saatler.Select(Bicim.Saat).ToList();
    }

    private static VeterinerDto VeterinerDtoOlustur(Veteriner v) => new(
        v.Id,
        v.AdSoyad,
        v.Klinik.Ad,
        v.Uzmanliklar.Select(u => u.Ad).Order().ToList(),
        v.Hizmetler.Select(h => h.Ad).Order().ToList());
}