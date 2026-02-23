using gestion_de_document.Data;
using gestion_de_document.Models;
using gestion_de_document.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Pages.Admin;

[Authorize(Roles = "Admin")]
public class RequestsModel : PageModel
{
    private readonly AppDbContext _context;
    private readonly PdfGeneratorService _pdfService;

    public RequestsModel(AppDbContext context, PdfGeneratorService pdfService)
    {
        _context = context;
        _pdfService = pdfService;
    }

    public List<DocumentRequest> RequestsList { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? StatusFilter { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? SearchTerm { get; set; }

    public async Task OnGetAsync()
    {
        var query = _context.DocumentRequests
            .Include(r => r.User)
            .Include(r => r.DocumentType)
            .AsQueryable();

        if (!string.IsNullOrEmpty(StatusFilter) && Enum.TryParse<RequestStatus>(StatusFilter, out var status))
            query = query.Where(r => r.Status == status);

        if (!string.IsNullOrEmpty(SearchTerm))
            query = query.Where(r => r.User.Nom.Contains(SearchTerm) || r.User.Prenom.Contains(SearchTerm));

        RequestsList = await query.OrderByDescending(r => r.DateRequest).ToListAsync();
    }

    public async Task<IActionResult> OnPostApproveAsync(int requestId)
    {
        var request = await _context.DocumentRequests
            .Include(r => r.User).ThenInclude(u => u.Departement)
            .Include(r => r.DocumentType)
            .FirstOrDefaultAsync(r => r.Id == requestId);

        if (request == null || request.Status != RequestStatus.Pending)
        {
            TempData["Error"] = "Demande introuvable ou déjà traitée.";
            return RedirectToPage();
        }

        var verificationCode = request.VerificationCode ?? $"VER-{Guid.NewGuid().ToString()[..8].ToUpper()}";
        request.VerificationCode = verificationCode;

        var filePath = _pdfService.GenerateDocument(request, verificationCode);
        request.GeneratedFilePath = filePath;
        request.Status = RequestStatus.Approved;
        request.DateValidation = DateTime.Now;

        await _context.SaveChangesAsync();
        TempData["Success"] = $"Demande #{requestId} validée. Document PDF généré.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRejectAsync(int requestId, string reason)
    {
        var request = await _context.DocumentRequests.FindAsync(requestId);
        if (request == null || request.Status != RequestStatus.Pending)
        {
            TempData["Error"] = "Demande introuvable ou déjà traitée.";
            return RedirectToPage();
        }

        request.Status = RequestStatus.Rejected;
        request.RejectionReason = reason;
        request.DateValidation = DateTime.Now;

        await _context.SaveChangesAsync();
        TempData["Success"] = $"Demande #{requestId} refusée.";
        return RedirectToPage();
    }
}
