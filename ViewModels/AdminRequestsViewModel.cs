using gestion_de_document.Models;

namespace gestion_de_document.ViewModels;

public class AdminRequestsViewModel
{
    public List<DocumentRequest> RequestsList { get; set; } = new();
    public string? StatusFilter { get; set; }
    public string? SearchTerm { get; set; }
}
