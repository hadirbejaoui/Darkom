using Darna.Models;
using Darna.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Darna.Controllers
{
    public class PropertiesController : Controller
    {
        private readonly PropertyService _service;

        // L'utilisateur connecté (lu à chaque requête)
        private CurrentUser Me = new CurrentUser();

        public PropertiesController(PropertyService service)
        {
            _service = service;
        }

        // Exécuté avant chaque action : on lit l'utilisateur et on bloque les pages réservées
        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            Me = CurrentUser.From(User);

            if (Me.IsTenant)
            {
                Me.TenantId = await _service.GetTenantId(Me.Id!);
            }

            ViewBag.Me = Me;

            // Le catalogue et les détails sont publics, le reste demande d'être connecté
            var action = context.RouteData.Values["action"] as string;
            bool isPublic = action == "Index" || action == "Details";

            if (!isPublic && !Me.IsLoggedIn)
            {
                context.Result = Challenge();
                return;
            }

            await next();
        }

        // ---------- Consultation ----------

        // Catalogue : cartes + recherche, filtres et tri
        public async Task<IActionResult> Index(PropertyFilter filter)
        {
            ViewBag.Filter = filter;
            ViewBag.Types = await _service.GetTypes();
            ViewBag.Features = await _service.GetFeatures();
            ViewBag.Cities = await _service.GetCities();
            ViewBag.FavoriteIds = await _service.GetFavoriteIds(Me);

            return View(await _service.Search(filter));
        }

        public async Task<IActionResult> Details(int id)
        {
            var property = await _service.GetProperty(id);

            if (property == null)
            {
                return NotFound();
            }

            ViewBag.FavoriteIds = await _service.GetFavoriteIds(Me);

            return View(property);
        }

        // Page de gestion (administrateur / propriétaire)
        public async Task<IActionResult> Manage()
        {
            if (!Me.CanAddProperty)
            {
                return StatusCode(403);
            }

            return View(await _service.GetManageList(Me));
        }

        // ---------- Ajout ----------

        public async Task<IActionResult> Create()
        {
            if (!Me.CanAddProperty)
            {
                return StatusCode(403);
            }

            return await ShowForm(0, new PropertyForm(), null);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PropertyForm form)
        {
            if (ModelState.IsValid)
            {
                var error = await _service.Create(form, Me);

                if (error == null)
                {
                    TempData["Success"] = "Le logement a été ajouté.";

                    return RedirectToAction(nameof(Manage));
                }

                ModelState.AddModelError("", error);
            }

            return await ShowForm(0, form, null);
        }

        // ---------- Modification ----------

        public async Task<IActionResult> Edit(int id)
        {
            var property = await _service.GetProperty(id);

            if (property == null)
            {
                return NotFound();
            }

            if (!Me.CanManage(property))
            {
                return StatusCode(403);
            }

            return await ShowForm(id, ToForm(property), property);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PropertyForm form)
        {
            if (ModelState.IsValid)
            {
                var error = await _service.Update(id, form, Me);

                if (error == null)
                {
                    TempData["Success"] = "Le logement a été modifié.";

                    return RedirectToAction(nameof(Edit), new { id });
                }

                ModelState.AddModelError("", error);
            }

            return await ShowForm(id, form, await _service.GetProperty(id));
        }

        // ---------- Suppression ----------

        // Demande de confirmation
        public async Task<IActionResult> Delete(int id)
        {
            var property = await _service.GetProperty(id);

            if (property == null)
            {
                return NotFound();
            }

            if (!Me.CanManage(property))
            {
                return StatusCode(403);
            }

            return View(property);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var error = await _service.Delete(id, Me);

            ShowMessage(error, "Le logement a été supprimé.");

            return RedirectToAction(nameof(Manage));
        }

        // ---------- Images ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetMainImage(int id, int imageId)
        {
            var error = await _service.SetMainImage(id, imageId, Me);

            ShowMessage(error, "L'image principale a été changée.");

            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteImage(int id, int imageId)
        {
            var error = await _service.DeleteImage(id, imageId, Me);

            ShowMessage(error, "L'image a été supprimée.");

            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReplaceImage(int id, int imageId, IFormFile? file)
        {
            var error = await _service.ReplaceImage(id, imageId, file, Me);

            ShowMessage(error, "L'image a été remplacée.");

            return RedirectToAction(nameof(Edit), new { id });
        }

        // ---------- Favoris ----------

        public async Task<IActionResult> Favorites()
        {
            if (!Me.IsTenant)
            {
                TempData["Error"] = "Les favoris sont réservés aux locataires.";

                return RedirectToAction(nameof(Index));
            }

            ViewBag.FavoriteIds = await _service.GetFavoriteIds(Me);

            return View(await _service.GetFavorites(Me));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddFavorite(int id, string? returnUrl)
        {
            var error = await _service.AddFavorite(id, Me);

            ShowMessage(error, "Le logement a été ajouté à vos favoris.");

            return GoBack(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFavorite(int id, string? returnUrl)
        {
            var error = await _service.RemoveFavorite(id, Me);

            ShowMessage(error, "Le logement a été retiré de vos favoris.");

            return GoBack(returnUrl);
        }

        // ---------- Fonctions utiles ----------

        // Prépare un message vert (succès) ou rouge (erreur)
        private void ShowMessage(string? error, string successMessage)
        {
            if (error == null)
            {
                TempData["Success"] = successMessage;
            }
            else
            {
                TempData["Error"] = error;
            }
        }

        // Retourne à la page d'où l'on vient (seulement une adresse de ce site)
        private IActionResult GoBack(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        // Remplit le formulaire avec les données d'un logement existant
        private PropertyForm ToForm(Property property)
        {
            var form = new PropertyForm
            {
                Name = property.Name,
                Description = property.Description,
                Address = property.Address,
                City = property.City,
                PropertyTypeId = property.PropertyTypeId,
                MonthlyRent = property.MonthlyRent,
                Deposit = property.Deposit,
                Surface = property.Surface,
                Bedrooms = property.Bedrooms,
                Bathrooms = property.Bathrooms,
                Capacity = property.Capacity,
                Floor = property.Floor,
                Status = property.Status,
                OwnerId = property.OwnerId,
                FeatureIds = new List<int>()
            };

            foreach (var feature in property.Features)
            {
                form.FeatureIds.Add(feature.Id);
            }

            return form;
        }

        // Ajout et modification utilisent le même formulaire
        private async Task<IActionResult> ShowForm(int id, PropertyForm form, Property? property)
        {
            ViewBag.Id = id;
            ViewBag.Property = property;
            ViewBag.Types = await _service.GetTypes();
            ViewBag.Features = await _service.GetFeatures();
            ViewBag.Owners = await _service.GetOwners();

            return View(id == 0 ? "Create" : "Edit", form);
        }
    }
}
