using gestion_de_document.Data;
using gestion_de_document.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Pages.Admin;

[Authorize(Roles = "Admin")]
public class UsersModel : PageModel
{
    private readonly AppDbContext _context;

    public UsersModel(AppDbContext context)
    {
        _context = context;
    }

    public List<User> UsersList { get; set; } = new();
    public List<Departement> Departements { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? RoleFilter { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? SearchTerm { get; set; }

    public async Task OnGetAsync()
    {
        Departements = await _context.Departements.Where(d => d.IsActive).ToListAsync();

        var query = _context.Users.Include(u => u.Departement).AsQueryable();

        if (!string.IsNullOrEmpty(RoleFilter) && Enum.TryParse<UserRole>(RoleFilter, out var role))
            query = query.Where(u => u.Role == role);

        if (!string.IsNullOrEmpty(SearchTerm))
            query = query.Where(u => u.Nom.Contains(SearchTerm) || u.Prenom.Contains(SearchTerm) || u.Email.Contains(SearchTerm));

        UsersList = await query.OrderBy(u => u.Nom).ToListAsync();
    }

    public async Task<IActionResult> OnPostAddAsync(string nom, string prenom, string email, string role, int? departementId, string password)
    {
        if (await _context.Users.AnyAsync(u => u.Email == email))
        {
            TempData["Error"] = "Cet email existe déjà.";
            return RedirectToPage();
        }

        var userRole = Enum.Parse<UserRole>(role);
        var user = new User
        {
            Nom = nom,
            Prenom = prenom,
            Email = email,
            Role = userRole,
            PasswordHash = BCryptHelper.HashPassword(password),
            DepartementId = departementId
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Utilisateur ajouté avec succès.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user != null && user.Id != 1)
        {
            var requests = await _context.DocumentRequests.Where(r => r.UserId == userId).ToListAsync();
            _context.DocumentRequests.RemoveRange(requests);
            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Utilisateur supprimé.";
        }
        return RedirectToPage();
    }
}
