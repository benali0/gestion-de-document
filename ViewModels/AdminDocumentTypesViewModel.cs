using gestion_de_document.Models;

namespace gestion_de_document.ViewModels;

public class AdminDocumentTypesViewModel
{
    public List<DocumentType> DocTypes { get; set; } = new();
}
