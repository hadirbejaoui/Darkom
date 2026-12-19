using Darna.Models;
using Darna.ViewModels;

namespace Darna.Services;

public interface IReservationService
{
    Task<Property?> GetPropertyAsync(int propertyId);

    /// <summary>Vrai si aucune réservation ACCEPTÉE ne chevauche [start, end).</summary>
    Task<bool> IsAvailableAsync(int propertyId, DateTime start, DateTime end, int? excludeReservationId = null);

    Task<ServiceResult<int>> CreateAsync(CreateReservationViewModel vm, string tenantId);
    Task<ServiceResult> AcceptAsync(int id, string ownerId);
    Task<ServiceResult> RejectAsync(int id, string ownerId, string? reason);
    Task<ServiceResult> CancelAsync(int id, string userId, string? reason);

    Task<List<Reservation>> GetByTenantAsync(string tenantId);
    Task<List<Reservation>> GetByOwnerAsync(string ownerId);
    Task<Reservation?> GetByIdAsync(int id);
}
