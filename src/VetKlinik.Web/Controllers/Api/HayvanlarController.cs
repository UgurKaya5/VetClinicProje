using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

/// <summary>
/// Evcil hayvanların aşı takvimini sahiplik/rol kontrolüyle sunan REST API ucu.
/// </summary>
[ApiController]
[Route("api/hayvanlar")]
[Authorize]
public class HayvanlarController : ControllerBase
{
    private readonly IAsiService _asiService;
    private readonly ICurrentUserService _currentUser;

    public HayvanlarController(IAsiService asiService, ICurrentUserService currentUser)
    {
        _asiService = asiService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Belirtilen evcil hayvanın geçmiş ve yaklaşan aşı takvimini döner; yetkisiz veya başkasının kaydında 404 döner.
    /// </summary>
    [HttpGet("{id:int}/asilar")]
    [ProducesResponseType(typeof(AsiTakvimiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id, CancellationToken cancellationToken = default)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Unauthorized();
        }

        var veterinerId = _currentUser.VeterinerMi
            ? await _currentUser.VeterinerIdGetirAsync(cancellationToken)
            : null;

        var sonuc = await _asiService.TakvimGetirAsync(
            id,
            kullaniciId,
            adminMi: _currentUser.AdminMi,
            veterinerId: veterinerId,
            cancellationToken: cancellationToken);

        if (!sonuc.Basarili)
        {
            return Problem(
                title: "Evcil hayvan bulunamadı",
                detail: sonuc.Hata,
                statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(sonuc.Veri);
    }
}
