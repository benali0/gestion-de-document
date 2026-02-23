using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using gestion_de_document.Data;
using gestion_de_document.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Pages.Account;

[Authorize]
public class ProfileModel : PageModel
{
    private readonly AppDbContext _context;

    public ProfileModel(AppDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public User? CurrentUser { get; set; }
    public List<Departement> Departements { get; set; } = new();
    public string? ErrorMessage { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Le nom est requis")]
        public string Nom { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le prénom est requis")]
        public string Prenom { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;
        public string? Matricule { get; set; }
        public string? Classe { get; set; }
        public string? Grade { get; set; }
        public int? DepartementId { get; set; }

        [MinLength(6, ErrorMessage = "Le mot de passe doit contenir au moins 6 caractères")]
        public string? NewPassword { get; set; }
    }

    private int GetUserId() => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    public async Task OnGetAsync()
    {
        Departements = await _context.Departements.Where(d => d.IsActive).ToListAsync();
        CurrentUser = await _context.Users.Include(u => u.Departement).FirstOrDefaultAsync(u => u.Id == GetUserId());
        if (CurrentUser != null)
        {
            Input.Nom = CurrentUser.Nom;
            Input.Prenom = CurrentUser.Prenom;
            Input.Email = CurrentUser.Email;
            Input.Matricule = CurrentUser.Matricule;
            Input.Classe = CurrentUser.Classe;
            Input.Grade = CurrentUser.Grade;
            Input.DepartementId = CurrentUser.DepartementId;
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Departements = await _context.Departements.Where(d => d.IsActive).ToListAsync();
        CurrentUser = await _context.Users.Include(u => u.Departement).FirstOrDefaultAsync(u => u.Id == GetUserId());

        if (!ModelState.IsValid || CurrentUser == null) return Page();

        CurrentUser.Nom = Input.Nom;
        CurrentUser.Prenom = Input.Prenom;
        CurrentUser.Matricule = Input.Matricule;
        CurrentUser.Classe = Input.Classe;
        CurrentUser.Grade = Input.Grade;
        CurrentUser.DepartementId = Input.DepartementId;

        if (!string.IsNullOrEmpty(Input.NewPassword))
        {
            CurrentUser.PasswordHash = BCryptHelper.HashPassword(Input.NewPassword);
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Profil mis à jour avec succès.";
        return RedirectToPage();
    }
}
