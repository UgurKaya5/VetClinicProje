using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Web.Models.Entities;

/// <summary>
/// Sistem kullanıcısı (Üye, Veteriner veya Admin).
/// </summary>
public class AppUser : IdentityUser
{
    [MaxLength(120)]
    public string AdSoyad { get; set; } = string.Empty;

    [MaxLength(25)]
    public string? Telefon { get; set; }

    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();

    public Veteriner? VeterinerProfili { get; set; }

    public ICollection<McpErisimAnahtari> McpErisimAnahtarlari { get; set; } = new List<McpErisimAnahtari>();
}
