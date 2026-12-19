using System.Security.Claims;
using Darna.Models;
using Darna.Services;
using Darna.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Darna.Controllers;

[Authorize]
public class ReservationsController : Controller
{
    private readonly IReservationService _service;

    public ReservationsController(IReservationService service)
    {
        _service = service;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // /Reservations -> redirige vers la bonne liste selon le rôle
    public IActionResult Index()
    {
        if (User.IsInRole(Roles.Owner)) return RedirectToAction(nameof(OwnerRequests));
        if (User.IsInRole(Roles.Tenant)) return RedirectToAction(nameof(MyReservations));
        return RedirectToAction("Index", "Properties");
    }

    // ---------------- Locataire : créer une demande ----------------
    [HttpGet]
    [Authorize(Roles = Roles.Tenant)]
    public async Task<IActionResult> Create(int propertyId)
    {
        var property = await _service.GetPropertyAsync(propertyId);
        if (property == null) return NotFound();

        var vm = new CreateReservationViewModel
        {
            PropertyId = property.Id,
            PropertyTitle = property.Title,
            PropertyCity = property.City,
            MonthlyRent = property.MonthlyRent,
            Deposit = property.Deposit
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Tenant)]
    public async Task<IActionResult> Create(CreateReservationViewModel vm)
    {
        var property = await _service.GetPropertyAsync(vm.PropertyId);
        if (property == null) return NotFound();

        // On recharge toujours les infos d'affichage depuis la base
        vm.PropertyTitle = property.Title;
        vm.PropertyCity = property.City;
        vm.MonthlyRent = property.MonthlyRent;
        vm.Deposit = property.Deposit;

        if (!ModelState.IsValid) return View(vm);

        var result = await _service.CreateAsync(vm, CurrentUserId);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(vm);
        }

        TempData["Success"] = "Votre demande a été envoyée au propriétaire.";
        return RedirectToAction(nameof(Details), new { id = result.Data });
    }

    // ---------------- Listes ----------------
    [Authorize(Roles = Roles.Tenant)]
    public async Task<IActionResult> MyReservations()
    {
        var list = await _service.GetByTenantAsync(CurrentUserId);
        return View(list);
    }

    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> OwnerRequests()
    {
        var list = await _service.GetByOwnerAsync(CurrentUserId);
        return View(list);
    }

    // ---------------- Détails ----------------
    public async Task<IActionResult> Details(int id)
    {
        var reservation = await _service.GetByIdAsync(id);
        if (reservation == null) return NotFound();

        var isParticipant = reservation.TenantId == CurrentUserId
                            || reservation.Property.OwnerId == CurrentUserId
                            || User.IsInRole(Roles.Admin);
        if (!isParticipant) return Forbid();

        return View(reservation);
    }

    // ---------------- Actions ----------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> Accept(int id, string? returnTo)
    {
        var result = await _service.AcceptAsync(id, CurrentUserId);
        TempData[result.Success ? "Success" : "Error"] =
            result.Success ? "Demande acceptée. Le contrat de location a été généré." : result.Error;

        return returnTo == "list"
            ? RedirectToAction(nameof(OwnerRequests))
            : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> Reject(int id, string? reason)
    {
        var result = await _service.RejectAsync(id, CurrentUserId, reason);
        TempData[result.Success ? "Success" : "Error"] =
            result.Success ? "Demande refusée." : result.Error;

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? reason)
    {
        var result = await _service.CancelAsync(id, CurrentUserId, reason);
        TempData[result.Success ? "Success" : "Error"] =
            result.Success ? "Réservation annulée." : result.Error;

        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------------- Vérification de disponibilité (AJAX) ----------------
    [HttpGet]
    public async Task<IActionResult> CheckAvailability(int propertyId, DateTime startDate, int months)
    {
        if (months < 1 || months > 36) return Json(new { available = false });

        var start = startDate.Date;
        var end = start.AddMonths(months);
        var available = await _service.IsAvailableAsync(propertyId, start, end);
        return Json(new { available });
    }
}
