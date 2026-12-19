using Darna.Models;

namespace Darna.Services
{
    // L'utilisateur connecté, lu dans la session.
    // (Connexion simplifiée en attendant un vrai système de comptes.)
    public class CurrentUser
    {
        public const string RoleAdmin = "Admin";
        public const string RoleOwner = "Proprietaire";
        public const string RoleTenant = "Locataire";

        public string? Role { get; set; }
        public int UserId { get; set; }
        public string Name { get; set; } = "";

        public bool IsLoggedIn => Role != null;
        public bool IsAdmin => Role == RoleAdmin;
        public bool IsOwner => Role == RoleOwner;
        public bool IsTenant => Role == RoleTenant;

        // Peut-il ajouter des logements ?
        public bool CanAddProperty => IsAdmin || IsOwner;

        // Lit la session du navigateur
        public static CurrentUser FromSession(ISession session)
        {
            var user = new CurrentUser();
            user.Role = session.GetString("Role");
            user.UserId = session.GetInt32("UserId") ?? 0;
            user.Name = session.GetString("UserName") ?? "";

            return user;
        }

        // Peut-il modifier ou supprimer ce logement ? (administrateur, ou propriétaire du logement)
        public bool CanManage(Property property)
        {
            if (IsAdmin)
            {
                return true;
            }

            return IsOwner && property.OwnerId == UserId;
        }
    }
}
