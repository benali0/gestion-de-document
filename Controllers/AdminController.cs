using gestion_de_document.Data;
using gestion_de_document.Models;
using gestion_de_document.Services;
using gestion_de_document.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly AppDbContext _context;
    private readonly PdfGeneratorService _pdfService;

    public AdminController(AppDbContext context, PdfGeneratorService pdfService)
    {
        _context = context;
        _pdfService = pdfService;
    }

    // ==================== DASHBOARD ====================

    public async Task<IActionResult> Dashboard()
    {
        var model = new AdminDashboardViewModel
        {
            TotalUsers = await _context.Users.CountAsync(),
            StudentCount = await _context.Users.CountAsync(u => u.Role == UserRole.Student),
            TeacherCount = await _context.Users.CountAsync(u => u.Role == UserRole.Teacher),
            TotalRequests = await _context.DocumentRequests.CountAsync(),
            PendingRequests = await _context.DocumentRequests.CountAsync(r => r.Status == RequestStatus.Pending),
            ApprovedRequests = await _context.DocumentRequests.CountAsync(r => r.Status == RequestStatus.Approved),
            RejectedRequests = await _context.DocumentRequests.CountAsync(r => r.Status == RequestStatus.Rejected),
            RecentPending = await _context.DocumentRequests
                .Include(r => r.User)
                .Include(r => r.DocumentType)
                .Where(r => r.Status == RequestStatus.Pending)
                .OrderByDescending(r => r.DateRequest)
                .Take(10)
                .ToListAsync()
        };
        return View(model);
    }

    // ==================== USERS ====================

    [HttpGet]
    public async Task<IActionResult> Users(string? roleFilter, string? searchTerm)
    {
        var query = _context.Users.Include(u => u.Departement).AsQueryable();

        if (!string.IsNullOrEmpty(roleFilter) && Enum.TryParse<UserRole>(roleFilter, out var role))
            query = query.Where(u => u.Role == role);

        if (!string.IsNullOrEmpty(searchTerm))
            query = query.Where(u => u.Nom.Contains(searchTerm) || u.Prenom.Contains(searchTerm) || u.Email.Contains(searchTerm));

        var model = new AdminUsersViewModel
        {
            UsersList = await query.OrderBy(u => u.Nom).ToListAsync(),
            Departements = await _context.Departements.Where(d => d.IsActive).ToListAsync(),
            RoleFilter = roleFilter,
            SearchTerm = searchTerm
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddUser(string nom, string prenom, string email, string role, int? departementId, string password)
    {
        if (await _context.Users.AnyAsync(u => u.Email == email))
        {
            TempData["Error"] = "Cet email existe déjà.";
            return RedirectToAction(nameof(Users));
        }

        var userRole = Enum.Parse<UserRole>(role);
        var user = new User
        {
            Nom = nom,
            Prenom = prenom,
            Email = email,
            Role = userRole,
            PasswordHash = BCryptHelper.HashPassword(password),
            DepartementId = departementId
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Utilisateur ajouté avec succès.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user != null && user.Id != 1)
        {
            var requests = await _context.DocumentRequests.Where(r => r.UserId == userId).ToListAsync();
            _context.DocumentRequests.RemoveRange(requests);
            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Utilisateur supprimé.";
        }
        return RedirectToAction(nameof(Users));
    }

    [HttpGet]
    public async Task<IActionResult> EditUser(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null) return RedirectToAction(nameof(Users));

        var model = new EditUserViewModel
        {
            Id = user.Id,
            Nom = user.Nom,
            Prenom = user.Prenom,
            Email = user.Email,
            Role = user.Role.ToString(),
            Matricule = user.Matricule,
            Classe = user.Classe,
            Grade = user.Grade,
            DepartementId = user.DepartementId,
            Departements = await _context.Departements.Where(d => d.IsActive).ToListAsync()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(EditUserViewModel model)
    {
        model.Departements = await _context.Departements.Where(d => d.IsActive).ToListAsync();
        if (!ModelState.IsValid) return View(model);

        var user = await _context.Users.FindAsync(model.Id);
        if (user == null) return RedirectToAction(nameof(Users));

        user.Nom = model.Nom;
        user.Prenom = model.Prenom;
        user.Email = model.Email;
        user.Role = Enum.Parse<UserRole>(model.Role);
        user.Matricule = model.Matricule;
        user.Classe = model.Classe;
        user.Grade = model.Grade;
        user.DepartementId = model.DepartementId;

        if (!string.IsNullOrEmpty(model.NewPassword))
        {
            user.PasswordHash = BCryptHelper.HashPassword(model.NewPassword);
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Utilisateur modifié avec succès.";
        return RedirectToAction(nameof(Users));
    }

    // ==================== REQUESTS ====================

    [HttpGet]
    public async Task<IActionResult> Requests(string? statusFilter, string? searchTerm)
    {
        var query = _context.DocumentRequests
            .Include(r => r.User)
            .Include(r => r.DocumentType)
            .AsQueryable();

        if (!string.IsNullOrEmpty(statusFilter) && Enum.TryParse<RequestStatus>(statusFilter, out var status))
            query = query.Where(r => r.Status == status);

        if (!string.IsNullOrEmpty(searchTerm))
            query = query.Where(r => r.User.Nom.Contains(searchTerm) || r.User.Prenom.Contains(searchTerm));

        var model = new AdminRequestsViewModel
        {
            RequestsList = await query.OrderByDescending(r => r.DateRequest).ToListAsync(),
            StatusFilter = statusFilter,
            SearchTerm = searchTerm
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveRequest(int requestId)
    {
        var request = await _context.DocumentRequests
            .Include(r => r.User).ThenInclude(u => u.Departement)
            .Include(r => r.DocumentType)
            .FirstOrDefaultAsync(r => r.Id == requestId);

        if (request == null || request.Status != RequestStatus.Pending)
        {
            TempData["Error"] = "Demande introuvable ou déjà traitée.";
            return RedirectToAction(nameof(Requests));
        }

        var verificationCode = request.VerificationCode ?? $"VER-{Guid.NewGuid().ToString()[..8].ToUpper()}";
        request.VerificationCode = verificationCode;

        var filePath = _pdfService.GenerateDocument(request, verificationCode);
        request.GeneratedFilePath = filePath;
        request.Status = RequestStatus.Approved;
        request.DateValidation = DateTime.Now;

        await _context.SaveChangesAsync();
        TempData["Success"] = $"Demande #{requestId} validée. Document PDF généré.";
        return RedirectToAction(nameof(Requests));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectRequest(int requestId, string reason)
    {
        var request = await _context.DocumentRequests.FindAsync(requestId);
        if (request == null || request.Status != RequestStatus.Pending)
        {
            TempData["Error"] = "Demande introuvable ou déjà traitée.";
            return RedirectToAction(nameof(Requests));
        }

        request.Status = RequestStatus.Rejected;
        request.RejectionReason = reason;
        request.DateValidation = DateTime.Now;

        await _context.SaveChangesAsync();
        TempData["Success"] = $"Demande #{requestId} refusée.";
        return RedirectToAction(nameof(Requests));
    }

    // ==================== DOCUMENT TYPES ====================

    [HttpGet]
    public async Task<IActionResult> DocumentTypes()
    {
        var model = new AdminDocumentTypesViewModel
        {
            DocTypes = await _context.DocumentTypes.OrderBy(d => d.ForRole).ThenBy(d => d.Name).ToListAsync()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddDocumentType(string name, string forRole)
    {
        var role = Enum.Parse<UserRole>(forRole);
        _context.DocumentTypes.Add(new DocumentType { Name = name, ForRole = role });
        await _context.SaveChangesAsync();
        TempData["Success"] = "Type de document ajouté.";
        return RedirectToAction(nameof(DocumentTypes));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleDocumentType(int id)
    {
        var dt = await _context.DocumentTypes.FindAsync(id);
        if (dt != null)
        {
            dt.IsActive = !dt.IsActive;
            await _context.SaveChangesAsync();
            TempData["Success"] = dt.IsActive ? "Type activé." : "Type désactivé.";
        }
        return RedirectToAction(nameof(DocumentTypes));
    }

    // ==================== DEPARTEMENTS ====================

    [HttpGet]
    public async Task<IActionResult> Departements()
    {
        var model = new AdminDepartementsViewModel
        {
            DeptList = await _context.Departements.Include(d => d.Users).OrderBy(d => d.Name).ToListAsync()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddDepartement(string name)
    {
        _context.Departements.Add(new Departement { Name = name });
        await _context.SaveChangesAsync();
        TempData["Success"] = "Département ajouté.";
        return RedirectToAction(nameof(Departements));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleDepartement(int id)
    {
        var dept = await _context.Departements.FindAsync(id);
        if (dept != null)
        {
            dept.IsActive = !dept.IsActive;
            await _context.SaveChangesAsync();
            TempData["Success"] = dept.IsActive ? "Département activé." : "Département désactivé.";
        }
        return RedirectToAction(nameof(Departements));
    }

    // ==================== ACADEMIC YEARS ====================

    [HttpGet]
    public async Task<IActionResult> AcademicYears()
    {
        var model = new AdminAcademicYearsViewModel
        {
            Years = await _context.AcademicYears.OrderByDescending(a => a.StartDate).ToListAsync()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAcademicYear(string label, DateTime startDate, DateTime endDate)
    {
        _context.AcademicYears.Add(new AcademicYear
        {
            Label = label,
            StartDate = startDate,
            EndDate = endDate,
            IsCurrent = false
        });
        await _context.SaveChangesAsync();
        TempData["Success"] = "Année académique ajoutée.";
        return RedirectToAction(nameof(AcademicYears));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetCurrentYear(int id)
    {
        var allYears = await _context.AcademicYears.ToListAsync();
        foreach (var y in allYears)
        {
            y.IsCurrent = y.Id == id;
        }
        await _context.SaveChangesAsync();
        TempData["Success"] = "Année académique mise à jour.";
        return RedirectToAction(nameof(AcademicYears));
    }
}
