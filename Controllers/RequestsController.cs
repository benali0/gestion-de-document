using System.Security.Claims;
using gestion_de_document.Data;
using gestion_de_document.Models;
using gestion_de_document.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace gestion_de_document.Controllers;

// Toutes les actions nécessitent une authentification
[Authorize]
public class RequestsController : Controller
{
    private readonly AppDbContext _context;

    public RequestsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var role = Enum.Parse<UserRole>(User.FindFirst(ClaimTypes.Role)!.Value);
        var model = new CreateRequestViewModel
        {
            DocumentTypes = await _context.DocumentTypes
                .Where(d => d.ForRole == role && d.IsActive)
                .OrderBy(d => d.Name)
                .ToListAsync()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int documentTypeId)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var role = Enum.Parse<UserRole>(User.FindFirst(ClaimTypes.Role)!.Value);

        if (documentTypeId <= 0)
        {
            TempData["Error"] = "Veuillez sélectionner un type de document.";
            return RedirectToAction(nameof(Create));
        }

        var existingPending = await _context.DocumentRequests
            .AnyAsync(r => r.UserId == userId && r.DocumentTypeId == documentTypeId && r.Status == RequestStatus.Pending);

        if (existingPending)
        {
            // Règle métier: un utilisateur ne peut pas avoir 2 demandes "Pending" pour le même type.
            TempData["Error"] = "Vous avez déjà une demande en attente pour ce type de document.";
            return RedirectToAction(nameof(Create));
        }

        var request = new DocumentRequest
        {
            UserId = userId,
            DocumentTypeId = documentTypeId,
            Status = RequestStatus.Pending,
            DateRequest = DateTime.Now,
            // Format VER-XXXXXXXX (8 caractères majuscules)
            VerificationCode = $"VER-{Guid.NewGuid().ToString()[..8].ToUpper()}"
        };

        _context.DocumentRequests.Add(request);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Votre demande a été soumise avec succès !";
        return RedirectToAction(nameof(MyRequests));
    }

    [HttpGet]
    public async Task<IActionResult> MyRequests(string? statusFilter)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var query = _context.DocumentRequests
            .Include(r => r.DocumentType)
            .Where(r => r.UserId == userId);

        if (!string.IsNullOrEmpty(statusFilter) && Enum.TryParse<RequestStatus>(statusFilter, out var status))
        {
            query = query.Where(r => r.Status == status);
        }

        var model = new MyRequestsViewModel
        {
            Requests = await query.OrderByDescending(r => r.DateRequest).ToListAsync(),
            StatusFilter = statusFilter
        };
        return View(model);
    }
}
