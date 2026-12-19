namespace Darna.Models
{
    // Les chiffres du tableau de bord
    public class Dashboard
    {
        public decimal TotalRent { get; set; }
        public decimal TotalDeposit { get; set; }
        public int PaymentCount { get; set; }
        public int LateCount { get; set; }
        public List<PaymentRow> LastPayments { get; set; } = new();
    }
}
