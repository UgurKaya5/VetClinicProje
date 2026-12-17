using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

/// <summary>
/// HttpContext üzerinden aktif kullanıcının kimlik ve rol bilgilerini okur.
/// </summary>
public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly AppDbContext _dbContext;
    private bool _veterinerIdYuklendi;
    private int? _veterinerId;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor, AppDbContext dbContext)
    {
        _httpContextAccessor = httpContextAccessor;
        _dbContext = dbContext;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    /// <inheritdoc />
    public string? KullaniciId => User?.FindFirstValue(ClaimTypes.NameIdentifier);

    /// <inheritdoc />
    public string? Eposta => User?.FindFirstValue(ClaimTypes.Email) ?? User?.Identity?.Name;

    /// <inheritdoc />
    public bool GirisYaptiMi => User?.Identity?.IsAuthenticated == true;

    /// <inheritdoc />
    public bool AdminMi => RoldeMi(Roller.Admin);

    /// <inheritdoc />
    public bool VeterinerMi => RoldeMi(Roller.Veteriner);

    /// <inheritdoc />
    public bool UyeMi => RoldeMi(Roller.Uye);

    /// <inheritdoc />
    public bool RoldeMi(string rol) => User?.IsInRole(rol) == true;

    /// <inheritdoc />
    public async Task<int?> VeterinerIdGetirAsync(CancellationToken cancellationToken = default)
    {
        if (_veterinerIdYuklendi)
        {
            return _veterinerId;
        }

        _veterinerIdYuklendi = true;

        var kullaniciId = KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return null;
        }

        _veterinerId = await _dbContext.Veterinerler
            .AsNoTracking()
            .Where(v => v.KullaniciId == kullaniciId && v.Aktif)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return _veterinerId;
    }
}
