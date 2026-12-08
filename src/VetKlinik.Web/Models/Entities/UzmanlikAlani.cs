using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Entities;

/// <summary>
/// Veteriner hekimlerin sahip olabileceği uzmanlık alanı.
/// </summary>
public class UzmanlikAlani
{
    public int Id { get; set; }

    [MaxLength(120)]
    public string Ad { get; set; } = string.Empty;

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
