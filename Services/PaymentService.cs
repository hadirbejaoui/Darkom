using System.Globalization;
using Darna.Data;
using Darna.Models;
using Microsoft.EntityFrameworkCore;

namespace Darna.Services
{
    // Toute la logique des paiements et des cautions
    public class PaymentService
    {
        private readonly ApplicationDbContext _context;

        public PaymentService(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------- Lecture ----------

        public async Task<List<Contract>> GetContracts()
        {
            var contracts = await _context.Contracts
                .Include(c => c.Tenant)
                .Include(c => c.Property)
                .ToListAsync();

            return contracts;
        }

        public async Task<List<Payment>> GetPayments()
        {
            var payments = await _context.Payments
                .Include(p => p.Contract.Tenant)
                .Include(p => p.Contract.Property)
                .OrderByDescending(p => p.PaymentDate)
                .ThenByDescending(p => p.Id)
                .ToListAsync();

            return payments;
        }

        // Liste des paiements avec leur statut, après application des filtres
        public async Task<List<PaymentRow>> GetRows(PaymentFilter filter)
        {
            var payments = await GetPayments();
            var month = ParseMonth(filter.Month);
            var rows = new List<PaymentRow>();

            foreach (var payment in payments)
            {
                var row = new PaymentRow { Payment = payment, Status = GetStatus(payment, payments) };

                if (Matches(row, filter, month))
                {
                    rows.Add(row);
                }
            }

            return rows;
        }

        public async Task<PaymentRow?> GetRow(int id)
        {
            var rows = await GetRows(new PaymentFilter());

            return rows.FirstOrDefault(r => r.Payment.Id == id);
        }

        private bool Matches(PaymentRow row, PaymentFilter filter, DateOnly? month)
        {
            var name = row.Payment.Contract.Tenant.FullName;

            if (!string.IsNullOrWhiteSpace(filter.Search) &&
                !name.Contains(filter.Search.Trim(), StringComparison.CurrentCultureIgnoreCase))
            {
                return false;
            }

            if (month != null && row.Payment.Month != month)
            {
                return false;
            }

            if (filter.Type != null && row.Payment.Type != filter.Type)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(filter.Status) && row.Status != filter.Status)
            {
                return false;
            }

            return true;
        }

        // ---------- Calculs ----------

        // Somme déjà payée pour un contrat (et un mois, si c'est un loyer)
        private decimal GetPaidAmount(List<Payment> payments, int contractId,
            PaymentType type, DateOnly? month, int ignoredPaymentId = 0)
        {
            decimal total = 0;

            foreach (var payment in payments)
            {
                if (payment.ContractId == contractId && payment.Type == type &&
                    payment.Month == month && payment.Id != ignoredPaymentId)
                {
                    total += payment.Amount;
                }
            }

            return total;
        }

        // Loyer mensuel ou caution prévue au contrat
        private decimal GetExpectedAmount(Contract contract, PaymentType type)
        {
            if (type == PaymentType.Caution)
            {
                return contract.DepositAmount;
            }

            return contract.MonthlyRent;
        }

        // Date limite d'un mois : jamais avant le début du contrat
        private DateOnly GetDueDate(Contract contract, DateOnly month)
        {
            var dueDate = new DateOnly(month.Year, month.Month, contract.PaymentDueDay);

            if (dueDate < contract.StartDate)
            {
                return contract.StartDate;
            }

            return dueDate;
        }

        private string GetStatus(Payment payment, List<Payment> payments)
        {
            var contract = payment.Contract;
            var paid = GetPaidAmount(payments, contract.Id, payment.Type, payment.Month);

            if (paid >= GetExpectedAmount(contract, payment.Type))
            {
                return PaymentStatus.Paid;
            }

            if (payment.Month != null && Today() > GetDueDate(contract, payment.Month.Value))
            {
                return PaymentStatus.Late;
            }

            return PaymentStatus.Partial;
        }

        // Vérifie chaque mois de chaque contrat, du début jusqu'à aujourd'hui
        public async Task<List<LateRent>> GetLateRents()
        {
            var contracts = await GetContracts();
            var payments = await GetPayments();
            var lateRents = new List<LateRent>();

            foreach (var contract in contracts)
            {
                var month = FirstDay(contract.StartDate);

                while (month <= Today() && IsInContract(contract, month))
                {
                    var dueDate = GetDueDate(contract, month);
                    var paid = GetPaidAmount(payments, contract.Id, PaymentType.Loyer, month);

                    if (Today() > dueDate && paid < contract.MonthlyRent)
                    {
                        lateRents.Add(new LateRent
                        {
                            Contract = contract,
                            Month = month,
                            DueDate = dueDate,
                            PaidAmount = paid,
                            DaysLate = Today().DayNumber - dueDate.DayNumber
                        });
                    }

                    month = month.AddMonths(1);
                }
            }

            return lateRents.OrderByDescending(l => l.DaysLate).ToList();
        }

