namespace VetKlinik.Web.Models;

/// <summary>
/// Uygulama genelindeki sabit rol adları.
/// </summary>
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    public static readonly string[] Tumu = [Admin, Veteriner, Uye];
}
