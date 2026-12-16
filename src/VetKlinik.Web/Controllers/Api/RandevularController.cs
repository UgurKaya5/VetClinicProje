using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

/// <summary>
/// Oturumdaki kullanıcının randevularını listeleme, detay görüntüleme ve yeni randevu oluşturma REST API ucu.
/// </summary>
[ApiController]
[Route("api/randevular")]
[Authorize]
public class RandevularController : ControllerBase
{
    private readonly IRandevuService _randevuService;
    private readonly ICurrentUserService _currentUser;

    public RandevularController(IRandevuService randevuService, ICurrentUserService currentUser)
    {
        _randevuService = randevuService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Giriş yapan kullanıcının rolüne göre kendi randevularını (Admin ise tümünü) DTO listesi olarak döner.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<RandevuDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RandevuDto>>> Listele(CancellationToken cancellationToken = default)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Unauthorized();
        }

        if (_currentUser.AdminMi)
        {
            return Ok(await _randevuService.AdminListeleAsync(cancellationToken: cancellationToken));
        }

        if (_currentUser.VeterinerMi)
        {
            var veterinerId = await _currentUser.VeterinerIdGetirAsync(cancellationToken);
            if (!veterinerId.HasValue)
            {
                return Ok(Array.Empty<RandevuDto>());
            }

            return Ok(await _randevuService.VeterinerinRandevulariAsync(veterinerId.Value, cancellationToken));
        }

        return Ok(await _randevuService.UyeninRandevulariAsync(kullaniciId, cancellationToken));
    }

    /// <summary>
    /// Yetki ve sahiplik kontrolü yaparak tek bir randevunun detayını döner; erişim yoksa 404 döner.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RandevuDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RandevuDto>> Detay(int id, CancellationToken cancellationToken = default)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Unauthorized();
        }

        var veterinerId = _currentUser.VeterinerMi
            ? await _currentUser.VeterinerIdGetirAsync(cancellationToken)
            : null;

        var detay = await _randevuService.DetayGetirAsync(
            id,
            kullaniciId,
            adminMi: _currentUser.AdminMi,
            veterinerId: veterinerId,
            cancellationToken: cancellationToken);

        if (detay is null)
        {
            return Problem(
                title: "Randevu bulunamadı",
                detail: "Belirtilen randevu bulunamadı veya görüntüleme yetkiniz yok.",
                statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(detay);
    }

    /// <summary>
    /// Üye için yeni randevu oluşturur; başarılıysa 201 Created + Location, çakışma/kural ihlalinde 400 ProblemDetails döner.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    [ProducesResponseType(typeof(RandevuDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RandevuDto>> Olustur(
        [FromBody] RandevuOlusturIstegi istek,
        CancellationToken cancellationToken = default)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Unauthorized();
        }

        var sonuc = await _randevuService.OlusturAsync(istek, kullaniciId, cancellationToken: cancellationToken);
        if (!sonuc.Basarili)
        {
            return Problem(
                title: "Randevu oluşturulamadı",
                detail: sonuc.Hata,
                statusCode: StatusCodes.Status400BadRequest);
        }

        return CreatedAtAction(nameof(Detay), new { id = sonuc.Veri!.Id }, sonuc.Veri);
    }
}
