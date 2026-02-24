using System.ComponentModel.DataAnnotations;
using gestion_de_document.Models;

namespace gestion_de_document.ViewModels;

public class ProfileViewModel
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

    public User? CurrentUser { get; set; }
    public List<Departement> Departements { get; set; } = new();
}
