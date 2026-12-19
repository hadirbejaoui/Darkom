using System.Security.Claims;
using Darna.Models;
using Darna.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Darna.Controllers;

[Authorize]
public class ContractsController : Controller
{
    private readonly IContractService _service;

    public ContractsController(IContractService service)
    {
        _service = service;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private bool CanAccess(RentalContract c) =>
        c.Reservation.TenantId == CurrentUserId
        || c.Reservation.Property.OwnerId == CurrentUserId
        || User.IsInRole(Roles.Admin);

    // Mes contrats (locataire ou propriétaire)
    public async Task<IActionResult> Index()
    {
        var list = await _service.GetByUserAsync(CurrentUserId);
        return View(list);
    }

    public async Task<IActionResult> Details(int id)
    {
        var contract = await _service.GetByIdAsync(id);
        if (contract == null) return NotFound();
        if (!CanAccess(contract)) return Forbid();

        return View(contract);
    }

    // Génération manuelle (si le contrat n'existe pas encore pour une réservation acceptée)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> Generate(int reservationId)
    {
        var result = await _service.GenerateAsync(reservationId, CurrentUserId);
        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction("Details", "Reservations", new { id = reservationId });
        }

        TempData["Success"] = "Contrat généré.";
        return RedirectToAction(nameof(Details), new { id = result.Data });
    }

    // Téléchargement du PDF
    public async Task<IActionResult> DownloadPdf(int id)
    {
        var contract = await _service.GetByIdAsync(id);
        if (contract == null) return NotFound();
        if (!CanAccess(contract)) return Forbid();

        var bytes = _service.GeneratePdf(contract);
        return File(bytes, "application/pdf", $"Contrat_{contract.ContractNumber}.pdf");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> Terminate(int id)
    {
        var result = await _service.TerminateAsync(id, CurrentUserId);
        TempData[result.Success ? "Success" : "Error"] =
            result.Success ? "Contrat résilié. Le logement est de nouveau disponible." : result.Error;

        return RedirectToAction(nameof(Details), new { id });
    }
}
