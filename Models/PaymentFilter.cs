namespace Darna.Models
{
    // Les critères de recherche des listes
    public class PaymentFilter
    {
        public string? Search { get; set; }
        public string? Month { get; set; }
        public PaymentType? Type { get; set; }
        public string? Status { get; set; }
    }
}
