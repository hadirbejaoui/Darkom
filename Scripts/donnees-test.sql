-- Données d'exemple (locataires, logements, contrats) pour essayer le module.
-- Le script ne fait rien si la table des locataires contient déjà des données.
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
-- Lancer l'application une première fois (création de la base), puis :
-- sqlcmd -S "(localdb)\mssqllocaldb" -d DarnaDB_Integration -I -f 65001 -i Scripts/donnees-test.sql
-- Ces logements n'ont pas de propriétaire : l'administrateur en choisit un pour permettre la réservation.

IF NOT EXISTS (SELECT 1 FROM Tenants)
BEGIN
    INSERT INTO Tenants (FullName) VALUES (N'Amine Trabelsi'), (N'Sarra Ben Ali');
    INSERT INTO Properties (Name, Address, City, Description, PropertyTypeId, MonthlyRent, Deposit, Surface,
        Bedrooms, Bathrooms, Capacity, Status, ModerationStatus, IsDeleted, CreatedAt)
    VALUES
    (N'Appartement A1', N'Tunis', N'Tunis', N'Appartement avec balcon.', 1, 800, 1600, 100, 3, 1, 5, N'Louée', N'Approved', 0, GETDATE()),
    (N'Studio B2', N'Ariana', N'Ariana', N'Studio proche du métro.', 3, 550, 1100, 35, 1, 1, 2, N'Louée', N'Approved', 0, GETDATE()),
    (N'Villa avec jardin', N'5 avenue des Orangers', N'Manouba', N'Grande villa calme.', 4, 2200, 4400, 250, 5, 3, 10, N'Disponible', N'Approved', 0, GETDATE());

    INSERT INTO Contracts (TenantId, PropertyId, StartDate, MonthlyRent, DepositAmount, PaymentDueDay)
    SELECT t.Id, p.Id, '2026-11-01', 800, 1600, 5
    FROM Tenants t, Properties p
    WHERE t.FullName = N'Amine Trabelsi' AND p.Name = N'Appartement A1';

    INSERT INTO Contracts (TenantId, PropertyId, StartDate, MonthlyRent, DepositAmount, PaymentDueDay)
    SELECT t.Id, p.Id, '2026-12-01', 550, 1100, 5
    FROM Tenants t, Properties p
    WHERE t.FullName = N'Sarra Ben Ali' AND p.Name = N'Studio B2';
END
