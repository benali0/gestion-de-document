using gestion_de_document.Data;
using gestion_de_document.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Pages.Admin;

[Authorize(Roles = "Admin")]
public class AcademicYearsModel : PageModel
{
    private readonly AppDbContext _context;

    public AcademicYearsModel(AppDbContext context)
    {
        _context = context;
    }

    public List<AcademicYear> Years { get; set; } = new();

    public async Task OnGetAsync()
    {
        Years = await _context.AcademicYears.OrderByDescending(a => a.StartDate).ToListAsync();
    }

    public async Task<IActionResult> OnPostAddAsync(string label, DateTime startDate, DateTime endDate)
    {
        _context.AcademicYears.Add(new AcademicYear
        {
            Label = label,
            StartDate = startDate,
            EndDate = endDate,
            IsCurrent = false
        });
        await _context.SaveChangesAsync();
        TempData["Success"] = "Année académique ajoutée.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSetCurrentAsync(int id)
    {
        var allYears = await _context.AcademicYears.ToListAsync();
        foreach (var y in allYears)
        {
            y.IsCurrent = y.Id == id;
        }
        await _context.SaveChangesAsync();
        TempData["Success"] = "Année académique mise à jour.";
        return RedirectToPage();
    }
}
