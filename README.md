# ASP.NET API Boilerplate

Boilerplate .NET 10 pour démarrer rapidement une API REST avec authentification complète et un système CRUD générique.

---

## Fonctionnalités

### Authentification (`/api/auth`)

| Endpoint | Description |
|----------|-------------|
| `POST /api/auth/register` | Inscription d'un utilisateur |
| `POST /api/auth/login` | Connexion — retourne access token + refresh token |
| `POST /api/auth/refresh-token` | Renouvellement du token (rotation automatique) |
| `POST /api/auth/forgot-password` | Envoi d'un email de réinitialisation |
| `POST /api/auth/reset-password` | Réinitialisation du mot de passe via token |
| `POST /api/auth/logout` | Révocation de tous les refresh tokens |
| `GET /api/auth/me` | Infos de l'utilisateur connecté *(Authorize)* |

**Règles de validation**
- Mot de passe : minimum 8 caractères, une majuscule, un chiffre, un caractère spécial (`@$!%*?&.`)
- Email et username uniques en base de données
- Le message d'erreur sur "mot de passe oublié" ne révèle pas l'existence du compte

**Sécurité des tokens**
- Access token JWT valable **15 minutes**, signé HS256
- Refresh token opaque valable **7 jours**, stocké en base
- **Token rotation** : chaque refresh génère un nouveau refresh token ; l'ancien est marqué `IsUsed` et lié au nouveau via `ReplacedByToken`
- **Détection de réutilisation** : si un token déjà utilisé est présenté, tous les tokens de l'utilisateur sont révoqués
- Réinitialisation du mot de passe révoque tous les refresh tokens actifs

### Gestion des erreurs

Toutes les erreurs retournent un JSON uniforme :

```json
{
  "statusCode": 409,
  "message": "Un compte avec cet email existe déjà.",
  "errors": null
}
```

Les `ValidationException` peuvent retourner un tableau `errors` avec plusieurs messages.

### CRUD Générique

Trois classes génériques prêtes à l'emploi :

- `IGenericRepository<T>` / `GenericRepository<T>` — couche DAL
- `IGenericService<TDto, TCreateDto, TUpdateDto>` / `GenericService<TEntity, TDto, TCreateDto, TUpdateDto>` — couche BLL
- `GenericController<TDto, TCreateDto, TUpdateDto>` — couche API (GET all, GET by id, POST, PUT, DELETE)

---

## Configuration

Renseignez `appsettings.Development.json` avant de lancer :

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=...;Database=...;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "EmailSettings": {
    "Host": "smtp.example.com",
    "Port": 587,
    "Username": "user@example.com",
    "Password": "mot-de-passe-smtp",
    "FromEmail": "no-reply@example.com",
    "FromName": "Mon Application"
  },
  "Jwt": {
    "Key": "votre-clé-secrète-minimum-32-caractères",
    "Issuer": "MonApp",
    "Audience": "MonAppUsers"
  },
  "AppUrl": "https://votrefrontend.com"
}
```

---

## Base de données (DB First)

Le projet suit une approche **DB First** : les tables SQL sont définies dans le projet `DB`, puis les entités et le `DbContext` sont générés via un scaffold EF Core (`dotnet ef dbcontext scaffold`). Le scaffold est déjà effectué pour les tables `Users`, `RefreshTokens` et `ResetPassword`.

---

## Créer un CRUD — exemple Produits

### 1. Ajouter la table SQL (projet `DB`)

```sql
CREATE TABLE Products (
    Id        UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    Name      NVARCHAR(100)   NOT NULL,
    Price     DECIMAL(18, 2)  NOT NULL,
    CreatedAt DATETIME2       NOT NULL DEFAULT GETDATE()
);
```

Lancez ensuite le scaffold EF Core pour générer l'entité `Product` et mettre à jour `APIContext`.

### 2. Créer les DTOs (projet `BLL/Dtos/`)

```csharp
// BLL/Dtos/ProductDtos.cs
namespace BLL.Dtos;

public record ProductDto(Guid Id, string Name, decimal Price, DateTime CreatedAt);
public record CreateProductDto(string Name, decimal Price);
public record UpdateProductDto(string Name, decimal Price);
```

### 3. Enregistrer le service générique (projet `BLL/Extensions/`)

Dans `BllServiceCollectionExtensions.cs`, ajoutez à l'intérieur de `AddBll` :

```csharp
services.AddScoped<IGenericService<ProductDto, CreateProductDto, UpdateProductDto>>(sp =>
    new GenericService<Product, ProductDto, CreateProductDto, UpdateProductDto>(
        sp.GetRequiredService<IGenericRepository<Product>>(),
        p   => new ProductDto(p.Id, p.Name, p.Price, p.CreatedAt),
        dto => new Product { Name = dto.Name, Price = dto.Price },
        (entity, dto) =>
        {
            entity.Name  = dto.Name;
            entity.Price = dto.Price;
        }
    ));
```

> N'oubliez pas d'ajouter les `using` nécessaires (`Domain.Entities`, `BLL.Dtos`, `BLL.Services`, `DAL.Interfaces`).

### 4. Créer le controller (projet `API/Controllers/`)

```csharp
// API/Controllers/ProductsController.cs
using BLL.Dtos;
using BLL.Interfaces;
using Microsoft.AspNetCore.Authorization;

namespace API.Controllers;

[Authorize]
public class ProductsController(IGenericService<ProductDto, CreateProductDto, UpdateProductDto> service)
    : GenericController<ProductDto, CreateProductDto, UpdateProductDto>(service);
```

C'est tout. Les 5 endpoints suivants sont immédiatement disponibles :

| Méthode  | Route                   | Description             |
|----------|-------------------------|-------------------------|
| `GET`    | `/api/products`         | Lister tous les produits |
| `GET`    | `/api/products/{id}`    | Obtenir un produit       |
| `POST`   | `/api/products`         | Créer un produit         |
| `PUT`    | `/api/products/{id}`    | Modifier un produit      |
| `DELETE` | `/api/products/{id}`    | Supprimer un produit     |
