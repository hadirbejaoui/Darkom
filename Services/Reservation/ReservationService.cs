using Darna.Data;
using Darna.Models;
using Darna.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Darna.Services;

public class ReservationService : IReservationService
{
    private readonly ApplicationDbContext _db;
    private readonly IContractService _contracts;

    public ReservationService(ApplicationDbContext db, IContractService contracts)
    {
        _db = db;
        _contracts = contracts;
    }

    public Task<Property?> GetPropertyAsync(int propertyId) =>
        _db.Properties.AsNoTracking().FirstOrDefaultAsync(p => p.Id == propertyId && !p.IsDeleted && p.OwnerId != null
                && p.Status != PropertyStatus.Unavailable);

    // ------------------------------------------------------------------
    // Disponibilité : deux périodes se chevauchent si
    //     existante.Start < nouvelleFin  ET  existante.End > nouveauDébut
    // Seules les réservations ACCEPTÉES bloquent le logement.
    // ------------------------------------------------------------------
    public async Task<bool> IsAvailableAsync(int propertyId, DateTime start, DateTime end, int? excludeReservationId = null)
    {
        var conflict = await _db.Reservations.AnyAsync(r =>
            r.PropertyId == propertyId &&
            r.Status == ReservationStatus.Accepted &&
            (excludeReservationId == null || r.Id != excludeReservationId) &&
            r.StartDate < end &&
            r.EndDate > start);

        return !conflict;
    }

