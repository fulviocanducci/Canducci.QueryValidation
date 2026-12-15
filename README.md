# Canducci.QueryValidation

[![NuGet](https://img.shields.io/nuget/v/Canducci.QueryValidation.svg)](https://www.nuget.org/packages/Canducci.QueryValidation)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Canducci.QueryValidation.svg)](https://www.nuget.org/packages/Canducci.QueryValidation)
[![Check](https://github.com/fulviocanducci/Canducci.QueryValidation/actions/workflows/check.yml/badge.svg)](https://github.com/fulviocanducci/Canducci.QueryValidation/actions/workflows/check.yml)

Check whether a property value already exists in an Entity Framework Core query. Use the same API for both create and update scenarios, synchronously or asynchronously.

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

These methods execute a query to check whether another entity has the same value. They do not create or enforce a unique constraint in the database.

For data integrity, configure a unique index or constraint in the database as well. Concurrent requests can pass an application-level check before either request saves its changes.

## License

See the repository for license information.
