using System.ComponentModel.DataAnnotations;
using gestion_de_document.Models;

namespace gestion_de_document.ViewModels;

public class EditUserViewModel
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

    public List<Departement> Departements { get; set; } = new();
}
