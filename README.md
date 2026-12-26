# TP4 : Architecture en couches, Repository générique et Identity

Application ASP.NET Core MVC de location de films. Un utilisateur connecté loue un film disponible, l'administrateur gère le catalogue.

Ce dépôt est la suite des [TP1, TP2 et TP3](https://github.com/yahya0X/tp-.net).

Les réponses aux questions Q1 à Q11 sont dans [docs/REPONSES.md](docs/REPONSES.md).

## Architecture

Règle de dépendance : **Controller → Service → Repository → DbContext**.

| Dossier | Contenu |
|---|---|
| `Controllers` | Contrôleurs MVC, sans aucun `DbContext` |
| `Services` | Règles métier et requêtes LINQ |
| `Repositories` | Repository générique, repositories spécifiques, Unit of Work |
| `Data` | `CatalogDbContext`, `RentalDbContext`, `AppIdentityDbContext`, seed |
| `Models` | Entités |
| `ViewModels` | Objets destinés aux vues |
| `Areas/Identity` | Inscription, connexion, déconnexion, accès refusé |

| Stockage | Contenu |
|---|---|
| `MovieRentalCatalogDb` | Films et genres |
| `MovieRentalRentalDb` | Clients, abonnements et locations |
| `MovieRentalIdentityDb` | Utilisateurs et rôles |
| MongoDB `MovieRentalReviews` | Avis |

## Prérequis

- SDK .NET 10
- SQL Server LocalDB
- MongoDB sur `localhost:27017` (facultatif : sans lui, seuls les avis sont indisponibles)
- Une connexion Internet, car Bootstrap et jQuery sont chargés par CDN

## Lancer le projet

Depuis le dossier `MovieRental` :

```powershell
dotnet tool install --global dotnet-ef
```

Définir le mot de passe de l'administrateur (8 caractères minimum, avec une majuscule, une minuscule et un chiffre) :

```powershell
dotnet user-secrets set "Admin:Password" "VOTRE_MOT_DE_PASSE"
```

Créer les migrations, si le dossier `Migrations` n'existe pas encore :

```powershell
dotnet ef migrations add InitialCatalog --context CatalogDbContext --output-dir Migrations/Catalog
dotnet ef migrations add InitialRental --context RentalDbContext --output-dir Migrations/Rental
dotnet ef migrations add InitialIdentity --context AppIdentityDbContext --output-dir Migrations/Identity
```

Créer les bases :

```powershell
dotnet ef database update --context CatalogDbContext
dotnet ef database update --context RentalDbContext
dotnet ef database update --context AppIdentityDbContext
```

Lancer :

```powershell
dotnet run
```

L'application s'ouvre sur `https://localhost:7175`. Le compte administrateur est `admin@movierental.tn`, avec le mot de passe défini plus haut.

## Règles d'accès

| Ressource | Accès |
|---|---|
| Liste et détails des films et des genres | Tout le monde |
| Louer un film, Mes locations, donner un avis | Utilisateur connecté |
| Création, édition et suppression de films et de genres | Admin |
| Utilisateurs, clients, statistiques | Admin |

## Requêtes LINQ

| N° | Méthode | Page |
|---|---|---|
| 1 | `MovieService.GetByGenreNameAsync` | `/Movie/ParGenre?nom=Action` |
| 2 | `MovieService.GetAllSortedAsync` | `/Stats` |
| 3 | `MovieService.GetByGenreIdAsync` | `/Genre/Details/{id}` |
| 4 | `MovieService.GetAvailableByGenreAsync` | `/Movie/Disponibles` |
| 5 | `MovieService.GetMovieListAsync` | `/Stats` |
| 6 | `GenreService.GetMovieCountByGenreAsync` | `/Stats` |
| 7 | `MovieService.SearchAsync` | `/Movie` |
| 8 | `GenreService.CanDeleteGenreAsync` | `/Genre/Delete/{id}` |
| 9 | `RentalService.GetLastRentalsAsync` | `/Rental/Dernieres?n=3` |
| 10 | `RentalService.GetMostRentedMoviesAsync` | `/Stats` |
| 11 | `RentalService.GetNeverRentedMoviesAsync` | `/Stats` |
| 12 | `RentalService.GetAverageRentalsPerCustomerAsync` | `/Stats` |
