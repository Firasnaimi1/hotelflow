using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

public sealed class HomeController : Controller
{
    public IActionResult Index() => View();
}
