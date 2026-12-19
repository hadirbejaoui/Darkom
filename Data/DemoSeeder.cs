using Darna.Models;
using Darna.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Darna.Data
{
    // Données FAUSSES pour tester l'application (seulement en mode développement).
    // Tous les comptes ont le mot de passe Test123!
    public static class DemoSeeder
    {
        private const string Password = "Test123!";

        public static async Task SeedAsync(IServiceProvider services)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();

            // Déjà fait : on ne recrée rien
            if (await users.FindByEmailAsync("karim@demo.tn") != null)
            {
                return;
            }

            // Tout ou rien : en cas d'erreur, la base reste comme avant
            using var transaction = await db.Database.BeginTransactionAsync();

            // ---------- Comptes ----------
            var karim = await CreateUser(users, "karim@demo.tn", "Karim Mansour", Roles.Owner);
            var leila = await CreateUser(users, "leila@demo.tn", "Leila Gharbi", Roles.Owner);
            var amine = await CreateUser(users, "amine@demo.tn", "Amine Trabelsi", Roles.Tenant);
            var sarra = await CreateUser(users, "sarra@demo.tn", "Sarra Ben Ali", Roles.Tenant);
            var yassine = await CreateUser(users, "yassine@demo.tn", "Yassine Jebali", Roles.Tenant);

            var amineTenant = await LinkTenant(db, amine);
            var sarraTenant = await LinkTenant(db, sarra);
            await LinkTenant(db, yassine);

            // ---------- Logements (types : 1 Appartement, 2 Maison, 3 Studio, 4 Villa) ----------
            var a1 = await AddProperty(db, karim, "Appartement A1", "Tunis", 1, 800, 100, 3, "Louée",
                "Appartement avec balcon et cuisine équipée.", new[] { 1, 4, 8 }, "salon", "cuisine", "chambre");
            var b2 = await AddProperty(db, leila, "Studio B2", "Ariana", 3, 550, 35, 1, "Louée",
                "Studio lumineux, proche du métro.", new[] { 1, 9 }, "studio", "chambre");
            var villa = await AddProperty(db, leila, "Villa avec jardin", "Manouba", 4, 2200, 250, 5, "Disponible",
                "Grande villa calme avec jardin et piscine.", new[] { 2, 6, 10, 11 }, "villa", "piscine", "living", "suite");
            var marsa = await AddProperty(db, karim, "Appartement vue mer à La Marsa", "La Marsa", 1, 1400, 120, 3, "Disponible",
                "À deux pas de la plage, grandes baies vitrées.", new[] { 1, 2, 4, 7 }, "sejour", "cuisine-blanche", "suite");
            var etudiant = await AddProperty(db, leila, "Studio étudiant au Campus", "Manouba", 3, 380, 28, 1, "Disponible",
                "Studio meublé à 5 minutes de l'université.", new[] { 1, 3, 9 }, "bureau", "chambre");
            var sousse = await AddProperty(db, karim, "Maison familiale à Sousse", "Sousse", 2, 1100, 160, 4, "Disponible",
                "Maison de deux étages avec terrasse.", new[] { 5, 6, 10 }, "maison", "escalier", "canape");
            var hammamet = await AddProperty(db, leila, "Villa moderne à Hammamet", "Hammamet", 4, 3000, 300, 4, "Disponible",
                "Villa avec piscine privée, idéale pour les vacances.", new[] { 2, 6, 11 }, "piscine", "villa", "living");
            var chalet = await AddProperty(db, karim, "Chalet à Aïn Draham", "Aïn Draham", 2, 900, 110, 3, "Disponible",
                "Chalet en pleine forêt, avec cheminée.", new[] { 3, 5, 10 }, "chalet", "canape");
            var centre = await AddProperty(db, karim, "Appartement au centre-ville", "Tunis", 1, 700, 75, 2, "Disponible",
                "En attente de validation par l'administrateur.", new[] { 1, 7 }, "canape", "cuisine");
            centre.ModerationStatus = "Pending";
            await db.SaveChangesAsync();

            // ---------- Avis ----------
            AddReview(db, a1, amine, 5, "Très bel appartement, propriétaire réactif. Je recommande.", 40);
            AddReview(db, a1, sarra, 4, "Bien situé et propre, un peu bruyant le soir.", 25);
            AddReview(db, b2, sarra, 5, "Parfait pour une personne, le métro est juste à côté.", 18);
            AddReview(db, b2, yassine, 3, "Correct, mais la salle de bain est petite.", 12);
            AddReview(db, villa, yassine, 5, "Le jardin et la piscine sont magnifiques !", 30);
            AddReview(db, marsa, amine, 5, "Vue incroyable sur la mer.", 9);
            AddReview(db, marsa, yassine, 4, "Très agréable, loyer un peu élevé.", 6);
            AddReview(db, etudiant, sarra, 4, "Pratique pour les étudiants et bon prix.", 15);
            AddReview(db, sousse, amine, 4, "Grande maison, idéale en famille.", 20);
            AddReview(db, hammamet, sarra, 2, "Arnaque !!! N'y allez pas !!!", 3);

            // Un avis signalé, à traiter par l'administrateur
            var signale = db.Reviews.Local.Last();
            signale.IsReported = true;
            signale.ReportReason = "Commentaire sans détails, peut-être faux.";

            db.Reports.Add(new Report { PropertyId = chalet.Id, ReporterId = yassine.Id, Reason = "Les photos ne correspondent pas à l'annonce." });

            // ---------- Favoris ----------
            foreach (var property in new[] { villa, marsa, hammamet })
            {
                db.Favorites.Add(new Favorite { TenantId = amineTenant.Id, PropertyId = property.Id });
            }
            db.Favorites.Add(new Favorite { TenantId = sarraTenant.Id, PropertyId = etudiant.Id });

            // ---------- Contrats de location et paiements ----------
            var thisMonth = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
            var amineContract = await AddContract(db, amineTenant, a1, thisMonth.AddMonths(-3));
            var sarraContract = await AddContract(db, sarraTenant, b2, thisMonth.AddMonths(-1));

            // Le mois en cours reste impayé : ces locataires apparaissent dans les retards après le 5
            AddPayments(db, amineContract);
            AddPayments(db, sarraContract);
            await db.SaveChangesAsync();

            // ---------- Réservations ----------
            var waiting = AddReservation(db, marsa, amine, 20, ReservationStatus.Pending);
            var accepted = AddReservation(db, sousse, sarra, 40, ReservationStatus.Accepted);
            var refused = AddReservation(db, villa, yassine, 15, ReservationStatus.Rejected);
            refused.ResponseReason = "Le logement est en travaux à cette date.";
            await db.SaveChangesAsync();

            await services.GetRequiredService<IContractService>().GenerateAsync(accepted.Id, null);

            // ---------- Messages et notifications ----------
            AddMessage(db, amine, karim, "Bonjour, l'appartement de La Marsa est-il toujours disponible ?", 3);
            AddMessage(db, karim, amine, "Bonjour Amine, oui. Vous pouvez le visiter samedi.", 2);
            AddMessage(db, amine, karim, "Parfait, à samedi !", 1);
            AddMessage(db, sarra, leila, "Bonjour, le chauffage fonctionne-t-il bien ?", 1);

            db.Notifications.Add(new Notification { UserId = karim.Id, Text = "Nouvelle demande de réservation d'Amine Trabelsi", Link = "/Reservations/Details/" + waiting.Id });
            db.Notifications.Add(new Notification { UserId = sarra.Id, Text = "Votre réservation à Sousse a été acceptée", Link = "/Reservations/Details/" + accepted.Id });
            db.Notifications.Add(new Notification { UserId = leila.Id, Text = "Nouveau message de Sarra Ben Ali", Link = "/Messages" });
            await db.SaveChangesAsync();

            await transaction.CommitAsync();
        }

        private static async Task<ApplicationUser> CreateUser(UserManager<ApplicationUser> users, string email, string name, string role)
        {
            var user = new ApplicationUser { UserName = email, Email = email, FullName = name, EmailConfirmed = true };
            var result = await users.CreateAsync(user, Password);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException("Compte de test impossible à créer : " + email);
            }

            await users.AddToRoleAsync(user, role);
            return user;
        }

        // Reprend la fiche locataire qui porte ce nom, ou la crée
        private static async Task<Tenant> LinkTenant(ApplicationDbContext db, ApplicationUser user)
        {
            var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.FullName == user.FullName && t.UserId == null);

            if (tenant == null)
            {
                tenant = new Tenant { FullName = user.FullName };
                db.Tenants.Add(tenant);
            }

            tenant.UserId = user.Id;
            await db.SaveChangesAsync();
            return tenant;
        }

        // Crée le logement (ou complète celui qui existe déjà) avec ses photos
        private static async Task<Property> AddProperty(ApplicationDbContext db, ApplicationUser owner, string name, string city,
            int typeId, decimal rent, int surface, int bedrooms, string status, string description, int[] features, params string[] photos)
        {
            var property = await db.Properties.Include(p => p.Images).Include(p => p.Features)
                .FirstOrDefaultAsync(p => p.Name == name);

            if (property == null)
            {
                property = new Property
                {
                    Name = name, City = city, Address = city, PropertyTypeId = typeId, MonthlyRent = rent,
                    Deposit = rent * 2, Surface = surface, Bedrooms = bedrooms, Bathrooms = bedrooms > 3 ? 2 : 1,
                    Capacity = bedrooms * 2, Status = status, Description = description, ModerationStatus = "Approved"
                };
                db.Properties.Add(property);
            }

            property.OwnerId ??= owner.Id;

            if (property.Features.Count == 0)
            {
                property.Features = await db.Features.Where(f => features.Contains(f.Id)).ToListAsync();
            }

            if (property.Images.Count == 0)
            {
                foreach (var photo in photos)
                {
                    property.Images.Add(new PropertyImage { FilePath = "/images/demo/" + photo + ".jpg", IsMain = photo == photos[0] });
                }
            }

            await db.SaveChangesAsync();
            return property;
        }

        private static void AddReview(ApplicationDbContext db, Property property, ApplicationUser author, int rating, string comment, int daysAgo)
        {
            db.Reviews.Add(new Review { PropertyId = property.Id, AuthorId = author.Id, Rating = rating, Comment = comment, CreatedAt = DateTime.Now.AddDays(-daysAgo) });
        }

        private static async Task<Contract> AddContract(ApplicationDbContext db, Tenant tenant, Property property, DateOnly start)
        {
            var contract = await db.Contracts.FirstOrDefaultAsync(c => c.TenantId == tenant.Id && c.PropertyId == property.Id);

            if (contract == null)
            {
                contract = new Contract
                {
                    TenantId = tenant.Id, PropertyId = property.Id, StartDate = start,
                    MonthlyRent = property.MonthlyRent, DepositAmount = property.MonthlyRent * 2
                };
                db.Contracts.Add(contract);
                await db.SaveChangesAsync();
            }

            return contract;
        }

        // La caution puis les loyers des mois passés (seulement si rien n'est déjà payé)
        private static void AddPayments(ApplicationDbContext db, Contract contract)
        {
            if (db.Payments.Any(p => p.ContractId == contract.Id))
            {
                return;
            }

            db.Payments.Add(new Payment { ContractId = contract.Id, Type = PaymentType.Caution, Amount = contract.DepositAmount, PaymentDate = contract.StartDate });

            var month = new DateOnly(contract.StartDate.Year, contract.StartDate.Month, 1);
            var thisMonth = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);

            for (; month < thisMonth; month = month.AddMonths(1))
            {
                db.Payments.Add(new Payment { ContractId = contract.Id, Type = PaymentType.Loyer, Amount = contract.MonthlyRent, PaymentDate = month.AddDays(2), Month = month });
            }
        }

        private static Reservation AddReservation(ApplicationDbContext db, Property property, ApplicationUser tenant, int startInDays, ReservationStatus status)
        {
            var start = DateTime.Today.AddDays(startInDays);
            var reservation = new Reservation
            {
                PropertyId = property.Id, TenantId = tenant.Id, StartDate = start, DurationMonths = 6, EndDate = start.AddMonths(6),
                MonthlyRent = property.MonthlyRent, Deposit = property.Deposit, TotalAmount = property.MonthlyRent * 6,
                Status = status, Message = "Bonjour, je suis intéressé par ce logement.",
                RespondedAt = status == ReservationStatus.Pending ? null : DateTime.UtcNow
            };
            db.Reservations.Add(reservation);
            return reservation;
        }

        private static void AddMessage(ApplicationDbContext db, ApplicationUser from, ApplicationUser to, string text, int hoursAgo)
        {
            db.Messages.Add(new Message { SenderId = from.Id, ReceiverId = to.Id, Content = text, SentAt = DateTime.Now.AddHours(-hoursAgo) });
        }
    }
}
