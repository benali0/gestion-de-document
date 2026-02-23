using gestion_de_document.Data;
using gestion_de_document.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Pages.Admin;

[Authorize(Roles = "Admin")]
public class DocumentTypesModel : PageModel
{
    private readonly AppDbContext _context;

    public DocumentTypesModel(AppDbContext context)
    {
        _context = context;
    }

    public List<DocumentType> DocTypes { get; set; } = new();

    public async Task OnGetAsync()
    {
        DocTypes = await _context.DocumentTypes.OrderBy(d => d.ForRole).ThenBy(d => d.Name).ToListAsync();
    }

    public async Task<IActionResult> OnPostAddAsync(string name, string forRole)
    {
        var role = Enum.Parse<UserRole>(forRole);
        _context.DocumentTypes.Add(new DocumentType { Name = name, ForRole = role });
        await _context.SaveChangesAsync();
        TempData["Success"] = "Type de document ajouté.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleAsync(int id)
    {
        var dt = await _context.DocumentTypes.FindAsync(id);
        if (dt != null)
        {
            dt.IsActive = !dt.IsActive;
            await _context.SaveChangesAsync();
            TempData["Success"] = dt.IsActive ? "Type activé." : "Type désactivé.";
        }
        return RedirectToPage();
    }
}
