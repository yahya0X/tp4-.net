# TP4 : réponses aux questions Q1 à Q11

Les traces, le SQL et les captures viennent d'une exécution réelle du projet sur un serveur Windows de GitHub Actions, avec SQL Server LocalDB et MongoDB. Pour Q1, Q5, Q7, Q10 et Q11, l'erreur a été reproduite sur une copie du projet modifiée pour l'occasion.

## Q1. Pourquoi une InvalidOperationException à la résolution du repository ?

Avec l'enregistrement de l'énoncé :

```csharp
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
```

le conteneur doit construire `GenericRepository<Genre>`, dont le constructeur demande un `DbContext` :

```csharp
public GenericRepository(DbContext context)
```

Or `AddDbContext<CatalogDbContext>()` enregistre le type `CatalogDbContext`, pas sa classe de base `DbContext`. Le conteneur cherche le type exact demandé et ne remonte pas l'héritage. Erreur obtenue au démarrage :

```
System.InvalidOperationException: Unable to resolve service for type 'Microsoft.EntityFrameworkCore.DbContext'
while attempting to activate 'MovieRental.Repositories.GenericRepository`1[MovieRental.Models.Genre]'.
```

En développement, elle est regroupée dans une `AggregateException` dès `builder.Build()`, car ASP.NET Core vérifie tous les services au démarrage. La même erreur apparaît pour `Customer` et `Rental`.

Le fait d'avoir plusieurs contextes interdit la correction rapide qui consiste à associer `DbContext` à un seul d'entre eux. Si `DbContext` pointait vers `CatalogDbContext`, `GenericRepository<Rental>` serait construit, puis échouerait à l'usage avec « Cannot create a DbSet for 'Rental' because this type is not included in the model for the context ».

**Solution retenue : un repository générique par contexte.**

```csharp
public class CatalogRepository<T> : GenericRepository<T> where T : class
{
    public CatalogRepository(CatalogDbContext context) : base(context) { }
}

public class RentalRepository<T> : GenericRepository<T> where T : class
{
    public RentalRepository(RentalDbContext context) : base(context) { }
}
```

```csharp
builder.Services.AddScoped<IGenericRepository<Genre>, CatalogRepository<Genre>>();
builder.Services.AddScoped<IGenericRepository<Customer>, RentalRepository<Customer>>();
builder.Services.AddScoped<IGenericRepository<Rental>, RentalRepository<Rental>>();
```

**Comparaison avec l'alternative `IGenericRepository<T, TContext>`.** Elle permet un seul enregistrement ouvert, mais chaque service devrait écrire `IGenericRepository<Rental, RentalDbContext>`. Le service connaîtrait alors le `DbContext`, ce qui casse la règle Controller → Service → Repository → DbContext. Avec la solution retenue, le choix du contexte reste dans `Program.cs`. Son coût est une ligne d'enregistrement par entité.

## Q2. Où appeler SaveChangesAsync() ?

| Emplacement | Avantage | Inconvénient |
|---|---|---|
| Repository | Simple | Chaque opération est validée seule, impossible de grouper plusieurs modifications |
| Service, directement sur le `DbContext` | Le service connaît la fin de l'opération métier | Le service dépend d'EF Core et du contexte |
| Unit of Work | Une validation par opération métier, sans exposer le contexte | Une petite classe de plus |

**Choix : une Unit of Work, appelée par le service.** Le service décide *quand* valider, la Unit of Work sait *comment* le faire. Le repository ne fait que préparer les modifications.

Il y a une Unit of Work par contexte, `ICatalogUnitOfWork` et `IRentalUnitOfWork`, car un `SaveChangesAsync()` ne couvre qu'un seul `DbContext`. Elles ne rendent pas une opération atomique entre deux bases : ce cas est traité par compensation (voir Q8 et Q10).

## Q3. Pourquoi IReviewRepository n'hérite-t-il pas d'IGenericRepository&lt;T&gt; ?

`IGenericRepository<T>` est un contrat pensé pour EF Core, alors que les avis sont stockés dans MongoDB :

- **Pas de suivi des modifications.** `Update` et `Remove` préparent une modification envoyée plus tard par `SaveChangesAsync()`. Le driver MongoDB écrit immédiatement et n'a pas d'équivalent.
- **Pas de `DbContext` ni de `DbSet`.** L'accès passe par `IMongoCollection<Review>`.
- **`Query()` n'aurait pas le même sens.** Les opérateurs EF Core comme `Include`, `AsNoTracking` ou `ToQueryString` ne s'appliquent pas à MongoDB.
- **Les besoins sont différents.** Il faut lire les avis d'un film, calculer une moyenne et ajouter un avis, rien de plus.

Hériter obligerait à écrire des méthodes vides ou qui lèvent `NotSupportedException`. Ce serait une violation du principe de substitution de Liskov et du principe de ségrégation des interfaces.

## Requête n°4 : SQL généré et pagination

La page `/Stats` affiche les deux SQL obtenus avec `ToQueryString()`.

**Version correcte, exécution différée :**

```csharp
_movies.Query()
    .Include(m => m.Genre)
    .Where(m => m.GenreId == genreId && m.IsAvailable)
    .OrderBy(m => m.Name)
    .ThenBy(m => m.Id)
    .Skip((page - 1) * pageSize)
    .Take(pageSize);
