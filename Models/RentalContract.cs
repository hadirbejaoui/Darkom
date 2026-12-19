namespace Darna.Models;

public enum ContractStatus
{
    Active = 0,
    Terminated = 1,  // Résilié
    Expired = 2      // Arrivé à échéance
}

// Contrat issu d'une réservation (module Réservations)
public class RentalContract
{
    public int Id { get; set; }

    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;

    public string ContractNumber { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal MonthlyRent { get; set; }
    public decimal Deposit { get; set; }

    /// <summary>Clauses du contrat (paragraphes séparés par une ligne vide).</summary>
    public string Terms { get; set; } = string.Empty;

    public ContractStatus Status { get; set; } = ContractStatus.Active;

    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public DateTime? TerminatedAt { get; set; }
}
