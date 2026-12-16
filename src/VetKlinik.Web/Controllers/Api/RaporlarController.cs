using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

/// <summary>
/// Yalnızca yöneticilere açık hizmet bazlı randevu sayısı ve ciro raporu REST API ucu.
/// </summary>
[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarController : ControllerBase
{
    private readonly IRaporService _raporService;

    public RaporlarController(IRaporService raporService)
    {
        _raporService = raporService;
    }

    /// <summary>
    /// Belirtilen tarih aralığındaki Onaylandi ve Tamamlandi randevuların hizmet bazlı sayı ve ciro raporunu döner.
    /// </summary>
    [HttpGet("hizmetler")]
    [ProducesResponseType(typeof(HizmetRaporuDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<HizmetRaporuDto>> Hizmetler(
        [FromQuery] DateOnly? baslangic = null,
        [FromQuery] DateOnly? bitis = null,
        CancellationToken cancellationToken = default)
    {
        var sonuc = await _raporService.HizmetRaporuGetirAsync(baslangic, bitis, cancellationToken);
        if (!sonuc.Basarili)
        {
            return Problem(
                title: "Geçersiz rapor aralığı",
                detail: sonuc.Hata,
                statusCode: StatusCodes.Status400BadRequest);
        }

        return Ok(sonuc.Veri);
    }
}
