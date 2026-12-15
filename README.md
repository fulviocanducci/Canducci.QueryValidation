# Canducci.QueryValidation

Validate whether a property value is unique in an Entity Framework Core query.

The package provides synchronous and asynchronous `IsUnique` methods. During updates, you can exclude the current entity by its ID.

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

Check whether an email is not already used:

```csharp
bool isUnique = dbContext.Users.IsUnique(x => x.Email, email);
```

Asynchronously:

```csharp
bool isUnique = await dbContext.Users.IsUniqueAsync(x => x.Email, email);
```

### Update

When updating an entity, pass its key property and current ID. The current entity is excluded from the uniqueness check:

```csharp
bool isUnique = dbContext.Users.IsUnique(x => x.Email, email, x => x.Id, userId);
```

Asynchronously:

```csharp
bool isUnique = await dbContext.Users.IsUniqueAsync(x => x.Email, email, x => x.Id, userId);
```

## Important

These methods query the data source to check whether another entity has the same value. They do not create or enforce a unique constraint in the database.

For data integrity, configure a unique index or constraint in the database as well. This is important because concurrent requests can pass an application-level check before either request saves its changes.

## License

See the repository for license information.
