using Darna.Models;
using Darna.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Darna.Controllers
{
    [Authorize(Roles = CurrentUser.RoleAdmin)]
    public class PaymentsController : Controller
    {
        private readonly PaymentService _service;

        public PaymentsController(PaymentService service)
        {
            _service = service;
        }

        // Tableau de bord
        public async Task<IActionResult> Dashboard()
        {
            return View(await _service.GetDashboard());
        }

        // Liste des paiements
        public async Task<IActionResult> Index(PaymentFilter filter)
        {
            ViewBag.Filter = filter;

            return View(await _service.GetRows(filter));
        }

        public async Task<IActionResult> History(PaymentFilter filter)
        {
            ViewBag.Filter = filter;

            return View(await _service.GetRows(filter));
        }

        public async Task<IActionResult> Late()
        {
            return View(await _service.GetLateRents());
        }

        public async Task<IActionResult> Deposits()
        {
            return View(await _service.GetDeposits());
        }

        public async Task<IActionResult> Details(int id)
        {
            return await ShowPayment(id);
        }

        // Affiche le formulaire (les paramètres servent à le pré-remplir)
        public async Task<IActionResult> Create(int? tenantId, int? propertyId, PaymentType? type, string? month)
        {
            var form = new PaymentForm
            {
                TenantId = tenantId,
                PropertyId = propertyId,
                Type = type ?? PaymentType.Loyer,
                Month = month ?? DateTime.Today.ToString("yyyy-MM"),
                PaymentDate = DateOnly.FromDateTime(DateTime.Today)
            };

            return await ShowForm(0, form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PaymentForm form)
        {
            return await SaveForm(0, form);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var row = await _service.GetRow(id);

            if (row == null)
            {
                return NotFound();
            }

            var payment = row.Payment;
            var form = new PaymentForm
            {
                TenantId = payment.Contract.TenantId,
                PropertyId = payment.Contract.PropertyId,
                Type = payment.Type,
                Amount = payment.Amount,
                PaymentDate = payment.PaymentDate,
                Month = payment.Month?.ToString("yyyy-MM")
            };

            return await ShowForm(id, form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PaymentForm form)
        {
            return await SaveForm(id, form);
        }

        // Demande de confirmation avant suppression
        public async Task<IActionResult> Delete(int id)
        {
            return await ShowPayment(id);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (await _service.Delete(id))
            {
                TempData["Success"] = "Le paiement a été supprimé.";
            }
            else
            {
                TempData["Error"] = "Ce paiement n'existe plus.";
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Receipt(int id)
        {
            var row = await _service.GetRow(id);

            if (row == null)
            {
                return NotFound();
            }

            var pdf = ReceiptPdf.Create(row);

            return File(pdf, "application/pdf", row.ReceiptNumber + ".pdf");
        }

        private async Task<IActionResult> ShowPayment(int id)
        {
            var row = await _service.GetRow(id);

            if (row == null)
            {
                return NotFound();
            }

            return View(row);
        }

        // Ajout et modification utilisent le même formulaire
        private async Task<IActionResult> SaveForm(int id, PaymentForm form)
        {
            if (ModelState.IsValid)
            {
                var error = await _service.Save(id, form);

                if (error == null)
                {
                    TempData["Success"] = "Le paiement a été enregistré.";

                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError("", error);
            }

            return await ShowForm(id, form);
        }

        private async Task<IActionResult> ShowForm(int id, PaymentForm form)
        {
            ViewBag.Id = id;
            ViewBag.Contracts = await _service.GetContracts();

            return View("Form", form);
        }
    }
}