```

SQL affiché par `/Stats` pour la page 2, avec 5 films par page :

```sql
DECLARE @genreId uniqueIdentifier = '84ca0bcd-082c-49cb-aa77-ea2f1f5f8285';
DECLARE @p int = 5;

SELECT [m0].[Id], [m0].[GenreId], [m0].[ImageUrl], [m0].[IsAvailable], [m0].[Name], [g].[Id], [g].[Name]
FROM (
    SELECT [m].[Id], [m].[GenreId], [m].[ImageUrl], [m].[IsAvailable], [m].[Name]
    FROM [Movies] AS [m]
    WHERE [m].[GenreId] = @genreId AND [m].[IsAvailable] = CAST(1 AS bit)
    ORDER BY [m].[Name], [m].[Id]
    OFFSET @p ROWS FETCH NEXT @p ROWS ONLY
) AS [m0]
INNER JOIN [Genres] AS [g] ON [m0].[GenreId] = [g].[Id]
ORDER BY [m0].[Name], [m0].[Id]
```

`Skip` devient `OFFSET ... ROWS` et `Take` devient `FETCH NEXT ... ROWS ONLY`. Le même paramètre `@p` sert deux fois, car à la page 2 on saute 5 films et on en prend 5.

**Version avec `ToList()` trop tôt** (`GetAvailableByGenreInMemoryAsync`) :

```csharp
var allMovies = await _movies.Query().Include(m => m.Genre).ToListAsync();
return allMovies.Where(...).OrderBy(...).Skip(...).Take(...).ToList();
```

```sql
SELECT [m].[Id], [m].[GenreId], [m].[ImageUrl], [m].[IsAvailable], [m].[Name], [g].[Id], [g].[Name]
FROM [Movies] AS [m]
INNER JOIN [Genres] AS [g] ON [m].[GenreId] = [g].[Id]
```

Il n'y a plus ni `WHERE`, ni `ORDER BY`, ni `OFFSET`.

| | Exécution différée | `ToList()` trop tôt |
|---|---|---|
| Type manipulé | `IQueryable<Movie>` | `List<Movie>` |
| Filtre, tri, pagination | Dans SQL Server | En mémoire, dans l'application |
| Lignes transférées | Une page au maximum | Toute la table |

Un `IQueryable` ne fait que décrire la requête. Elle est envoyée quand on demande le résultat avec `ToListAsync`, `CountAsync` ou `FirstOrDefaultAsync`. Tout ce qui est écrit après `ToList()` est du LINQ to Objects et ne change plus le SQL.

![Page des statistiques avec les deux SQL](captures/9-statistiques.png)

## Q4. Pourquoi pas de join entre Rental et Movie ?

`Rental` appartient à `RentalDbContext` et `Movie` à `CatalogDbContext`. EF Core traduit une requête avec le modèle et la connexion d'**un seul** contexte. Une requête qui mélange deux contextes lève une `InvalidOperationException` (« Cannot use multiple context instances within a single query execution »). De plus, les données sont dans deux bases qui pourraient se trouver sur deux serveurs.

**Le piège à éviter, le N+1 :**

```csharp
foreach (var rental in rentals)
{
    var movie = await _movies.GetByIdAsync(rental.MovieId);
}
```

Pour 100 locations de films différents, cela fait 1 requête pour les locations et 100 pour les films.

**Stratégie retenue, deux requêtes quel que soit le nombre de locations :**

1. Lire les locations du client dans `RentalDbContext`.
2. Lire en une fois les titres nécessaires dans `CatalogDbContext`, avec `Contains`.
3. Assembler en mémoire avec un dictionnaire.

```csharp
var titles = await _movies.Query()
    .Where(m => movieIds.Contains(m.Id))
    .ToDictionaryAsync(m => m.Id, m => m.Name);
