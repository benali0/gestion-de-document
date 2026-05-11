using System.Security.Claims;
using System.Diagnostics;
using gestion_de_document.Data;
using gestion_de_document.Models;
using gestion_de_document.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _context;

    public HomeController(AppDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToAction("Login", "Account");

        var role = User.FindFirst(ClaimTypes.Role)?.Value;
        return role == "Admin"
            ? RedirectToAction("Dashboard", "Admin")
            : RedirectToAction(nameof(Dashboard));
    }

    [Authorize]
    public async Task<IActionResult> Dashboard()
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var currentUser = await _context.Users.Include(u => u.Departement).FirstOrDefaultAsync(u => u.Id == userId);

        var requests = _context.DocumentRequests
            .Include(r => r.DocumentType)
            .Where(r => r.UserId == userId);

        var model = new DashboardViewModel
        {
            CurrentUser = currentUser,
            TotalRequests = await requests.CountAsync(),
            PendingRequests = await requests.CountAsync(r => r.Status == RequestStatus.Pending),
            ApprovedRequests = await requests.CountAsync(r => r.Status == RequestStatus.Approved),
            RejectedRequests = await requests.CountAsync(r => r.Status == RequestStatus.Rejected),
            RecentRequests = await requests.OrderByDescending(r => r.DateRequest).Take(5).ToListAsync()
        };

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
