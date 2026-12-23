# Canducci.QueryValidation

[![NuGet](https://img.shields.io/nuget/v/Canducci.QueryValidation.svg)](https://www.nuget.org/packages/Canducci.QueryValidation)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Canducci.QueryValidation.svg)](https://www.nuget.org/packages/Canducci.QueryValidation)
[![Check](https://github.com/fulviocanducci/Canducci.QueryValidation/actions/workflows/check.yml/badge.svg)](https://github.com/fulviocanducci/Canducci.QueryValidation/actions/workflows/check.yml)

Check whether a property value already exists in an Entity Framework Core query. Use the same API for both create and update scenarios, synchronously or asynchronously. The package also provides database-side update operations: increment, decrement, toggle Boolean values and multiply numeric values.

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

## Toggle Boolean properties

Use `ToggleBy` or `ToggleByAsync` to invert a non-nullable Boolean property directly in the database:

```csharp
int affected = await dbContext.Products
    .Where(x => x.Id == productId)
    .ToggleByAsync(x => x.IsActive);
```

You can also pass a predicate directly:

```csharp
int affected = dbContext.Products
    .ToggleBy(x => x.IsActive, x => x.CategoryId == categoryId);
```

Both synchronous and asynchronous predicate overloads are available. The asynchronous methods accept an optional `CancellationToken`. Only properties of type `bool` are accepted; nullable Boolean properties are intentionally excluded because SQL's `NOT` operator returns `NULL` when applied to `NULL`.

## Multiply numeric properties

Use `MultiplyBy` or `MultiplyByAsync` to multiply a numeric property by a factor in the database:

```csharp
int affected = await dbContext.Products
    .Where(x => x.Id == productId)
    .MultiplyByAsync(x => x.Stock, 2);
```

A predicate can be passed directly as well:

```csharp
int affected = dbContext.Products
    .MultiplyBy(x => x.Price, 1.10m, x => x.CategoryId == categoryId);
```

The supported numeric CLR types are `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `decimal`, `float` and `double`. Nullable numeric properties are supported when a non-null factor is provided. `ulong` is excluded because it has no consistent arithmetic translation across all supported relational providers. Synchronous and asynchronous predicate overloads are available, and async methods accept an optional `CancellationToken`.

A factor of zero sets the selected values to zero; a negative factor is also valid when supported by the property type and database mapping.

### How it works

These methods use Entity Framework Core's `ExecuteUpdate` API to generate a single SQL `UPDATE` statement. Arithmetic and Boolean inversion are expressed in the update expression and evaluated by the database against the current column value:

```sql
UPDATE "Products" AS p
SET "Stock" = p."Stock" + 1
WHERE p."Id" = 1;
```

The SQL syntax varies by database provider. For example, SQL Server uses its own `UPDATE ... FROM` form, while PostgreSQL, MySQL and SQLite use their respective update syntax.

Because the database performs the calculation as part of the update, the application does not need to load the entity, calculate a new value in memory and send that value back. This avoids the read-modify-write pattern in application code.

The methods return the number of rows affected. Increment, decrement and multiplication accept numeric properties and non-null values; toggle accepts non-nullable Boolean properties. Async overloads also accept a `CancellationToken`. The generated SQL is provider-specific, as handled by each EF Core relational provider; these APIs do not load entities or perform calculations in application memory. A provider must support EF Core's `ExecuteUpdate` operation and translation of the requested operator.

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
