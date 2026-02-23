using System.ComponentModel.DataAnnotations;
using gestion_de_document.Data;
using gestion_de_document.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Pages.Admin;

[Authorize(Roles = "Admin")]
public class EditUserModel : PageModel
{
    private readonly AppDbContext _context;

    public EditUserModel(AppDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public List<Departement> Departements { get; set; } = new();
    public string? ErrorMessage { get; set; }

    public class InputModel
    {
        public int Id { get; set; }

        [Required]
        public string Nom { get; set; } = string.Empty;

        [Required]
        public string Prenom { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Role { get; set; } = "Student";

        public string? Matricule { get; set; }
        public string? Classe { get; set; }
        public string? Grade { get; set; }
        public int? DepartementId { get; set; }
        public string? NewPassword { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Departements = await _context.Departements.Where(d => d.IsActive).ToListAsync();
        var user = await _context.Users.FindAsync(id);
        if (user == null) return RedirectToPage("/Admin/Users");

        Input = new InputModel
        {
            Id = user.Id,
            Nom = user.Nom,
            Prenom = user.Prenom,
            Email = user.Email,
            Role = user.Role.ToString(),
            Matricule = user.Matricule,
            Classe = user.Classe,
            Grade = user.Grade,
            DepartementId = user.DepartementId
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Departements = await _context.Departements.Where(d => d.IsActive).ToListAsync();
        if (!ModelState.IsValid) return Page();

        var user = await _context.Users.FindAsync(Input.Id);
        if (user == null) return RedirectToPage("/Admin/Users");

        user.Nom = Input.Nom;
        user.Prenom = Input.Prenom;
        user.Email = Input.Email;
        user.Role = Enum.Parse<UserRole>(Input.Role);
        user.Matricule = Input.Matricule;
        user.Classe = Input.Classe;
        user.Grade = Input.Grade;
        user.DepartementId = Input.DepartementId;

        if (!string.IsNullOrEmpty(Input.NewPassword))
        {
            user.PasswordHash = BCryptHelper.HashPassword(Input.NewPassword);
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Utilisateur modifié avec succès.";
        return RedirectToPage("/Admin/Users");
    }
}
