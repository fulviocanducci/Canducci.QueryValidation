# Canducci.QueryValidation

[![NuGet](https://img.shields.io/nuget/v/Canducci.QueryValidation.svg)](https://www.nuget.org/packages/Canducci.QueryValidation)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Canducci.QueryValidation.svg)](https://www.nuget.org/packages/Canducci.QueryValidation)
[![Check](https://github.com/fulviocanducci/Canducci.QueryValidation/actions/workflows/check.yml/badge.svg)](https://github.com/fulviocanducci/Canducci.QueryValidation/actions/workflows/check.yml)

Check whether a property value already exists in an Entity Framework Core query. Use the same API for both create and update scenarios, synchronously or asynchronously. The package also provides atomic increment and decrement operations for numeric properties.

## Installation

```bash
dotnet add package Canducci.QueryValidation
```

## Usage

Import the extension namespace:

```csharp
using Canducci.QueryValidation.Extensions;
```

### Create

Check whether an email is available:

```csharp
bool isUnique = dbContext.Users.IsUnique(x => x.Email, email);
```

Asynchronously:

```csharp
bool isUnique = await dbContext.Users.IsUniqueAsync(x => x.Email, email);
```

### Update

When updating an entity, pass the property that identifies the current entity and its ID. The current entity is excluded from the check:

```csharp
bool isUnique = dbContext.Users.IsUnique(x => x.Email, email, x => x.Id, userId);
```

Asynchronously:

```csharp
bool isUnique = await dbContext.Users.IsUniqueAsync(x => x.Email, email, x => x.Id, userId);
```

If the ID is `null` or its default value (such as `0` for an integer key), the check behaves like a create operation and does not exclude a record.

## Increment and decrement

Use `IncrementBy`, `IncrementByAsync`, `DecrementBy` or `DecrementByAsync` to change a numeric property directly in the database.

Increment a property by one (the default):

```csharp
int affected = dbContext.Products
    .Where(x => x.Id == productId)
    .IncrementBy(x => x.Stock);
```

Decrement a property by one (the default), asynchronously:

```csharp
int affected = await dbContext.Products
    .Where(x => x.Id == productId)
    .DecrementByAsync(x => x.Stock);
```

You can still specify the amount explicitly when needed:

```csharp
int increased = dbContext.Products
    .Where(x => x.Id == productId)
    .IncrementBy(x => x.Stock, 10);

int decreased = dbContext.Products
    .Where(x => x.Id == productId)
    .DecrementBy(x => x.Stock, 5);
```

The async overloads also support an optional `CancellationToken`:

```csharp
int affected = await dbContext.Products
    .Where(x => x.Id == productId)
    .IncrementByAsync(x => x.Stock, cancellationToken);
```

You can also pass a predicate directly, without calling `Where` first:

```csharp
int affected = await dbContext.Products
    .IncrementByAsync(x => x.Stock, 5, x => x.CategoryId == categoryId);
```

The same predicate overloads are available for decrement operations and for synchronous execution.

### How it works

These methods use Entity Framework Core's `ExecuteUpdate` API to generate a single SQL `UPDATE` statement. The arithmetic operation is performed by the database against the current column value:

```sql
UPDATE "Products" AS p
SET "Stock" = p."Stock" + 1
WHERE p."Id" = 1;
```

The SQL syntax varies by database provider. For example, SQL Server uses its own `UPDATE ... FROM` form, while PostgreSQL, MySQL and SQLite use their respective update syntax.

Because the database performs the calculation as part of the update, the application does not need to load the entity, calculate a new value in memory and send that value back. This avoids the read-modify-write pattern in application code.

The methods return the number of rows affected. They accept numeric properties and a non-null increment or decrement value. Async overloads also accept a `CancellationToken`.

**Note:** `ExecuteUpdate` executes immediately and bypasses the EF Core change tracker. Any already-tracked entity instances are not automatically updated; reload them if you need their in-memory values to reflect the database.

## ASP.NET Core MVC - Remote validation

The package works well with the MVC `[Remote]` attribute. Include the entity ID in `AdditionalFields` so the endpoint can distinguish create and update requests.

Model:

```csharp
[Required]
[EmailAddress]
[Remote(
    action: "VerifyEmail",
    controller: "Users",
    AdditionalFields = nameof(Id),
    HttpMethod = "POST",
    ErrorMessage = "This email is already in use.")]
public string Email { get; set; } = string.Empty;

public int? Id { get; set; }
```

Controller:

```csharp
[HttpPost]
public async Task<IActionResult> VerifyEmail(string email, int? id)
{
    bool isUnique = await dbContext.Users
        .IsUniqueAsync(x => x.Email, email, x => x.Id, id);

    return Json(isUnique);
}
```

The remote validator expects `true` when the value is valid and `false` when it is already in use.

## Important

The `IsUnique` methods execute a query to check whether another entity has the same value. They do not create or enforce a unique constraint in the database.

For data integrity, configure a unique index or constraint in the database as well. Concurrent requests can pass an application-level check before either request saves its changes.

## License

See the repository for license information.
