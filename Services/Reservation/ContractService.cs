using System.Globalization;
using System.Text;
using Darna.Data;
using Darna.Models;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Darna.Services;

public class ContractService : IContractService
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");
    private readonly ApplicationDbContext _db;

    public ContractService(ApplicationDbContext db)
    {
        _db = db;
    }

    private IQueryable<RentalContract> Query() => _db.RentalContracts
        .Include(c => c.Reservation).ThenInclude(r => r.Property).ThenInclude(p => p.Owner)
        .Include(c => c.Reservation).ThenInclude(r => r.Tenant);

    public async Task<ServiceResult<int>> GenerateAsync(int reservationId, string? requesterId)
    {
        var r = await _db.Reservations
            .Include(x => x.Property).ThenInclude(p => p.Owner)
            .Include(x => x.Tenant)
            .Include(x => x.Contract)
            .FirstOrDefaultAsync(x => x.Id == reservationId);

        if (r == null) return ServiceResult<int>.Fail("Réservation introuvable.");

        if (requesterId != null && r.Property.OwnerId != requesterId)
            return ServiceResult<int>.Fail("Action non autorisée : ce logement ne vous appartient pas.");

        if (r.Status != ReservationStatus.Accepted)
            return ServiceResult<int>.Fail("Un contrat ne peut être généré que pour une réservation acceptée.");

        // Idempotent : si le contrat existe déjà, on le renvoie
        if (r.Contract != null) return ServiceResult<int>.Ok(r.Contract.Id);

        var contract = new RentalContract
        {
            ReservationId = r.Id,
            ContractNumber = $"DRN-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            StartDate = r.StartDate,
            EndDate = r.EndDate,
            MonthlyRent = r.MonthlyRent,
            Deposit = r.Deposit,
            Terms = BuildTerms(r),
            Status = ContractStatus.Active,
            GeneratedAt = DateTime.UtcNow
        };

        _db.RentalContracts.Add(contract);
        await _db.SaveChangesAsync();
        return ServiceResult<int>.Ok(contract.Id);
    }

    public Task<List<RentalContract>> GetByUserAsync(string userId) =>
        Query()
            .Where(c => c.Reservation.TenantId == userId || c.Reservation.Property.OwnerId == userId)
            .OrderByDescending(c => c.GeneratedAt)
            .ToListAsync();

    public Task<RentalContract?> GetByIdAsync(int id) =>
        Query().FirstOrDefaultAsync(c => c.Id == id);

    public async Task<ServiceResult> TerminateAsync(int id, string ownerId)
    {
        var c = await Query().FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return ServiceResult.Fail("Contrat introuvable.");
        if (c.Reservation.Property.OwnerId != ownerId) return ServiceResult.Fail("Action non autorisée.");
        if (c.Status != ContractStatus.Active) return ServiceResult.Fail("Ce contrat n'est plus actif.");

        c.Status = ContractStatus.Terminated;
        c.TerminatedAt = DateTime.UtcNow;

        // Libère le logement : la réservation liée est annulée
        if (c.Reservation.Status == ReservationStatus.Accepted)
        {
            c.Reservation.Status = ReservationStatus.Cancelled;
            c.Reservation.ResponseReason = "Contrat résilié par le propriétaire.";
            c.Reservation.RespondedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // ------------------------------------------------------------------
    // Clauses du contrat
    // ------------------------------------------------------------------
    private static string Money(decimal v) => v.ToString("N2", Fr) + " DT";

    private static string BuildTerms(Reservation r)
    {
        var p = r.Property;
        var sb = new StringBuilder();

        sb.AppendLine($"Article 1 - Objet. Le propriétaire donne en location au locataire, qui l'accepte, le logement « {p.Title} » situé à {p.Address}, {p.City}, à usage d'habitation.");
        sb.AppendLine();
        sb.AppendLine($"Article 2 - Durée. Le présent contrat est conclu pour une durée de {r.DurationMonths} mois, du {r.StartDate:dd/MM/yyyy} au {r.EndDate:dd/MM/yyyy}.");
        sb.AppendLine();
        sb.AppendLine($"Article 3 - Loyer. Le loyer mensuel est fixé à {Money(r.MonthlyRent)}. Il est payable au plus tard le 5 de chaque mois.");
        sb.AppendLine();
        sb.AppendLine($"Article 4 - Dépôt de garantie. Le locataire verse un dépôt de garantie de {Money(r.Deposit)}. Il sera restitué à la fin du contrat, après déduction éventuelle des sommes dues et des dégradations constatées.");
        sb.AppendLine();
        sb.AppendLine("Article 5 - Obligations du locataire. Le locataire s'engage à payer le loyer aux échéances prévues, à user paisiblement du logement, à assurer son entretien courant, à ne pas sous-louer sans l'accord écrit du propriétaire et à signaler sans délai tout problème nécessitant une intervention.");
        sb.AppendLine();
        sb.AppendLine("Article 6 - Obligations du propriétaire. Le propriétaire s'engage à remettre un logement en bon état d'usage, à en assurer la jouissance paisible et à effectuer les réparations qui ne relèvent pas de l'entretien courant.");
        sb.AppendLine();
        sb.AppendLine("Article 7 - Résiliation. Chacune des parties peut résilier le contrat par écrit en respectant un préavis d'un mois. Le non-paiement du loyer après mise en demeure reste un motif de résiliation.");
        sb.AppendLine();
        sb.Append("Article 8 - Litiges. Les parties s'efforcent de résoudre à l'amiable tout différend lié au présent contrat. À défaut, les tribunaux compétents seront saisis.");

        return sb.ToString();
    }

    // ------------------------------------------------------------------
    // Génération du PDF (QuestPDF)
    // ------------------------------------------------------------------
    public byte[] GeneratePdf(RentalContract c)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var r = c.Reservation;
        var p = r.Property;
        var owner = p.Owner;
        var tenant = r.Tenant;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(11));

                page.Header().Column(h =>
                {
                    h.Item().Text("DARNA").FontSize(24).Bold().FontColor(Colors.Blue.Darken3);
                    h.Item().Text("CONTRAT DE LOCATION").FontSize(16).SemiBold();
                    h.Item().Text($"N° {c.ContractNumber}").FontColor(Colors.Grey.Darken1);
                    h.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                });

                page.Content().PaddingVertical(15).Column(col =>
                {
                    col.Spacing(10);

                    col.Item().Text("Entre les soussignés").Bold();

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten1).Padding(8).Column(x =>
                        {
                            x.Item().Text("LE PROPRIÉTAIRE").Bold().FontSize(10);
                            x.Item().Text(owner!.FullName);
                            x.Item().Text(owner!.Email ?? "");
                        });

                        row.ConstantItem(15);

                        row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten1).Padding(8).Column(x =>
                        {
                            x.Item().Text("LE LOCATAIRE").Bold().FontSize(10);
                            x.Item().Text(tenant.FullName);
                            x.Item().Text(tenant.Email ?? "");
                        });
                    });

                    col.Item().Text("Récapitulatif").Bold();

                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(cd =>
                        {
                            cd.RelativeColumn(2);
                            cd.RelativeColumn(3);
                        });

                        void AddRow(string label, string value)
                        {
                            t.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Background(Colors.Grey.Lighten4)
                                .Padding(5).Text(label).SemiBold();
                            t.Cell().Border(1).BorderColor(Colors.Grey.Lighten2)
                                .Padding(5).Text(value);
                        }

                        AddRow("Logement", p.Title);
                        AddRow("Adresse", $"{p.Address}, {p.City}");
                        AddRow("Début du contrat", c.StartDate.ToString("dd/MM/yyyy"));
                        AddRow("Fin du contrat", c.EndDate.ToString("dd/MM/yyyy"));
                        AddRow("Durée", $"{r.DurationMonths} mois");
                        AddRow("Loyer mensuel", Money(c.MonthlyRent));
                        AddRow("Dépôt de garantie", Money(c.Deposit));
                    });

                    col.Item().PaddingTop(5).Text("Clauses du contrat").Bold();

                    foreach (var paragraph in c.Terms.Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
                    {
                        col.Item().Text(paragraph.Replace("\r", "").Trim());
                    }

                    col.Item().PaddingTop(10).Text($"Fait à Tunis, le {DateTime.Today:dd/MM/yyyy}, en deux exemplaires.");

                    col.Item().PaddingTop(10).Row(row =>
                    {
                        row.RelativeItem().Height(90).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(8)
                            .Text("Le propriétaire\n(lu et approuvé)").FontSize(10);
                        row.ConstantItem(20);
                        row.RelativeItem().Height(90).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(8)
                            .Text("Le locataire\n(lu et approuvé)").FontSize(10);
                    });
                });

                page.Footer().AlignCenter().Text(t =>
                {
                    t.DefaultTextStyle(x => x.FontSize(9).FontColor(Colors.Grey.Darken1));
                    t.Span($"Darna - Contrat {c.ContractNumber} - Page ");
                    t.CurrentPageNumber();
                    t.Span(" / ");
                    t.TotalPages();
                });
            });
        });

        return document.GeneratePdf();
    }
}
