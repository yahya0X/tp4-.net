# TP4 : réponses aux questions Q1 à Q11

Les résultats décrits ici sont les comportements attendus d'après le code et la documentation d'ASP.NET Core et d'EF Core. Les emplacements « À compléter » attendent les captures et les traces de l'exécution.

## Q1. Pourquoi une InvalidOperationException à la résolution du repository ?

Avec l'enregistrement de l'énoncé :

```csharp
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
```

le conteneur doit construire `GenericRepository<Genre>`, dont le constructeur demande un `DbContext` :

```csharp
public GenericRepository(DbContext context)
```

Or `AddDbContext<CatalogDbContext>()` enregistre le type `CatalogDbContext`, pas sa classe de base `DbContext`. Le conteneur cherche le type exact demandé et ne remonte pas l'héritage. Il échoue donc avec un message de ce type :

```
Unable to resolve service for type 'Microsoft.EntityFrameworkCore.DbContext'
while attempting to activate 'MovieRental.Repositories.GenericRepository`1[MovieRental.Models.Genre]'.
```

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

Forme attendue du SQL (les alias et les noms de paramètres peuvent varier) :

```sql
SELECT [m0].[Id], [m0].[GenreId], [m0].[ImageUrl], [m0].[IsAvailable], [m0].[Name], [g].[Id], [g].[Name]
FROM (
    SELECT [m].[Id], [m].[GenreId], [m].[ImageUrl], [m].[IsAvailable], [m].[Name]
    FROM [Movies] AS [m]
    WHERE [m].[GenreId] = @genreId AND [m].[IsAvailable] = CAST(1 AS bit)
    ORDER BY [m].[Name], [m].[Id]
    OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY
) AS [m0]
INNER JOIN [Genres] AS [g] ON [m0].[GenreId] = [g].[Id]
ORDER BY [m0].[Name], [m0].[Id]
```

`Skip` devient `OFFSET ... ROWS` et `Take` devient `FETCH NEXT ... ROWS ONLY`.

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

> À compléter : coller ici les deux SQL affichés par `/Stats`.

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

**En production**, cette validation est désactivée par défaut. L'application démarre, ce qui est plus dangereux.

**Captive dependency.** Un service à longue durée de vie retient un service à durée plus courte. Le singleton vit pendant toute l'application et garde le `MovieRepository` reçu à sa création, donc aussi son `CatalogDbContext`. Ce contexte, prévu pour une seule requête HTTP, n'est jamais libéré. Conséquences :

- `DbContext` n'est pas thread-safe : deux requêtes simultanées peuvent lever « A second operation was started on this context instance before a previous operation completed ».
- Les entités suivies s'accumulent en mémoire et peuvent être périmées.
- Une erreur de sauvegarde laisse le contexte dans un mauvais état pour tous les utilisateurs suivants.

**Correction :** un service qui dépend d'un `DbContext` s'enregistre en `Scoped`.

> À compléter : trace de l'erreur après avoir remplacé `AddScoped` par `AddSingleton`.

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

> À compléter : capture des tables `AspNet*` et de la colonne `City` de `AspNetUsers`.

## Q7. Que se passe-t-il si on inverse UseAuthentication et UseAuthorization ?

- `UseAuthentication` lit le cookie et remplit `HttpContext.User`.
- `UseAuthorization` vérifie si `HttpContext.User` a le droit d'accéder à l'action.

Si l'autorisation passe en premier, `HttpContext.User` est encore anonyme. Comportement attendu :

- Un utilisateur connecté qui ouvre `/Rental/MesLocations` est renvoyé vers la page de connexion. Il se reconnecte avec succès, puis il est renvoyé à nouveau vers la connexion.
- L'administrateur ne peut plus ouvrir `/Genre/Create`.
- Les pages publiques marchent toujours et le menu affiche même l'utilisateur comme connecté, car l'authentification s'exécute avant la vue. Le problème est donc trompeur.

Il n'y a ni erreur de compilation ni exception.

> À compléter : trace observée après l'inversion.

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

> À compléter : codes relevés dans l'onglet Réseau du navigateur.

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

EF Core ajoute l'ancienne valeur dans la condition de mise à jour :

```sql
UPDATE [Movies] SET [IsAvailable] = @p0
WHERE [Id] = @p1 AND [IsAvailable] = @p2
```

À t4, la ligne contient déjà `false`. Aucune ligne n'est modifiée et EF Core lève `DbUpdateConcurrencyException`.

**Comportement :** `RentalService` intercepte l'exception, ne crée pas de location et renvoie « Ce film vient d'être loué par un autre client. ». Il ne relance pas l'opération, car le film n'est plus disponible.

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

> À compléter : trace de `/Rental/Details/{id}` avec la location d'un autre client.

## Partie III. Scénario à dérouler

| N° | Scénario | Résultat attendu | Capture |
|---|---|---|---|
| 1 | Anonyme ouvre `/Movie` | Liste affichée, pas de lien « Mes locations » | À compléter |
| 2 | Anonyme ouvre `/Rental/MesLocations` | Redirection vers la connexion | À compléter |
| 3 | Inscription avec ville | Utilisateur et client créés | À compléter |
| 4 | Client loue un film disponible | Location créée, film indisponible | À compléter |
| 5 | Même client loue le même film | « Ce film est déjà loué, il n'est pas disponible. » | À compléter |
| 6 | Client ouvre `/Genre/Create` | Page « Accès refusé » | À compléter |
| 7 | Admin crée un genre | « Genre créé. » | À compléter |
| 8 | Admin ouvre `/UserManagement` | E-mails et villes affichés | À compléter |

Pour le scénario 5, ouvrir la page du film dans deux onglets **avant** de louer, louer dans le premier, puis cliquer sur « Louer » dans le second. Le bouton disparaît dès que le film est loué.

## Ce qui n'a pas marché et comment je l'ai résolu

> À compléter après l'exécution, avec les problèmes réellement rencontrés.
