namespace Darna.Models
{
    // Le contrat relie un locataire à un logement
    public class Contract
    {
        public int Id { get; set; }

        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = null!;

        public int PropertyId { get; set; }
        public Property Property { get; set; } = null!;

        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }

        public decimal MonthlyRent { get; set; }
        public decimal DepositAmount { get; set; }

        // Jour limite de paiement dans le mois (de 1 à 28)
        public int PaymentDueDay { get; set; } = 5;
    }
}
