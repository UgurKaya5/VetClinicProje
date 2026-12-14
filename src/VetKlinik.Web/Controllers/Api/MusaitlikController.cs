using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

/// <summary>
/// Seçilen hizmet ve tarih için uygun hekim ve randevu saatlerini dönen REST API ucu.
/// </summary>
[ApiController]
[Route("api/musaitlik")]
[AllowAnonymous]
public class MusaitlikController : ControllerBase
{
    private readonly IMusaitlikService _musaitlikService;

    public MusaitlikController(IMusaitlikService musaitlikService)
    {
        _musaitlikService = musaitlikService;
    }

    /// <summary>
    /// Belirtilen hizmet ve tarih için hekim bazlı 15 dakikalık uygun randevu saatlerini döner.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(GunlukMusaitlikDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GunlukMusaitlikDto>> UygunSaatler(
        [FromQuery] int hizmetId,
        [FromQuery] DateOnly tarih,
        [FromQuery] int? veterinerId = null,
        CancellationToken cancellationToken = default)
    {
        if (hizmetId <= 0)
        {
            return Problem(
                title: "Geçersiz hizmet seçimi",
                detail: "Geçerli bir hizmet kimliği (hizmetId) belirtilmelidir.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        if (tarih == default)
        {
            return Problem(
                title: "Geçersiz tarih",
                detail: "Geçerli bir tarih (YYYY-AA-GG) belirtilmelidir.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var sonuc = await _musaitlikService.UygunSaatlerAsync(
            hizmetId,
            tarih,
            veterinerId,
            cancellationToken: cancellationToken);

        if (!sonuc.Basarili)
        {
            return Problem(
                title: "Müsaitlik hesaplanamadı",
                detail: sonuc.Hata,
                statusCode: StatusCodes.Status400BadRequest);
        }

        return Ok(sonuc.Veri);
    }
}
