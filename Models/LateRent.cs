namespace Darna.Models
{
    // Un loyer non payé (ou payé en partie) après la date limite
    public class LateRent
    {
        public Contract Contract { get; set; } = null!;
        public DateOnly Month { get; set; }
        public DateOnly DueDate { get; set; }
        public decimal PaidAmount { get; set; }
        public int DaysLate { get; set; }
    }
}
