# Darna — Application de gestion et de location immobilière

Darna est une application web qui met en relation des **propriétaires** et des **locataires**.
Elle gère les annonces de logements, les réservations, les contrats, les paiements,
les avis, la messagerie et les notifications, avec un espace d'administration.

Projet réalisé **en équipe** dans le cadre du cours **.NET / ASP.NET Core MVC** — TEK-UP.
Ma contribution : les modules **Paiements** et **Logements**, et l'intégration de l'ensemble.

---

## Description

Darna simplifie la location d'un logement, de la recherche jusqu'au paiement du loyer.

- **Catalogue** : logements avec photos, recherche, filtres, tri et favoris
- **Réservations** : demande du locataire, réponse du propriétaire, contrat en PDF
- **Paiements** : loyers, cautions, retards et reçus en PDF
- **Communauté** : avis notés, messagerie et notifications
- **Administration** : gestion des comptes, des annonces, des signalements et des avis
- **Trois rôles** : administrateur, propriétaire et locataire

---

## Technologies

| Élément | Version |
|---|---|
| Framework | .NET 10.0 (SDK 10.0.401) |
| Type de projet | ASP.NET Core MVC |
| ORM | Entity Framework Core 10.0.0 |
| Base de données | SQL Server LocalDB |
| Authentification | ASP.NET Core Identity (rôles Admin, Owner, Tenant) |
| Interface | Bootstrap 5 + Bootstrap Icons |

---

## Prérequis

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0)
- SQL Server **LocalDB** (installé avec Visual Studio, ou avec SQL Server Express)
- Git
- Un éditeur : Visual Studio 2026 ou VS Code (avec l'extension **C# Dev Kit**)

Vérifier l'installation :

```bash
dotnet --version
git --version
```

---

## Installation et lancement

```bash
# 1. Récupérer le projet
git clone https://github.com/hadirbejaoui/Darkom.git
cd Darkom

# 2. Restaurer les packages et l'outil Entity Framework
dotnet restore
dotnet tool restore

# 3. Lancer l'application
dotnet run --project Darna.csproj
```

Ouvrir ensuite l'adresse affichée dans le terminal (par exemple `https://localhost:7xxx`).

> La base de données `DarnaDB_Integration` est **créée et mise à jour automatiquement** au démarrage
> (`Database.MigrateAsync()` dans `Program.cs`). Les rôles et un compte administrateur
> sont créés par `Data/DbSeeder.cs`.

### Compte administrateur (développement uniquement)

| Email | Mot de passe |
|---|---|
| `admin@darna.com` | `Admin123!` |

Les comptes **Propriétaire** et **Locataire** se créent depuis la page **Inscription**.

### Chaîne de connexion

Dans `appsettings.json` :

```json
"DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=DarnaDB_Integration;Trusted_Connection=True;TrustServerCertificate=True;"
```

---

## Rôles

| Rôle | Ce qu'il peut faire |
|---|---|
| **Admin** | Gérer les utilisateurs, valider ou rejeter les annonces, suspendre des comptes, traiter les signalements, modérer les avis, consulter les statistiques globales |
| **Owner** (propriétaire) | Publier et gérer ses logements, répondre aux réservations, échanger avec les locataires |
| **Tenant** (locataire) | Chercher un logement, réserver, donner un avis, échanger avec les propriétaires |
