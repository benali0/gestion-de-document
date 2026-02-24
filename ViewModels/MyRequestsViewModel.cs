using gestion_de_document.Models;

namespace gestion_de_document.ViewModels;

public class MyRequestsViewModel
{
    public List<DocumentRequest> Requests { get; set; } = new();
    public string? StatusFilter { get; set; }
}
