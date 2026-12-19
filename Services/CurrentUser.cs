using System.Security.Claims;
using Darna.Models;

namespace Darna.Services
{
    // L'utilisateur connecté, lu dans le compte (module Authentification)
    public class CurrentUser
    {
        public const string RoleAdmin = "Admin";
        public const string RoleOwner = "Owner";
        public const string RoleTenant = "Tenant";

        public string? Id { get; set; }

        // Numéro de la fiche locataire (seulement pour un locataire)
        public int TenantId { get; set; }

        public bool IsAdmin { get; set; }
        public bool IsOwner { get; set; }
        public bool IsTenant { get; set; }
        public bool IsLoggedIn => Id != null;

        // Peut-il ajouter des logements ?
        public bool CanAddProperty => IsAdmin || IsOwner;

        public static CurrentUser From(ClaimsPrincipal principal)
        {
            return new CurrentUser
            {
                Id = principal.FindFirstValue(ClaimTypes.NameIdentifier),
                IsAdmin = principal.IsInRole(RoleAdmin),
                IsOwner = principal.IsInRole(RoleOwner),
                IsTenant = principal.IsInRole(RoleTenant)
            };
        }

        // Peut-il modifier ou supprimer ce logement ? (administrateur, ou propriétaire du logement)
        public bool CanManage(Property property)
        {
            return IsAdmin || (IsOwner && property.OwnerId == Id);
        }
    }
}
