using Darna.Models;

namespace Darna.Services;

public interface IContractService
{
    /// <param name="requesterId">Id du propriétaire qui demande la génération ; null = appel interne du système.</param>
    Task<ServiceResult<int>> GenerateAsync(int reservationId, string? requesterId);

    Task<List<RentalContract>> GetByUserAsync(string userId);
    Task<RentalContract?> GetByIdAsync(int id);
    Task<ServiceResult> TerminateAsync(int id, string ownerId);

    byte[] GeneratePdf(RentalContract contract);
}