        public async Task<List<DepositRow>> GetDeposits()
        {
            var contracts = await GetContracts();
            var payments = await GetPayments();
            var deposits = new List<DepositRow>();

            foreach (var contract in contracts)
            {
                var paid = GetPaidAmount(payments, contract.Id, PaymentType.Caution, null);
                var status = PaymentStatus.Partial;

                if (paid == 0)
                {
                    status = PaymentStatus.Unpaid;
                }
                else if (paid >= contract.DepositAmount)
                {
                    status = PaymentStatus.Paid;
                }

                deposits.Add(new DepositRow { Contract = contract, PaidAmount = paid, Status = status });
            }

            return deposits;
        }

        public async Task<Dashboard> GetDashboard()
        {
            var rows = await GetRows(new PaymentFilter());
            var lateRents = await GetLateRents();

            var dashboard = new Dashboard
            {
                PaymentCount = rows.Count,
                LateCount = lateRents.Count,
                LastPayments = rows.Take(5).ToList()
            };

            foreach (var row in rows)
            {
                if (row.Payment.Type == PaymentType.Loyer)
                {
                    dashboard.TotalRent += row.Payment.Amount;
                }
                else
                {
                    dashboard.TotalDeposit += row.Payment.Amount;
                }
            }

            return dashboard;
        }

        // ---------- Écriture ----------

        // Ajoute (id = 0) ou modifie un paiement.
        // Retourne un message d'erreur, ou null si tout va bien.
        public async Task<string?> Save(int id, PaymentForm form)
        {
            var type = form.Type!.Value;
            var amount = form.Amount!.Value;
            DateOnly? month = null;

            if (type == PaymentType.Loyer)
            {
                month = ParseMonth(form.Month);

                if (month == null)
                {
                    return "Choisissez le mois concerné par le loyer.";
                }
            }

            if (form.PaymentDate > Today())
            {
                return "La date de paiement ne peut pas être dans le futur.";
            }

            if (decimal.Round(amount, 3) != amount)
            {
                return "Le montant accepte au maximum 3 chiffres après la virgule.";
            }

            var contract = await FindContract(form.TenantId!.Value, form.PropertyId!.Value, month);

            if (contract == null)
            {
                return "Aucun contrat ne relie ce locataire à ce logement pour cette période.";
            }

            var error = await CheckDoublePayment(id, contract, type, month, amount);

            if (error != null)
            {
                return error;
            }

            Payment? payment;

            if (id == 0)
            {
                payment = new Payment();
                _context.Payments.Add(payment);
            }
            else
            {
                payment = await _context.Payments.FindAsync(id);

                if (payment == null)
                {
                    return "Ce paiement n'existe plus.";
                }
            }

            payment.ContractId = contract.Id;
            payment.Type = type;
            payment.Amount = amount;
            payment.PaymentDate = form.PaymentDate!.Value;
            payment.Month = month;

            await _context.SaveChangesAsync();

            return null;
        }

        // Le contrat le plus récent qui correspond (month = null pour une caution)
        private async Task<Contract?> FindContract(int tenantId, int propertyId, DateOnly? month)
        {
            var contracts = await _context.Contracts
                .Where(c => c.TenantId == tenantId && c.PropertyId == propertyId)
                .OrderByDescending(c => c.StartDate)
                .ToListAsync();

            foreach (var contract in contracts)
            {
                if (month == null)
                {
                    return contract;
                }

                if (month >= FirstDay(contract.StartDate) && IsInContract(contract, month.Value))
                {
                    return contract;
                }
            }

            return null;
        }

        // Le total payé ne doit pas dépasser le loyer du mois ou la caution prévue
        private async Task<string?> CheckDoublePayment(int id, Contract contract,
            PaymentType type, DateOnly? month, decimal amount)
        {
            var payments = await _context.Payments
                .Where(p => p.ContractId == contract.Id)
                .AsNoTracking()
                .ToListAsync();

            var paid = GetPaidAmount(payments, contract.Id, type, month, id);
            var expected = GetExpectedAmount(contract, type);

            if (paid + amount > expected)
            {
                return $"Montant trop élevé : il reste {expected - paid:0.###} DT à payer " +
                       $"(total prévu : {expected:0.###} DT).";
            }

            return null;
        }

        public async Task<bool> Delete(int id)
        {
            var payment = await _context.Payments.FindAsync(id);

            if (payment == null)
            {
                return false;
            }

            _context.Payments.Remove(payment);
            await _context.SaveChangesAsync();

            return true;
        }

        // ---------- Petites fonctions ----------

        private static DateOnly Today()
        {
            return DateOnly.FromDateTime(DateTime.Today);
        }

        private static DateOnly FirstDay(DateOnly date)
        {
            return new DateOnly(date.Year, date.Month, 1);
        }

        private static bool IsInContract(Contract contract, DateOnly month)
        {
            return contract.EndDate == null || month <= contract.EndDate;
        }

        // Transforme "2026-12" en date (01/12/2026)
        private static DateOnly? ParseMonth(string? text)
        {
            if (DateOnly.TryParseExact(text + "-01", "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var month))
            {
                return month;
            }

            return null;
        }
    }
}
