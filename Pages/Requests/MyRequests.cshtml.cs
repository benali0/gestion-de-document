using System.Security.Claims;
using gestion_de_document.Data;
using gestion_de_document.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Pages.Requests;

[Authorize]
public class MyRequestsModel : PageModel
{
    private readonly AppDbContext _context;

    public MyRequestsModel(AppDbContext context)
    {
        _context = context;
    }

    public List<DocumentRequest> Requests { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? StatusFilter { get; set; }

    public async Task OnGetAsync()
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var query = _context.DocumentRequests
            .Include(r => r.DocumentType)
            .Where(r => r.UserId == userId);

        if (!string.IsNullOrEmpty(StatusFilter) && Enum.TryParse<RequestStatus>(StatusFilter, out var status))
        {
            query = query.Where(r => r.Status == status);
        }

        Requests = await query.OrderByDescending(r => r.DateRequest).ToListAsync();
    }
}
