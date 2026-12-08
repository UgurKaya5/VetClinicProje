using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Web.Models.Entities;

/// <summary>
/// Sistem kullanıcısı (Üye, Veteriner veya Admin). Ek profil alanları Faz 3'te eklenecektir.
/// </summary>
public class AppUser : IdentityUser
{
    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();

    public Veteriner? VeterinerProfili { get; set; }

    public ICollection<McpErisimAnahtari> McpErisimAnahtarlari { get; set; } = new List<McpErisimAnahtari>();
}
