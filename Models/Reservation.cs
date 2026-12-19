namespace Darna.Models;

public enum ReservationStatus
{
    Pending = 0,    // En attente de la réponse du propriétaire
    Accepted = 1,   // Acceptée (contrat généré)
    Rejected = 2,   // Refusée par le propriétaire
    Cancelled = 3,  // Annulée (locataire ou propriétaire)
    Completed = 4   // Période de location terminée
}

public class Reservation
{
    public int Id { get; set; }

    public int PropertyId { get; set; }
    public Property Property { get; set; } = null!;

    public string TenantId { get; set; } = string.Empty;
    public ApplicationUser Tenant { get; set; } = null!;

    /// <summary>Début de la location.</summary>
    public DateTime StartDate { get; set; }

    /// <summary>Durée en mois (location longue durée).</summary>
    public int DurationMonths { get; set; }

    /// <summary>Fin de la location (exclusive) = StartDate + DurationMonths.</summary>
    public DateTime EndDate { get; set; }

    // Montants figés au moment de la demande (le loyer du logement peut changer ensuite)
    public decimal MonthlyRent { get; set; }
    public decimal Deposit { get; set; }
    public decimal TotalAmount { get; set; }   // MonthlyRent * DurationMonths

    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

    public string? Message { get; set; }          // Message du locataire
    public string? ResponseReason { get; set; }   // Motif de refus / annulation

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAt { get; set; }

    public RentalContract? Contract { get; set; }
}
