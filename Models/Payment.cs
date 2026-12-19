namespace Darna.Models
{
    public enum PaymentType
    {
        Loyer = 1,
        Caution = 2
    }

    // Un paiement : le locataire et le logement sont connus grâce au contrat
    public class Payment
    {
        public int Id { get; set; }

        public int ContractId { get; set; }
        public Contract Contract { get; set; } = null!;

        public PaymentType Type { get; set; }
        public decimal Amount { get; set; }
        public DateOnly PaymentDate { get; set; }

        // Premier jour du mois concerné (vide pour une caution)
        public DateOnly? Month { get; set; }
    }
}
