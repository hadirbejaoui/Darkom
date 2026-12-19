using Darna.Data;
using Darna.Models;
using Microsoft.EntityFrameworkCore;

namespace Darna.Services
{
    // Toute la logique des logements : CRUD, images, recherche et favoris
    public class PropertyService
    {
        private readonly ApplicationDbContext _context;
        private readonly ImageService _images;

        public PropertyService(ApplicationDbContext context, ImageService images)
        {
            _context = context;
            _images = images;
        }

        // ---------- Lecture ----------

        // Tous les logements non supprimés, avec leurs images, type et caractéristiques
        private async Task<List<Property>> GetAllProperties()
        {
            var properties = await _context.Properties
                .Include(p => p.PropertyType)
                .Include(p => p.Owner)
                .Include(p => p.Images)
                .Include(p => p.Features)
                .Where(p => !p.IsDeleted)
                .ToListAsync();

            return properties;
        }

        public async Task<Property?> GetProperty(int id)
        {
            var properties = await GetAllProperties();

            foreach (var property in properties)
            {
                if (property.Id == id)
                {
                    return property;
                }
            }

            return null;
        }

        public async Task<List<PropertyType>> GetTypes()
        {
            return await _context.PropertyTypes.OrderBy(t => t.Name).ToListAsync();
        }

        public async Task<List<Feature>> GetFeatures()
        {
            return await _context.Features.OrderBy(f => f.Id).ToListAsync();
        }

        // Les comptes qui ont le rôle propriétaire
        public async Task<List<ApplicationUser>> GetOwners()
        {
            var query = from user in _context.Users
                        join userRole in _context.UserRoles on user.Id equals userRole.UserId
                        join role in _context.Roles on userRole.RoleId equals role.Id
                        where role.Name == CurrentUser.RoleOwner
                        orderby user.FullName
                        select user;

            return await query.ToListAsync();
        }

        // Fiche locataire d'un compte (créée à la première visite)
        public async Task<int> GetTenantId(string userId)
        {
            var tenant = await _context.Tenants.FirstOrDefaultAsync(t => t.UserId == userId);

            if (tenant == null)
            {
                var user = await _context.Users.FindAsync(userId);
                tenant = new Tenant { UserId = userId, FullName = user?.FullName ?? "" };
                _context.Tenants.Add(tenant);
                await _context.SaveChangesAsync();
            }

            return tenant.Id;
        }

        // Les villes qui existent dans la base (pour le filtre)
        public async Task<List<string>> GetCities()
        {
            var properties = await GetAllProperties();
            var cities = new List<string>();

            foreach (var property in properties)
            {
                if (property.City != "" && !cities.Contains(property.City))
                {
                    cities.Add(property.City);
                }
            }

            cities.Sort();

            return cities;
        }

        // Logements que l'utilisateur peut gérer (tous pour l'admin, les siens pour un propriétaire)
        public async Task<List<Property>> GetManageList(CurrentUser user)
        {
            var properties = await GetAllProperties();
            var result = new List<Property>();

            foreach (var property in properties)
            {
                if (user.CanManage(property))
                {
                    result.Add(property);
                }
            }

            return result;
        }

        // ---------- Recherche, filtres et tri ----------

        public async Task<List<Property>> Search(PropertyFilter filter)
        {
            var properties = await GetAllProperties();
            var result = new List<Property>();

            foreach (var property in properties)
            {
                if (Matches(property, filter))
                {
                    result.Add(property);
                }
            }

            return Sort(result, filter.Sort);
        }

        // Le logement respecte-t-il TOUS les critères choisis ?
        private bool Matches(Property property, PropertyFilter filter)
        {
            if (!MatchesSearch(property, filter.Search))
            {
                return false;
            }

            if (filter.TypeId != null && property.PropertyTypeId != filter.TypeId)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(filter.City) && property.City != filter.City)
            {
                return false;
            }

            if (filter.MinPrice != null && property.MonthlyRent < filter.MinPrice)
            {
                return false;
            }

