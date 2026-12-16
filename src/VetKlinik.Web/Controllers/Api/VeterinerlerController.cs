using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

/// <summary>
/// Aktif veteriner hekimleri uzmanlık veya hizmete göre filtreleyip DTO olarak sunan REST API ucu.
/// </summary>
[ApiController]
[Route("api/veterinerler")]
[AllowAnonymous]
public class VeterinerlerController : ControllerBase
{
    private readonly IVeterinerService _veterinerService;

    public VeterinerlerController(IVeterinerService veterinerService)
    {
        _veterinerService = veterinerService;
    }

    /// <summary>
    /// Aktif veteriner hekimleri isteğe bağlı uzmanlık adı ve hizmet kimliği filtresiyle listeler.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<VeterinerApiDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<VeterinerApiDto>>> Listele(
        [FromQuery] string? uzmanlik = null,
        [FromQuery] int? hizmetId = null,
        CancellationToken cancellationToken = default)
    {
        var sonuc = await _veterinerService.ApiListeleAsync(uzmanlik, hizmetId, cancellationToken);
        return Ok(sonuc);
    }

    /// <summary>
    /// Tek bir aktif veteriner hekimin detaylı uzmanlık, hizmet ve çalışma günlerini döner.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(VeterinerApiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VeterinerApiDto>> Detay(int id, CancellationToken cancellationToken = default)
    {
        var hekim = await _veterinerService.ApiDetayGetirAsync(id, cancellationToken);
        if (hekim is null)
        {
            return Problem(
                title: "Veteriner hekim bulunamadı",
                detail: "Belirtilen kimlikte aktif bir veteriner hekim bulunamadı.",
                statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(hekim);
    }
}
