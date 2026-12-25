using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using DemoMVC.Models;
using DemoMVC.Services;

namespace DemoMVC.Controllers;

public class HomeController(IExamResultService examResultService) : Controller
{
    public async Task<IActionResult> Index(
        string? searchTerm,
        int? examSessionId,
        bool? isPassed,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var viewModel = await examResultService.SearchAsync(
            searchTerm,
            examSessionId,
            isPassed,
            page,
            pageSize,
            cancellationToken);

        return View(viewModel);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
