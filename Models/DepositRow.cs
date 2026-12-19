namespace Darna.Models
{
    // La caution d'un contrat
    public class DepositRow
    {
        public Contract Contract { get; set; } = null!;
        public decimal PaidAmount { get; set; }
        public string Status { get; set; } = "";
    }
}
