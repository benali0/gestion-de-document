using gestion_de_document.Models;

namespace gestion_de_document.ViewModels;

public class AdminUsersViewModel
{
    public List<User> UsersList { get; set; } = new();
    public List<Departement> Departements { get; set; } = new();
    public string? RoleFilter { get; set; }
    public string? SearchTerm { get; set; }
}
