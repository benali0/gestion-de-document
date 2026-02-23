using System.ComponentModel.DataAnnotations;
using gestion_de_document.Data;
using gestion_de_document.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Pages.Account;

public class RegisterModel : PageModel
{
    private readonly AppDbContext _context;

    public RegisterModel(AppDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ErrorMessage { get; set; }

    public List<Departement> Departements { get; set; } = new();

    public class InputModel
    {
        [Required(ErrorMessage = "Le nom est requis")]
        public string Nom { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le prénom est requis")]
        public string Prenom { get; set; } = string.Empty;

        [Required(ErrorMessage = "L'email est requis")]
        [EmailAddress(ErrorMessage = "Email invalide")]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Role { get; set; } = "Student";

        public string? Matricule { get; set; }
        public string? Classe { get; set; }
        public string? Grade { get; set; }
        public int? DepartementId { get; set; }

        [Required(ErrorMessage = "Le mot de passe est requis")]
        [MinLength(6, ErrorMessage = "Le mot de passe doit contenir au moins 6 caractères")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "La confirmation est requise")]
        [Compare("Password", ErrorMessage = "Les mots de passe ne correspondent pas")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public async Task OnGetAsync()
    {
        Departements = await _context.Departements.Where(d => d.IsActive).ToListAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Departements = await _context.Departements.Where(d => d.IsActive).ToListAsync();

        if (!ModelState.IsValid) return Page();

        if (await _context.Users.AnyAsync(u => u.Email == Input.Email))
        {
            ErrorMessage = "Cet email est déjà utilisé.";
            return Page();
        }

        var role = Enum.Parse<UserRole>(Input.Role);

        var user = new User
        {
            Nom = Input.Nom,
            Prenom = Input.Prenom,
            Email = Input.Email,
            Role = role,
            PasswordHash = BCryptHelper.HashPassword(Input.Password),
            Matricule = role == UserRole.Student ? Input.Matricule : null,
            Classe = role == UserRole.Student ? Input.Classe : null,
            Grade = role == UserRole.Teacher ? Input.Grade : null,
            DepartementId = Input.DepartementId
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Compte créé avec succès ! Connectez-vous.";
        return RedirectToPage("/Account/Login");
    }
}
