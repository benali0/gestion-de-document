using System.Security.Claims;
using gestion_de_document.Data;
using gestion_de_document.Models;
using gestion_de_document.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Controllers;

public class AccountController : Controller
{
    private readonly AppDbContext _context;

    public AccountController(AppDbContext context)
    {
        _context = context;
    }

    // GET: /Account/Login
    [HttpGet]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectBasedOnRole();
        return View();
    }

    // POST: /Account/Login
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _context.Users
            .Include(u => u.Departement)
            .FirstOrDefaultAsync(u => u.Email == model.Email);

        if (user == null || !BCryptHelper.VerifyPassword(model.Password, user.PasswordHash))
        {
            ViewBag.ErrorMessage = "Email ou mot de passe incorrect.";
            return View(model);
        }

        // Création du cookie d'authentification avec claims (NameIdentifier, Name, Email, Role)
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, $"{user.Prenom} {user.Nom}"),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("Role", user.Role.ToString())
        };

        var identity = new ClaimsIdentity(claims, "CookieAuth");
        var principal = new ClaimsPrincipal(identity);
        
        // Création du cookie d'authentification avec claims (NameIdentifier, Name, Email, Role)
        await HttpContext.SignInAsync("CookieAuth", principal);

        return RedirectBasedOnRole(user.Role.ToString());
    }

    // GET: /Account/Register
    [HttpGet]
    public async Task<IActionResult> Register()
    {
        var model = new RegisterViewModel
        {
            Departements = await _context.Departements.Where(d => d.IsActive).ToListAsync()
        };
        return View(model);
    }

    // POST: /Account/Register
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        model.Departements = await _context.Departements.Where(d => d.IsActive).ToListAsync();
        if (!ModelState.IsValid) return View(model);

        if (await _context.Users.AnyAsync(u => u.Email == model.Email))
        {
            ViewBag.ErrorMessage = "Cet email est déjà utilisé.";
            return View(model);
        }

        var role = Enum.Parse<UserRole>(model.Role);
        var user = new User
        {
            Nom = model.Nom,
            Prenom = model.Prenom,
            Email = model.Email,
            Role = role,
            PasswordHash = BCryptHelper.HashPassword(model.Password),
            Matricule = role == UserRole.Student ? model.Matricule : null,
            Classe = role == UserRole.Student ? model.Classe : null,
            Grade = role == UserRole.Teacher ? model.Grade : null,
            DepartementId = model.DepartementId
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Compte créé avec succès ! Connectez-vous.";
        return RedirectToAction(nameof(Login));
    }

    // Attribut d'autorisation - redirige vers LoginPath si non authentifié
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var userId = GetUserId();
        var currentUser = await _context.Users.Include(u => u.Departement).FirstOrDefaultAsync(u => u.Id == userId);
        if (currentUser == null) return RedirectToAction(nameof(Login));

        var model = new ProfileViewModel
        {
            Nom = currentUser.Nom,
            Prenom = currentUser.Prenom,
            Email = currentUser.Email,
            Matricule = currentUser.Matricule,
            Classe = currentUser.Classe,
            Grade = currentUser.Grade,
            DepartementId = currentUser.DepartementId,
            CurrentUser = currentUser,
            Departements = await _context.Departements.Where(d => d.IsActive).ToListAsync()
        };
        return View(model);
    }

    // Attribut d'autorisation - redirige vers LoginPath si non authentifié
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var userId = GetUserId();
        var currentUser = await _context.Users.Include(u => u.Departement).FirstOrDefaultAsync(u => u.Id == userId);
        model.CurrentUser = currentUser;
        model.Departements = await _context.Departements.Where(d => d.IsActive).ToListAsync();

        if (!ModelState.IsValid || currentUser == null) return View(model);

        currentUser.Nom = model.Nom;
        currentUser.Prenom = model.Prenom;
        currentUser.Matricule = model.Matricule;
        currentUser.Classe = model.Classe;
        currentUser.Grade = model.Grade;
        currentUser.DepartementId = model.DepartementId;

        if (!string.IsNullOrEmpty(model.NewPassword))
        {
            currentUser.PasswordHash = BCryptHelper.HashPassword(model.NewPassword);
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Profil mis à jour avec succès.";
        return RedirectToAction(nameof(Profile));
    }

    // POST: /Account/Logout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        // Suppression du cookie d'authentification
        await HttpContext.SignOutAsync("CookieAuth");
        return RedirectToAction(nameof(Login));
    }

    // GET: /Account/AccessDenied
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private int GetUserId() => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    private IActionResult RedirectBasedOnRole(string? role = null)
    {
        role ??= User.FindFirst(ClaimTypes.Role)?.Value;
        return role == "Admin" ? Redirect("/Admin/Dashboard") : Redirect("/Dashboard");
    }
}
