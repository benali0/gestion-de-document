using System.ComponentModel.DataAnnotations;

namespace gestion_de_document.Models;

public enum UserRole
{
    Student,
    Teacher,
    Admin
}

public class User
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Nom { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Prenom { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public UserRole Role { get; set; }

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    public string? Matricule { get; set; }
    public string? Classe { get; set; }
    public string? Grade { get; set; }

    public int? DepartementId { get; set; }
    public Departement? Departement { get; set; }

    public ICollection<DocumentRequest> DocumentRequests { get; set; } = new List<DocumentRequest>();
}
