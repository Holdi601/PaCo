using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PaCo.Server.Data;
using PaCo.Server.Services;

namespace PaCo.Server.Pages.Children;

/// <summary>The open task with its code, big enough to print and hang up where the task is done.</summary>
public sealed class TaskModel(ParentActions actions) : PageModel
{
    public Child Child { get; private set; } = null!;

    public OpenTask? Task { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        if (await actions.FindChildAsync(id) is not { } child) return NotFound();
        Child = child;
        Task = child.GetTask();
        return Page();
    }
}