```

Si un film a été supprimé du catalogue, l'historique affiche « Film supprimé », car aucune clé étrangère ne relie les deux bases.

## Q5. Que se passe-t-il si MovieService est en singleton ?

```csharp
builder.Services.AddSingleton<IMovieService, MovieService>();
```

**En développement**, l'application ne démarre pas. ASP.NET Core active la validation des portées et `builder.Build()` lève une `AggregateException` contenant :

```
Cannot consume scoped service 'MovieRental.Repositories.IMovieRepository'
from singleton 'MovieRental.Services.IMovieService'.
```

**En production**, cette validation est désactivée par défaut. L'application démarre, ce qui est plus dangereux. Résultat de 300 requêtes `GET /Movie`, envoyées par groupes de 30 en même temps :

| Réponse | Nombre |
|---|---|
| `200` | 42 |
| `500` | 258 |

Les journaux contiennent l'erreur :

```
System.InvalidOperationException: A second operation was started on this context instance
before a previous operation completed.
```

**Captive dependency.** Un service à longue durée de vie retient un service à durée plus courte. Le singleton vit pendant toute l'application et garde le `MovieRepository` reçu à sa création, donc aussi son `CatalogDbContext`. Ce contexte, prévu pour une seule requête HTTP, n'est jamais libéré. Conséquences :

- `DbContext` n'est pas thread-safe : deux requêtes simultanées sur le même contexte provoquent l'erreur ci-dessus.
- Les entités suivies s'accumulent en mémoire et peuvent être périmées.
- Une erreur de sauvegarde laisse le contexte dans un mauvais état pour tous les utilisateurs suivants.

**Correction :** un service qui dépend d'un `DbContext` s'enregistre en `Scoped`.

## Q6. Où placer Identity ?

**Choix : un troisième contexte, `AppIdentityDbContext`, avec sa propre base.**

| Contexte | Responsabilité |
|---|---|
| `CatalogDbContext` | Films et genres |
| `RentalDbContext` | Clients et locations |
| `AppIdentityDbContext` | Comptes, mots de passe hachés, rôles |

- **Dans `CatalogDbContext` :** le catalogue est public et lu par tout le monde, il n'a pas à contenir des données d'authentification.
- **Dans `RentalDbContext` :** c'est l'option la plus proche, car un client correspond à un utilisateur. Une seule transaction serait possible, mais une location est une donnée métier alors qu'un compte est une donnée de sécurité. Un administrateur a aussi un compte sans être forcément client.
- **Contexte dédié :** les migrations, les droits d'accès et les sauvegardes sont indépendants. L'inconvénient est l'absence de transaction commune avec le client, traitée en Q8.

**Pourquoi `CustomerId` n'a-t-il pas de clé étrangère ?** SQL Server n'accepte pas de contrainte `FOREIGN KEY` entre deux bases. EF Core ne peut pas non plus déclarer une relation vers une entité d'un autre contexte. `CustomerId` est donc une référence logique, dont la cohérence est assurée par `CustomerService`.

**Tables créées dans `MovieRentalIdentityDb`** (résultat de `sqlcmd`) :

```
TABLE_NAME
----------
__EFMigrationsHistory
AspNetRoleClaims
AspNetRoles
AspNetUserClaims
AspNetUserLogins
AspNetUserRoles
AspNetUsers
AspNetUserTokens
```

**Colonnes de `AspNetUsers`** :

```
COLUMN_NAME|DATA_TYPE|CHARACTER_MAXIMUM_LENGTH|IS_NULLABLE
-----------|---------|------------------------|-----------
City       |nvarchar |100                     |NO
CustomerId |int      |NULL                    |YES
Email      |nvarchar |256                     |YES
```

## Q7. Que se passe-t-il si on inverse UseAuthentication et UseAuthorization ?

- `UseAuthentication` lit le cookie et remplit `HttpContext.User`.
- `UseAuthorization` vérifie si `HttpContext.User` a le droit d'accéder à l'action.

Si l'autorisation passe en premier, `HttpContext.User` est encore anonyme. Comportement observé :

- Un utilisateur connecté qui ouvre `/Rental/MesLocations` est renvoyé vers la page de connexion, alors que son cookie est valide. Se reconnecter ne change donc rien.
- L'administrateur ne peut plus ouvrir `/Genre/Create`.
- Les pages publiques marchent toujours et le menu affiche même l'utilisateur comme connecté, car l'authentification s'exécute avant la vue. Le problème est donc trompeur.

Il n'y a ni erreur de compilation ni exception.

Trace après l'inversion, avec un client et un administrateur connectés :

```
client   GET  /Movie               -> 200
client   GET  /Rental/MesLocations -> 302 /Identity/Account/Login?ReturnUrl=%2FRental%2FMesLocations
admin    GET  /Genre/Create        -> 302 /Identity/Account/Login?ReturnUrl=%2FGenre%2FCreate
```

## Q8. Que se passe-t-il si la création du client échoue ?

L'utilisateur est créé dans `MovieRentalIdentityDb`, puis le client dans `MovieRentalRentalDb`. Aucune transaction locale ne couvre les deux. Si la seconde écriture échoue, il reste un utilisateur dont `CustomerId` est `null`.

**Stratégie 1, la compensation.** On supprime l'utilisateur si la création du client échoue. L'inscription est refusée alors que le compte était valide, et la suppression peut échouer elle aussi, par exemple si l'application s'arrête entre les deux.

**Stratégie 2, la création paresseuse.** On garde l'utilisateur et on crée le client plus tard, à la première location.

**Choix : la création paresseuse, avec une première tentative dès l'inscription.** La méthode `EnsureCustomerAsync` est appelée aux deux moments :

1. Si l'utilisateur a déjà un `CustomerId`, elle le renvoie.
2. Sinon, elle cherche un client portant son `UserId`.
3. S'il n'existe pas, elle le crée.
4. Elle enregistre l'identifiant dans `ApplicationUser.CustomerId`.

Elle est plus robuste, car elle peut être relancée sans danger. Si le client a été créé mais que la mise à jour de l'utilisateur a échoué, l'étape 2 le retrouve au lieu de créer un doublon. Un index unique sur `Customer.UserId` protège contre deux créations simultanées.

La recherche se fait par `UserId` et non par e-mail. Comme l'e-mail n'est pas confirmé, quelqu'un pourrait sinon s'inscrire avec l'adresse d'un client existant et récupérer ses locations.

L'énoncé place le `Customer` « dans le catalogue ». Depuis le TP3, il se trouve dans `RentalDbContext`, avec les locations, et il y est resté.

### Lecture du mot de passe administrateur (II.3)

Le mot de passe est défini hors du dépôt :

```powershell
dotnet user-secrets set "Admin:Password" "VOTRE_MOT_DE_PASSE"
```

Il est lu dans `IdentitySeeder` par la configuration :

```csharp
var password = config["Admin:Password"];
```

`WebApplication.CreateBuilder` ajoute les User Secrets en développement. La variable d'environnement `Admin__Password` fonctionne aussi. Sans mot de passe, le compte n'est pas créé et un avertissement est écrit dans les logs.

## Q9. Non connecté ou connecté sans le bon rôle ?

Pour `GET /Genre/Create`, protégée par `[Authorize(Roles = "Admin")]` :

| Utilisateur | Mécanisme | Réponse HTTP |
|---|---|---|
| Non connecté | Challenge (« qui êtes-vous ? ») | `302` vers `/Identity/Account/Login?ReturnUrl=%2FGenre%2FCreate` |
| Connecté sans le rôle | Forbid (« vous n'avez pas le droit ») | `302` vers `/Identity/Account/AccessDenied?ReturnUrl=%2FGenre%2FCreate` |
| Admin | Autorisé | `200` |

Dans une API, ces deux cas correspondent à `401 Unauthorized` et `403 Forbidden`. L'authentification par cookie les remplace par des redirections, car elle s'adresse à un navigateur.

Codes relevés pour chaque type d'utilisateur (`Login` et `AccessDenied` sont des redirections `302`) :

| Page | Anonyme | Client | Admin |
|---|---|---|---|
| `/Movie`, `/Movie/Details/1`, `/Movie/Disponibles`, `/Genre` | 200 | 200 | 200 |
| `/Genre/Create`, `/Genre/Edit`, `/Genre/Delete` | Login | AccessDenied | 200 |
| `/Movie/Create`, `/Movie/Edit/1`, `/Movie/Delete/1` | Login | AccessDenied | 200 |
| `/Rental/MesLocations`, `/Rental/Dernieres` | Login | 200 | 200 |
| `/UserManagement`, `/Customer`, `/Stats` | Login | AccessDenied | 200 |

Un `POST /Rental/Louer/2` envoyé sans jeton antiforgery reçoit `400 Bad Request`.

## Q10. Deux clients louent le même film au même instant

**Scénario sans protection :**

| Temps | Client A | Client B |
|---|---|---|
| t1 | Lit le film 1, `IsAvailable = true` | |
| t2 | | Lit le film 1, `IsAvailable = true` |
| t3 | Met `IsAvailable = false` | |
| t4 | | Met `IsAvailable = false` |
| t5 | Crée sa location | |
| t6 | | Crée sa location |

Chacun a vérifié la disponibilité avant la modification de l'autre. Le film est loué deux fois.

**Protection : la concurrence optimiste.**

```csharp
[ConcurrencyCheck]
public bool IsAvailable { get; set; } = true;
```

EF Core ajoute l'ancienne valeur dans la condition de mise à jour. SQL relevé dans les journaux :

```sql
UPDATE [Movies] SET [IsAvailable] = @p0
OUTPUT 1
WHERE [Id] = @p1 AND [IsAvailable] = @p2
```

À t4, la ligne contient déjà `false`. Aucune ligne n'est modifiée et EF Core lève `DbUpdateConcurrencyException`.

**Comportement :** `RentalService` intercepte l'exception, ne crée pas de location et renvoie « Ce film vient d'être loué par un autre client. ». Il ne relance pas l'opération, car le film n'est plus disponible.

**Résultat du test.** Deux clients connectés envoient leur demande en même temps pour le même film, 40 fois de suite :

| Version | Une seule location | Deux locations |
|---|---|---|
| Sans `[ConcurrencyCheck]` | 0 | 40 |
| Avec `[ConcurrencyCheck]` | 40 | 0 |

Avec la protection, le perdant a reçu à chaque fois « Ce film vient d'être loué par un autre client. ».

L'ordre est important : le film est réservé **avant** de créer la location. Le perdant est ainsi arrêté avant d'écrire dans la seconde base. Si la création de la location échoue, le film est remis à disposition (compensation).

**`[ConcurrencyCheck]` ou `RowVersion` ?** `RowVersion` détecte toute modification de la ligne. Une simple correction du titre par l'administrateur ferait alors échouer une location valide. La règle à protéger ne porte que sur `IsAvailable`, donc `[ConcurrencyCheck]` sur cette colonne suffit.

## Q11. Lire la location d'un autre client

**Version vulnérable :**

```csharp
public async Task<IActionResult> Details(int id)
{
    var rental = await _rentalService.GetDetailsAsync(id);
    return rental == null ? NotFound() : View(rental);
}
```

Le client A possède la location 1 et le client B la location 2. Si A ouvre `/Rental/Details/2`, il voit la location de B. `[Authorize]` vérifie seulement qu'il est connecté, pas que la location lui appartient. Les identifiants se suivent, ils sont donc faciles à deviner.

**Correction, dans le service :**

```csharp
public async Task<RentalHistoryVm?> GetDetailsAsync(int rentalId, int customerId)
{
    var rentals = await _rentals.FindAsync(r => r.Id == rentalId && r.CustomerId == customerId);
    return (await AddTitlesAsync(rentals)).FirstOrDefault();
}
```

Le `customerId` vient de l'utilisateur connecté, jamais de l'URL. Si la location appartient à un autre, la réponse est `404`, comme si elle n'existait pas. Un `403` confirmerait son existence.

**Nom de la vulnérabilité :** IDOR, *Insecure Direct Object Reference*. Elle fait partie de la catégorie *Broken Access Control* de l'OWASP Top 10. Dans une API, on parle de BOLA, *Broken Object Level Authorization*.

**Trace obtenue.** La location 1 appartient à `client1@example.com` :

```
Version vulnérable
client1  GET  /Rental/Details/1 -> 200
client2  GET  /Rental/Details/1 -> 200   (client2 voit le film « Inception » loué par client1)

