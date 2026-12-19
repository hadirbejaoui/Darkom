namespace Darna.Models
{
    // Les statuts possibles (calculés, jamais enregistrés dans la base)
    public static class PaymentStatus
    {
        public const string Paid = "Payé";
        public const string Partial = "Partiel";
        public const string Late = "En retard";
        public const string Unpaid = "Non payé";
    }

    // Un paiement avec son statut, pour l'affichage
    public class PaymentRow
    {
        public Payment Payment { get; set; } = null!;
        public string Status { get; set; } = "";

        public string ReceiptNumber => "REC-" + Payment.Id.ToString("D6");
    }
}
