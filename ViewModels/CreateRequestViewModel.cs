using gestion_de_document.Models;

namespace gestion_de_document.ViewModels;

public class CreateRequestViewModel
{
    public List<DocumentType> DocumentTypes { get; set; } = new();
    public int DocumentTypeId { get; set; }
}