Version corrigée
client1  GET  /Rental/Details/1 -> 200
client2  GET  /Rental/Details/1 -> 404
```

## Partie III. Scénario déroulé

| N° | Scénario | Résultat obtenu |
|---|---|---|
| 1 | Anonyme ouvre le catalogue | 3 films affichés, aucun lien « Mes locations » |
| 2 | Anonyme ouvre `/Rental/MesLocations` | `302` vers `/Identity/Account/Login?ReturnUrl=%2FRental%2FMesLocations` |
| 3 | Inscription avec ville | Utilisateur créé avec sa ville, client créé et lié |
| 4 | Client loue un film disponible | « Location enregistrée avec succès. », film indisponible |
| 5 | Même client loue le même film | « Ce film est déjà loué, il n'est pas disponible. », toujours une seule location |
| 6 | Client ouvre `/Genre/Create` | `302` vers `/Identity/Account/AccessDenied` |
| 7 | Admin crée un genre | « Genre créé. » |
| 8 | Admin ouvre la liste des utilisateurs | E-mails et villes affichés |

### 1. Catalogue en anonyme

![Catalogue en anonyme](captures/1-catalogue-anonyme.png)

### 2. Redirection vers la connexion

![Page de connexion](captures/2-redirection-connexion.png)

### 3. Inscription avec ville

![Formulaire d'inscription](captures/3-inscription.png)

Contenu des deux bases après l'inscription de deux clients :

```
AspNetUsers (Email | City | CustomerId)
admin@movierental.tn | Tunis | NULL
client1@example.com  | Tunis | 3
client2@example.com  | Sfax  | 4