            if (filter.MaxPrice != null && property.MonthlyRent > filter.MaxPrice)
            {
                return false;
            }

            if (filter.MinSurface != null && property.Surface < filter.MinSurface)
            {
                return false;
            }

            if (filter.Bedrooms != null && property.Bedrooms < filter.Bedrooms)
            {
                return false;
            }

            if (filter.Bathrooms != null && property.Bathrooms < filter.Bathrooms)
            {
                return false;
            }

            if (filter.OnlyAvailable && property.Status != PropertyStatus.Available)
            {
                return false;
            }

            return HasAllFeatures(property, filter.FeatureIds);
        }

        // Recherche dans le titre, la ville et l'adresse
        private bool MatchesSearch(Property property, string? search)
        {
            if (string.IsNullOrWhiteSpace(search))
            {
                return true;
            }

            var text = search.Trim();
            var comparison = StringComparison.CurrentCultureIgnoreCase;

            if (property.Name.Contains(text, comparison))
            {
                return true;
            }

            if (property.City.Contains(text, comparison))
            {
                return true;
            }

            return property.Address != null && property.Address.Contains(text, comparison);
        }

        // Le logement possède-t-il toutes les caractéristiques cochées ?
        private bool HasAllFeatures(Property property, List<int> featureIds)
        {
            foreach (var featureId in featureIds)
            {
                bool found = false;

                foreach (var feature in property.Features)
                {
                    if (feature.Id == featureId)
                    {
                        found = true;
                    }
                }

                if (!found)
                {
                    return false;
                }
            }

            return true;
        }

