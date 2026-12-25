using DemoMVC.Services;
using DemoMVC.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace DemoMVC.Controllers;

public class ExamResultsController(IExamResultService examResultService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Search(
        string? searchTerm,
        int? examSessionId,
        bool? isPassed,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var results = await examResultService.SearchAsync(
            searchTerm,
            examSessionId,
            isPassed,
            page,
            pageSize,
            cancellationToken);

        return Ok(results);
    }

    [HttpGet]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
    {
        var result = await examResultService.GetRowAsync(id, cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> CreateForm(CancellationToken cancellationToken)
    {
        await PopulateLookupsAsync(cancellationToken);
        return PartialView("_ExamResultForm", new ExamResultFormViewModel());
    }

    [HttpGet]
    public async Task<IActionResult> EditForm(int id, CancellationToken cancellationToken)
    {
        var form = await examResultService.GetFormAsync(id, cancellationToken);
        if (form is null)
        {
            return NotFound();
        }

        await PopulateLookupsAsync(cancellationToken);
        return PartialView("_ExamResultForm", form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ExamResultFormViewModel form,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var result = await examResultService.CreateAsync(form, cancellationToken);
        if (!result.IsValid)
        {
            AddErrors(result.Errors);
            return ValidationProblem(ModelState);
        }

        return CreatedAtAction(nameof(Get), new { id = result.Id }, new { id = result.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        ExamResultFormViewModel form,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var result = await examResultService.UpdateAsync(id, form, cancellationToken);
        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.IsValid)
        {
            AddErrors(result.Errors);
            return ValidationProblem(ModelState);
        }

        var row = await examResultService.GetRowAsync(id, cancellationToken);
        return Ok(row);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await examResultService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    private async Task PopulateLookupsAsync(CancellationToken cancellationToken)
    {
        ViewBag.Students = await examResultService.GetStudentOptionsAsync(cancellationToken);
        ViewBag.ExamSessions = await examResultService.GetExamSessionOptionsAsync(cancellationToken);
    }

    private void AddErrors(IReadOnlyDictionary<string, string[]> errors)
    {
        foreach (var (field, messages) in errors)
        {
            foreach (var message in messages)
            {
                ModelState.AddModelError(field, message);
            }
        }
    }
}