rental.Customers (Id | Name)
3 | client1@example.com
4 | client2@example.com
```

### 4. Location d'un film

![Location enregistrée](captures/4-location.png)

### 5. Refus de louer le même film

La page du film était ouverte dans deux onglets avant la première location, car le bouton « Louer » disparaît ensuite.

![Refus de la seconde location](captures/5-refus.png)

### 6. Accès refusé au client

![Accès refusé](captures/6-acces-refuse.png)

### 7. Création d'un genre par l'administrateur

![Genre créé](captures/7-genre-cree.png)

### 8. Liste des utilisateurs

![Liste des utilisateurs](captures/8-utilisateurs.png)

## Ce qui n'a pas marché et comment je l'ai résolu

| Problème | Solution |
|---|---|
| Le repository générique ne peut pas être construit : `DbContext` n'est pas enregistré et il y a plusieurs contextes | Un repository générique par contexte, `CatalogRepository<T>` et `RentalRepository<T>` (Q1) |
| Aucune transaction ne couvre deux bases | Création paresseuse du client (Q8) et compensation si la location échoue (Q10) |
| Le film pouvait être loué deux fois sans protection | `[ConcurrencyCheck]` sur `IsAvailable` (Q10) |
| Le build signalait une vulnérabilité connue (NU1902) dans `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15 | Passage des paquets en 10.0.16 |
| Dans une vue Razor, le `@` des adresses CDN comme `bootstrap@5.3.3` est lu comme du code C# | Écriture `@@` |
| Le menu de l'administrateur passait sur deux lignes | Menu en pleine largeur, sans retour à la ligne |