        private List<Property> Sort(List<Property> properties, string sort)
        {
            if (sort == "price_asc")
            {
                return properties.OrderBy(p => p.MonthlyRent).ToList();
            }

            if (sort == "price_desc")
            {
                return properties.OrderByDescending(p => p.MonthlyRent).ToList();
            }

            if (sort == "surface_asc")
            {
                return properties.OrderBy(p => p.Surface).ToList();
            }

            if (sort == "surface_desc")
            {
                return properties.OrderByDescending(p => p.Surface).ToList();
            }

            // Par défaut : les plus récents d'abord
            return properties.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id).ToList();
        }

        // ---------- Ajout ----------

        // Ajoute un logement. Retourne un message d'erreur, ou null si tout va bien.
        public async Task<string?> Create(PropertyForm form, CurrentUser user)
        {
            if (!user.CanAddProperty)
            {
                return "Seul un propriétaire ou un administrateur peut ajouter un logement.";
            }

            var error = await CheckForm(form);

            if (error != null)
            {
                return error;
            }

            var property = new Property();
            await FillProperty(property, form);

            // Un propriétaire ajoute toujours à son nom ; l'admin choisit
            if (user.IsOwner)
            {
                property.OwnerId = user.Id;
            }
            else
            {
                property.OwnerId = string.IsNullOrEmpty(form.OwnerId) ? null : form.OwnerId;
            }

            _context.Properties.Add(property);
            await _context.SaveChangesAsync();

            await SaveNewImages(property, form.NewImages);

            return null;
        }

        // ---------- Modification ----------

        public async Task<string?> Update(int id, PropertyForm form, CurrentUser user)
        {
            var property = await GetProperty(id);

            if (property == null)
            {
                return "Ce logement n'existe pas.";
            }

            if (!user.CanManage(property))
            {
                return "Vous ne pouvez modifier que vos propres logements.";
            }

            var error = await CheckForm(form);

            if (error != null)
            {
                return error;
            }

            await FillProperty(property, form);

            // Seul l'administrateur peut changer le propriétaire
            if (user.IsAdmin)
            {
                property.OwnerId = string.IsNullOrEmpty(form.OwnerId) ? null : form.OwnerId;
            }

            await _context.SaveChangesAsync();
            await SaveNewImages(property, form.NewImages);

            return null;
        }

        // Vérifie le type de bien et les images avant d'enregistrer
        private async Task<string?> CheckForm(PropertyForm form)
        {
            var type = await _context.PropertyTypes.FindAsync(form.PropertyTypeId);

            if (type == null)
            {
                return "Ce type de bien n'existe pas.";
            }

            if (form.Status != PropertyStatus.Available && form.Status != PropertyStatus.Rented
                && form.Status != PropertyStatus.Unavailable)
            {
                return "Statut incorrect.";
            }

            if (!string.IsNullOrEmpty(form.OwnerId) && await _context.Users.FindAsync(form.OwnerId) == null)
            {
                return "Ce propriétaire n'existe pas.";
            }

            return await CheckImages(form.NewImages);
        }

        private async Task<string?> CheckImages(List<IFormFile>? files)
        {
            if (files == null)
            {
                return null;
            }

            foreach (var file in files)
            {
                var error = await _images.Check(file);

                if (error != null)
                {
                    return error;
                }
            }

            return null;
        }

        // Recopie les champs du formulaire dans le logement (ajout et modification)
        private async Task FillProperty(Property property, PropertyForm form)
        {
            property.Name = form.Name.Trim();
            property.Description = form.Description;
            property.Address = form.Address;
            property.City = form.City.Trim();
            property.PropertyTypeId = form.PropertyTypeId;
            property.MonthlyRent = form.MonthlyRent!.Value;
            property.Deposit = form.Deposit;
            property.Surface = form.Surface!.Value;
            property.Bedrooms = form.Bedrooms!.Value;
            property.Bathrooms = form.Bathrooms!.Value;
            property.Capacity = form.Capacity!.Value;
            property.Floor = form.Floor;
            property.Status = form.Status;

            // Caractéristiques : on remplace la liste par celles cochées
            property.Features.Clear();

            if (form.FeatureIds != null)
            {
                var allFeatures = await GetFeatures();

                foreach (var feature in allFeatures)
                {
                    if (form.FeatureIds.Contains(feature.Id))
                    {
                        property.Features.Add(feature);
                    }
                }
            }
        }

        // ---------- Suppression ----------

        // Suppression logique : le logement est caché mais reste en base
        public async Task<string?> Delete(int id, CurrentUser user)
        {
            var property = await GetProperty(id);

            if (property == null)
            {
                return "Ce logement n'existe pas.";
            }

            if (!user.CanManage(property))
            {
                return "Vous ne pouvez supprimer que vos propres logements.";
            }

            // On garde les logements qui ont des contrats (et donc des paiements)
            if (await _context.Contracts.AnyAsync(c => c.PropertyId == id))
            {
                return "Ce logement a des contrats de location : il ne peut pas être supprimé.";
            }

            if (await _context.Reservations.AnyAsync(r => r.PropertyId == id
                && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Accepted)))
            {
                return "Ce logement a des réservations en cours : il ne peut pas être supprimé.";
            }

            property.IsDeleted = true;
            await _context.SaveChangesAsync();

            return null;
        }

        // ---------- Images ----------

        // Enregistre les nouvelles images. La première devient l'image principale s'il n'y en a pas.
        private async Task SaveNewImages(Property property, List<IFormFile>? files)
        {
            if (files == null)
            {
                return;
            }

            foreach (var file in files)
            {
                var image = new PropertyImage();
                image.FilePath = await _images.Save(file);
                image.IsMain = !HasMainImage(property);

                property.Images.Add(image);
                await _context.SaveChangesAsync();
            }
        }

        private bool HasMainImage(Property property)
        {
            foreach (var image in property.Images)
            {
                if (image.IsMain)
                {
                    return true;
                }
            }

            return false;
        }

        // Charge le logement et l'image, en vérifiant les droits
        private async Task<(Property? Property, PropertyImage? Image, string? Error)> FindImage(int propertyId, int imageId, CurrentUser user)
        {
            var property = await GetProperty(propertyId);

            if (property == null)
            {
                return (null, null, "Ce logement n'existe pas.");
            }

            if (!user.CanManage(property))
            {
                return (null, null, "Vous ne pouvez modifier que vos propres logements.");
            }

            foreach (var image in property.Images)
            {
                if (image.Id == imageId)
                {
                    return (property, image, null);
                }
            }

            return (null, null, "Cette image n'existe pas.");
        }

        public async Task<string?> SetMainImage(int propertyId, int imageId, CurrentUser user)
        {
            var found = await FindImage(propertyId, imageId, user);

            if (found.Error != null)
            {
                return found.Error;
            }

            foreach (var image in found.Property!.Images)
            {
                image.IsMain = image.Id == imageId;
            }

            await _context.SaveChangesAsync();

            return null;
        }

        public async Task<string?> DeleteImage(int propertyId, int imageId, CurrentUser user)
        {
            var found = await FindImage(propertyId, imageId, user);

            if (found.Error != null)
            {
                return found.Error;
            }

            var property = found.Property!;
            var image = found.Image!;

            _images.Delete(image.FilePath);
            property.Images.Remove(image);
            _context.PropertyImages.Remove(image);

            // Si on a supprimé l'image principale, la première image restante la remplace
            if (image.IsMain && property.Images.Count > 0)
            {
                property.Images[0].IsMain = true;
            }

            await _context.SaveChangesAsync();

            return null;
        }

        public async Task<string?> ReplaceImage(int propertyId, int imageId, IFormFile? file, CurrentUser user)
        {
            var found = await FindImage(propertyId, imageId, user);

            if (found.Error != null)
            {
                return found.Error;
            }

            if (file == null)
            {
                return "Choisissez une image.";
            }

            var error = await _images.Check(file);

            if (error != null)
            {
                return error;
            }

            var image = found.Image!;
            _images.Delete(image.FilePath);
            image.FilePath = await _images.Save(file);

            await _context.SaveChangesAsync();

            return null;
        }

        // ---------- Favoris (réservés aux locataires) ----------

        // Numéros des logements favoris de l'utilisateur
        public async Task<List<int>> GetFavoriteIds(CurrentUser user)
        {
            var ids = new List<int>();

            if (!user.IsTenant)
            {
                return ids;
            }

            var favorites = await _context.Favorites.Where(f => f.TenantId == user.TenantId).ToListAsync();

            foreach (var favorite in favorites)
            {
                ids.Add(favorite.PropertyId);
            }

            return ids;
        }

        // Les logements favoris de l'utilisateur connecté (et seulement les siens)
        public async Task<List<Property>> GetFavorites(CurrentUser user)
        {
            var favoriteIds = await GetFavoriteIds(user);
            var properties = await GetAllProperties();
            var result = new List<Property>();

            foreach (var property in properties)
            {
                if (favoriteIds.Contains(property.Id))
                {
                    result.Add(property);
                }
            }

            return result;
        }

        public async Task<string?> AddFavorite(int propertyId, CurrentUser user)
        {
            if (!user.IsTenant)
            {
                return "Connectez-vous en tant que locataire pour utiliser les favoris.";
            }

            // Le logement doit exister et ne pas être supprimé
            var property = await GetProperty(propertyId);

            if (property == null)
            {
                return "Ce logement n'existe pas.";
            }

            var favoriteIds = await GetFavoriteIds(user);

            if (favoriteIds.Contains(propertyId))
            {
                return "Ce logement est déjà dans vos favoris.";
            }

            var favorite = new Favorite { TenantId = user.TenantId, PropertyId = propertyId };
            _context.Favorites.Add(favorite);
            await _context.SaveChangesAsync();

            return null;
        }

        public async Task<string?> RemoveFavorite(int propertyId, CurrentUser user)
        {
            if (!user.IsTenant)
            {
                return "Connectez-vous en tant que locataire pour utiliser les favoris.";
            }

            var favorite = await _context.Favorites
                .FirstOrDefaultAsync(f => f.TenantId == user.TenantId && f.PropertyId == propertyId);

            if (favorite == null)
            {
                return "Ce logement n'est pas dans vos favoris.";
            }

            _context.Favorites.Remove(favorite);
            await _context.SaveChangesAsync();

            return null;
        }
    }
}
