using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Controllers;

namespace VetKlinik.Tests;

public class HomeControllerTests
{
    [Fact]
    public void Index_ViewResultDoner()
    {
        var controller = new HomeController();

        var sonuc = controller.Index();

        Assert.IsType<ViewResult>(sonuc);
    }
}
