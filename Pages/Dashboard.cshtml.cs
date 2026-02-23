using System.Security.Claims;
using gestion_de_document.Data;
using gestion_de_document.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Pages;

[Authorize]
public class DashboardModel : PageModel
{
    private readonly AppDbContext _context;

    public DashboardModel(AppDbContext context)
    {
        _context = context;
    }

    public User? CurrentUser { get; set; }
    public List<DocumentRequest> RecentRequests { get; set; } = new();
    public int TotalRequests { get; set; }
    public int PendingRequests { get; set; }
    public int ApprovedRequests { get; set; }
    public int RejectedRequests { get; set; }

    public async Task OnGetAsync()
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        CurrentUser = await _context.Users.Include(u => u.Departement).FirstOrDefaultAsync(u => u.Id == userId);

        var requests = _context.DocumentRequests
            .Include(r => r.DocumentType)
            .Where(r => r.UserId == userId);

        TotalRequests = await requests.CountAsync();
        PendingRequests = await requests.CountAsync(r => r.Status == RequestStatus.Pending);
        ApprovedRequests = await requests.CountAsync(r => r.Status == RequestStatus.Approved);
        RejectedRequests = await requests.CountAsync(r => r.Status == RequestStatus.Rejected);

        RecentRequests = await requests
            .OrderByDescending(r => r.DateRequest)
            .Take(5)
            .ToListAsync();
    }
}