    public async Task<ServiceResult<int>> CreateAsync(CreateReservationViewModel vm, string tenantId)
    {
        var property = await _db.Properties.FirstOrDefaultAsync(p => p.Id == vm.PropertyId && !p.IsDeleted && p.OwnerId != null
            && p.Status != PropertyStatus.Unavailable);
        if (property == null)
            return ServiceResult<int>.Fail("Ce logement n'existe pas ou n'est plus disponible.");

        if (property.OwnerId == tenantId)
            return ServiceResult<int>.Fail("Vous ne pouvez pas réserver votre propre logement.");

        var start = vm.StartDate.Date;
        if (start < DateTime.Today)
            return ServiceResult<int>.Fail("La date de début ne peut pas être dans le passé.");

        if (vm.DurationMonths < 1 || vm.DurationMonths > 36)
            return ServiceResult<int>.Fail("La durée doit être comprise entre 1 et 36 mois.");

        var end = start.AddMonths(vm.DurationMonths);

        if (!await IsAvailableAsync(property.Id, start, end))
            return ServiceResult<int>.Fail("Ce logement est déjà réservé sur cette période.");

        var duplicate = await _db.Reservations.AnyAsync(r =>
            r.PropertyId == property.Id &&
            r.TenantId == tenantId &&
            r.Status == ReservationStatus.Pending &&
            r.StartDate < end && r.EndDate > start);
        if (duplicate)
            return ServiceResult<int>.Fail("Vous avez déjà une demande en attente pour ce logement sur cette période.");

        var reservation = new Reservation
        {
            PropertyId = property.Id,
            TenantId = tenantId,
            StartDate = start,
            DurationMonths = vm.DurationMonths,
            EndDate = end,
            MonthlyRent = property.MonthlyRent,
            Deposit = property.Deposit,
            TotalAmount = property.MonthlyRent * vm.DurationMonths,
            Message = vm.Message?.Trim(),
            Status = ReservationStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync();
        return ServiceResult<int>.Ok(reservation.Id);
    }

    public async Task<ServiceResult> AcceptAsync(int id, string ownerId)
    {
        var r = await _db.Reservations.Include(x => x.Property).FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return ServiceResult.Fail("Réservation introuvable.");
        if (r.Property.OwnerId != ownerId) return ServiceResult.Fail("Action non autorisée : ce logement ne vous appartient pas.");
        if (r.Status != ReservationStatus.Pending) return ServiceResult.Fail("Seule une demande en attente peut être acceptée.");
        if (r.StartDate.Date < DateTime.Today) return ServiceResult.Fail("La date de début de cette demande est déjà dépassée.");

        // Re-vérification (une autre demande a pu être acceptée entre-temps)
        if (!await IsAvailableAsync(r.PropertyId, r.StartDate, r.EndDate, r.Id))
            return ServiceResult.Fail("Le logement est déjà réservé sur cette période.");

        r.Status = ReservationStatus.Accepted;
        r.RespondedAt = DateTime.UtcNow;

        // Les autres demandes en attente qui chevauchent la période sont refusées automatiquement
        var overlapping = await _db.Reservations
            .Where(x => x.PropertyId == r.PropertyId
                        && x.Id != r.Id
                        && x.Status == ReservationStatus.Pending
                        && x.StartDate < r.EndDate
                        && x.EndDate > r.StartDate)
            .ToListAsync();

        foreach (var other in overlapping)
        {
            other.Status = ReservationStatus.Rejected;
            other.ResponseReason = "Le logement a été attribué à un autre locataire pour cette période.";
            other.RespondedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();

        // Génération automatique du contrat
        var contract = await _contracts.GenerateAsync(r.Id, null);
        if (!contract.Success)
            return ServiceResult.Fail("Réservation acceptée, mais le contrat n'a pas pu être généré : " + contract.Error);

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RejectAsync(int id, string ownerId, string? reason)
    {
        var r = await _db.Reservations.Include(x => x.Property).FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return ServiceResult.Fail("Réservation introuvable.");
        if (r.Property.OwnerId != ownerId) return ServiceResult.Fail("Action non autorisée : ce logement ne vous appartient pas.");
        if (r.Status != ReservationStatus.Pending) return ServiceResult.Fail("Seule une demande en attente peut être refusée.");

        r.Status = ReservationStatus.Rejected;
        r.ResponseReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        r.RespondedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CancelAsync(int id, string userId, string? reason)
    {
        var r = await _db.Reservations
            .Include(x => x.Property)
            .Include(x => x.Contract)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (r == null) return ServiceResult.Fail("Réservation introuvable.");

        var isTenant = r.TenantId == userId;
        var isOwner = r.Property.OwnerId == userId;
        if (!isTenant && !isOwner) return ServiceResult.Fail("Action non autorisée.");

        if (r.Status != ReservationStatus.Pending && r.Status != ReservationStatus.Accepted)
            return ServiceResult.Fail("Cette réservation ne peut plus être annulée.");

        r.Status = ReservationStatus.Cancelled;
        r.ResponseReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        r.RespondedAt = DateTime.UtcNow;

        // Si un contrat existait, il est résilié
        if (r.Contract != null && r.Contract.Status == ContractStatus.Active)
        {
            r.Contract.Status = ContractStatus.Terminated;
            r.Contract.TerminatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<List<Reservation>> GetByTenantAsync(string tenantId)
    {
        await CompleteExpiredAsync();
        return await _db.Reservations
            .Include(r => r.Property)
            .Include(r => r.Contract)
            .Where(r => r.TenantId == tenantId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<Reservation>> GetByOwnerAsync(string ownerId)
    {
        await CompleteExpiredAsync();
        return await _db.Reservations
            .Include(r => r.Property)
            .Include(r => r.Tenant)
            .Include(r => r.Contract)
            .Where(r => r.Property.OwnerId == ownerId)
            .OrderBy(r => r.Status)              // les "En attente" d'abord
            .ThenByDescending(r => r.CreatedAt)
            .ToListAsync();
    }

    public async Task<Reservation?> GetByIdAsync(int id)
    {
        await CompleteExpiredAsync();
        return await _db.Reservations
            .Include(r => r.Property).ThenInclude(p => p.Owner)
            .Include(r => r.Tenant)
            .Include(r => r.Contract)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    /// <summary>Passe en "Terminée"/"Expiré" les locations dont la date de fin est dépassée.</summary>
    private async Task CompleteExpiredAsync()
    {
        var today = DateTime.Today;

        await _db.Reservations
            .Where(r => r.Status == ReservationStatus.Accepted && r.EndDate < today)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, ReservationStatus.Completed));

        await _db.RentalContracts
            .Where(c => c.Status == ContractStatus.Active && c.EndDate < today)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, ContractStatus.Expired));
    }
}
