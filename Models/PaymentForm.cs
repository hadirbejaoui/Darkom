using System.ComponentModel.DataAnnotations;

namespace Darna.Models
{
    // Les champs du formulaire d'ajout et de modification
    public class PaymentForm
    {
        [Display(Name = "Locataire")]
        [Required(ErrorMessage = "Choisissez un locataire.")]
        public int? TenantId { get; set; }

        [Display(Name = "Logement")]
        [Required(ErrorMessage = "Choisissez un logement.")]
        public int? PropertyId { get; set; }

        [Display(Name = "Type de paiement")]
        [Required(ErrorMessage = "Choisissez le type de paiement.")]
        public PaymentType? Type { get; set; }

        [Display(Name = "Montant (DT)")]
        [Required(ErrorMessage = "Saisissez le montant.")]
        [Range(typeof(decimal), "0.001", "1000000", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Le montant doit être supérieur à 0.")]
        public decimal? Amount { get; set; }

        [Display(Name = "Date de paiement")]
        [Required(ErrorMessage = "Saisissez la date de paiement.")]
        public DateOnly? PaymentDate { get; set; }

        // Format "2026-12", obligatoire seulement pour un loyer
        [Display(Name = "Mois concerné")]
        public string? Month { get; set; }
    }
}
