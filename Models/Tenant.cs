namespace Darna.Models
{
    // Un locataire
    public class Tenant
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string? Phone { get; set; }

        // Compte de connexion lié (vide pour un locataire sans compte)
        public string? UserId { get; set; }
    }
}
