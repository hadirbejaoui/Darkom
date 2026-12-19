-- Données d'exemple (locataires, logements, contrats) pour essayer le module.
-- Le script ne fait rien si la table des locataires contient déjà des données.
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

IF NOT EXISTS (SELECT 1 FROM Tenants)
BEGIN
    INSERT INTO Tenants (FullName) VALUES (N'Amine Trabelsi'), (N'Sarra Ben Ali');
    INSERT INTO Properties (Name, Address) VALUES (N'Appartement A1', N'Tunis'), (N'Studio B2', N'Ariana');

    INSERT INTO Contracts (TenantId, PropertyId, StartDate, MonthlyRent, DepositAmount, PaymentDueDay)
    SELECT t.Id, p.Id, '2026-11-01', 800, 1600, 5
    FROM Tenants t, Properties p
    WHERE t.FullName = N'Amine Trabelsi' AND p.Name = N'Appartement A1';

    INSERT INTO Contracts (TenantId, PropertyId, StartDate, MonthlyRent, DepositAmount, PaymentDueDay)
    SELECT t.Id, p.Id, '2026-12-01', 550, 1100, 5
    FROM Tenants t, Properties p
    WHERE t.FullName = N'Sarra Ben Ali' AND p.Name = N'Studio B2';
END


-- ---------- Données d'exemple du module Logements ----------
-- À lancer avec : sqlcmd -S "(localdb)\mssqllocaldb" -d DarnaDB -I -f 65001 -i Scripts/donnees-test.sql
-- Propriétaires et logements (ne fait rien si les propriétaires existent déjà)
IF NOT EXISTS (SELECT 1 FROM Owners)
BEGIN
    INSERT INTO Owners (FullName) VALUES (N'Karim Mansour'), (N'Leila Gharbi');

    UPDATE Properties SET OwnerId = (SELECT Id FROM Owners WHERE FullName = N'Karim Mansour'),
        City = N'Tunis', PropertyTypeId = 1, MonthlyRent = 800, Surface = 100, Bedrooms = 3, Bathrooms = 1,
        Capacity = 5, Description = N'Appartement avec balcon et cuisine équipée.'
        WHERE Name = N'Appartement A1';
    UPDATE Properties SET OwnerId = (SELECT Id FROM Owners WHERE FullName = N'Leila Gharbi'),
        City = N'Ariana', PropertyTypeId = 3, MonthlyRent = 550, Surface = 35, Bedrooms = 1, Bathrooms = 1,
        Capacity = 2, Description = N'Studio lumineux, proche du métro.'
        WHERE Name = N'Studio B2';

    INSERT INTO Properties (Name, Address, City, Description, PropertyTypeId, OwnerId, MonthlyRent, Surface,
        Bedrooms, Bathrooms, Capacity, Status, IsDeleted, CreatedAt)
    VALUES
    (N'Appartement moderne à Manouba', N'12 rue de la Liberté', N'Manouba', N'Appartement avec balcon et cuisine équipée.',
        1, (SELECT Id FROM Owners WHERE FullName = N'Karim Mansour'), 800, 100, 3, 1, 6, N'Disponible', 0, GETDATE()),
    (N'Villa avec jardin', N'5 avenue des Orangers', N'Manouba', N'Grande villa calme avec jardin et piscine.',
        4, (SELECT Id FROM Owners WHERE FullName = N'Leila Gharbi'), 2200, 250, 5, 3, 10, N'Disponible', 0, GETDATE()),
    (N'Maison familiale', N'8 rue des Jasmins', N'Ariana', N'Maison de deux étages.',
        2, (SELECT Id FROM Owners WHERE FullName = N'Karim Mansour'), 1200, 150, 4, 2, 8, N'Louée', 0, GETDATE());
END
