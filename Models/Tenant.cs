namespace Darna.Models
{
    // Un locataire
    public class Tenant
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string? Phone { get; set; }
    }
}
