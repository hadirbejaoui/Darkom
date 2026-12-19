namespace Darna.Models;

public static class StatusExtensions
{
    public static string ToLabel(this ReservationStatus s) => s switch
    {
        ReservationStatus.Pending => "En attente",
        ReservationStatus.Accepted => "Acceptée",
        ReservationStatus.Rejected => "Refusée",
        ReservationStatus.Cancelled => "Annulée",
        ReservationStatus.Completed => "Terminée",
        _ => s.ToString()
    };

    public static string ToBadge(this ReservationStatus s) => s switch
    {
        ReservationStatus.Pending => "bg-warning text-dark",
        ReservationStatus.Accepted => "bg-success",
        ReservationStatus.Rejected => "bg-danger",
        ReservationStatus.Cancelled => "bg-secondary",
        ReservationStatus.Completed => "bg-info text-dark",
        _ => "bg-light text-dark"
    };

    public static string ToLabel(this ContractStatus s) => s switch
    {
        ContractStatus.Active => "Actif",
        ContractStatus.Terminated => "Résilié",
        ContractStatus.Expired => "Expiré",
        _ => s.ToString()
    };

    public static string ToBadge(this ContractStatus s) => s switch
    {
        ContractStatus.Active => "bg-success",
        ContractStatus.Terminated => "bg-danger",
        ContractStatus.Expired => "bg-secondary",
        _ => "bg-light text-dark"
    };
}
