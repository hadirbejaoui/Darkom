using System.ComponentModel.DataAnnotations;

namespace Darna.ViewModels;

public class CreateReservationViewModel
{
    public int PropertyId { get; set; }

    // Informations d'affichage (rechargées côté serveur)
    public string? PropertyTitle { get; set; }
    public string? PropertyCity { get; set; }
    public decimal MonthlyRent { get; set; }
    public decimal Deposit { get; set; }

    [Required(ErrorMessage = "La date de début est obligatoire.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date de début")]
    public DateTime StartDate { get; set; } = DateTime.Today.AddDays(1);

    [Required(ErrorMessage = "La durée est obligatoire.")]
    [Range(1, 36, ErrorMessage = "La durée doit être comprise entre 1 et 36 mois.")]
    [Display(Name = "Durée (en mois)")]
    public int DurationMonths { get; set; } = 12;

    [StringLength(1000, ErrorMessage = "Le message ne peut pas dépasser 1000 caractères.")]
    [Display(Name = "Message au propriétaire (facultatif)")]
    public string? Message { get; set; }
}
