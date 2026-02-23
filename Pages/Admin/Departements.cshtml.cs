using gestion_de_document.Data;
using gestion_de_document.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Pages.Admin;

[Authorize(Roles = "Admin")]
public class DepartementsModel : PageModel
{
    private readonly AppDbContext _context;

    public DepartementsModel(AppDbContext context)
    {
        _context = context;
    }

    public List<Departement> DeptList { get; set; } = new();

    public async Task OnGetAsync()
    {
        DeptList = await _context.Departements.Include(d => d.Users).OrderBy(d => d.Name).ToListAsync();
    }

    public async Task<IActionResult> OnPostAddAsync(string name)
    {
        _context.Departements.Add(new Departement { Name = name });
        await _context.SaveChangesAsync();
        TempData["Success"] = "Département ajouté.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleAsync(int id)
    {
        var dept = await _context.Departements.FindAsync(id);
        if (dept != null)
        {
            dept.IsActive = !dept.IsActive;
            await _context.SaveChangesAsync();
            TempData["Success"] = dept.IsActive ? "Département activé." : "Département désactivé.";
        }
        return RedirectToPage();
    }
}
