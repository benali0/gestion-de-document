using System.Security.Claims;
using gestion_de_document.Data;
using gestion_de_document.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Pages.Requests;

[Authorize]
public class CreateModel : PageModel
{
    private readonly AppDbContext _context;

    public CreateModel(AppDbContext context)
    {
        _context = context;
    }

    public List<DocumentType> DocumentTypes { get; set; } = new();

    [BindProperty]
    public int DocumentTypeId { get; set; }

    public async Task OnGetAsync()
    {
        var role = Enum.Parse<UserRole>(User.FindFirst(ClaimTypes.Role)!.Value);
        DocumentTypes = await _context.DocumentTypes
            .Where(d => d.ForRole == role && d.IsActive)
            .OrderBy(d => d.Name)
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var role = Enum.Parse<UserRole>(User.FindFirst(ClaimTypes.Role)!.Value);

        if (DocumentTypeId <= 0)
        {
            TempData["Error"] = "Veuillez sélectionner un type de document.";
            DocumentTypes = await _context.DocumentTypes.Where(d => d.ForRole == role && d.IsActive).OrderBy(d => d.Name).ToListAsync();
            return Page();
        }

        // Check if there's already a pending request for the same doc type
        var existingPending = await _context.DocumentRequests
            .AnyAsync(r => r.UserId == userId && r.DocumentTypeId == DocumentTypeId && r.Status == RequestStatus.Pending);

        if (existingPending)
        {
            TempData["Error"] = "Vous avez déjà une demande en attente pour ce type de document.";
            DocumentTypes = await _context.DocumentTypes.Where(d => d.ForRole == role && d.IsActive).OrderBy(d => d.Name).ToListAsync();
            return Page();
        }

        var request = new DocumentRequest
        {
            UserId = userId,
            DocumentTypeId = DocumentTypeId,
            Status = RequestStatus.Pending,
            DateRequest = DateTime.Now,
            VerificationCode = $"VER-{Guid.NewGuid().ToString()[..8].ToUpper()}"
        };

        _context.DocumentRequests.Add(request);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Votre demande a été soumise avec succès !";
        return RedirectToPage("/Requests/MyRequests");
    }
}
