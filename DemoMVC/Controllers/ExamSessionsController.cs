using DemoMVC.Services;
using DemoMVC.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace DemoMVC.Controllers;

public class ExamSessionsController(IExamSessionService examSessionService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var sessions = await examSessionService.GetAllAsync(cancellationToken);
        return View(sessions);
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var sessions = await examSessionService.GetAllAsync(cancellationToken);
        return Ok(sessions);
    }

    [HttpGet]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
    {
        var session = await examSessionService.GetRowAsync(id, cancellationToken);
        if (session is null)
        {
            return NotFound();
        }

        return Ok(session);
    }

    [HttpGet]
    public IActionResult CreateForm(CancellationToken cancellationToken)
    {
        return PartialView("_ExamSessionForm", new ExamSessionFormViewModel
        {
            ExamDate = DateOnly.FromDateTime(DateTime.Today)
        });
    }

    [HttpGet]
    public async Task<IActionResult> EditForm(int id, CancellationToken cancellationToken)
    {
        var form = await examSessionService.GetFormAsync(id, cancellationToken);
        if (form is null)
        {
            return NotFound();
        }

        return PartialView("_ExamSessionForm", form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ExamSessionFormViewModel form,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var id = await examSessionService.CreateAsync(form, cancellationToken);
        var session = await examSessionService.GetRowAsync(id, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id }, session);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        ExamSessionFormViewModel form,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        if (!await examSessionService.UpdateAsync(id, form, cancellationToken))
        {
            return NotFound();
        }

        var session = await examSessionService.GetRowAsync(id, cancellationToken);
        return Ok(session);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await examSessionService.DeleteAsync(id, cancellationToken);
        if (!result.Found)
        {
            return NotFound();
        }

        if (result.HasDependents)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Không thể xóa đợt thi",
                Detail = "Đợt thi đã có kết quả. Hãy xóa hoặc chuyển các kết quả trước."
            });
        }

        return NoContent();
    }
}
