using gestion_de_document.Data;
using gestion_de_document.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Pages.Admin;

[Authorize(Roles = "Admin")]
public class DashboardModel : PageModel
{
    private readonly AppDbContext _context;

    public DashboardModel(AppDbContext context)
    {
        _context = context;
    }

    public int TotalUsers { get; set; }
    public int StudentCount { get; set; }
    public int TeacherCount { get; set; }
    public int TotalRequests { get; set; }
    public int PendingRequests { get; set; }
    public int ApprovedRequests { get; set; }
    public int RejectedRequests { get; set; }
    public List<DocumentRequest> RecentPending { get; set; } = new();

    public async Task OnGetAsync()
    {
        TotalUsers = await _context.Users.CountAsync();
        StudentCount = await _context.Users.CountAsync(u => u.Role == UserRole.Student);
        TeacherCount = await _context.Users.CountAsync(u => u.Role == UserRole.Teacher);
        TotalRequests = await _context.DocumentRequests.CountAsync();
        PendingRequests = await _context.DocumentRequests.CountAsync(r => r.Status == RequestStatus.Pending);
        ApprovedRequests = await _context.DocumentRequests.CountAsync(r => r.Status == RequestStatus.Approved);
        RejectedRequests = await _context.DocumentRequests.CountAsync(r => r.Status == RequestStatus.Rejected);

        RecentPending = await _context.DocumentRequests
            .Include(r => r.User)
            .Include(r => r.DocumentType)
            .Where(r => r.Status == RequestStatus.Pending)
            .OrderByDescending(r => r.DateRequest)
            .Take(10)
            .ToListAsync();
    }
}
