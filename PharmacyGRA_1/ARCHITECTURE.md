# Backend architecture

The backend follows a pragmatic Clean Architecture layout:

```text
API (Controllers, middleware, composition root)
  -> Application (use-case contracts, DTOs, validation, application errors)
       -> Domain (entities, constants, repository contracts)
  -> Infrastructure (EF Core, Identity, external APIs, service implementations)
       -> Application + Domain
```

The repository pins the stable .NET SDK in `global.json` so local, CI, and deployment builds do not silently select a preview SDK.

## Dependency rules

1. `Domain` must not reference `Application`, `Infrastructure`, EF Core, controllers, or HTTP concerns.
2. `Application` may reference `Domain`, but must not reference `Infrastructure`, EF Core, controllers, `HttpContext`, or transport-specific types such as `IFormFile`.
3. `Infrastructure` implements interfaces owned by `Application` or `Domain` and owns persistence/external integration details.
4. Controllers must remain thin: authorize, read route/claim data, invoke one application contract, and return the result.
5. Business statuses and invariants must use named domain constants instead of repeated string literals.
6. Expected application failures use explicit exceptions and are translated once by `ApiExceptionHandler`.

## Current state

- Project reference direction is correct: `Application -> Domain`, `Infrastructure -> Application + Domain`, and `API -> Application + Infrastructure`.
- `Application` currently has no imports from Infrastructure, EF Core, MVC, `HttpContext`, or `IFormFile`.
- The urgent medicine request feature is the reference implementation: its API controller depends on `IUrgentMedicineRequestService`; EF Core and routing are contained in Infrastructure; request/response contracts live in Application; statuses live in Domain.

## Known architectural debt

### Identity coupling in Domain

`AppUser` inherits from ASP.NET Core Identity's `IdentityUser<Guid>`, so Domain currently references `Microsoft.AspNetCore.App`. This is the main remaining inward dependency leak. Removing it safely requires a planned identity/data migration (separate persistence identity model and domain user model); it must not be changed as a small refactor because it affects authentication, foreign keys, migrations, and existing data.

### Controllers still using `PharmacyDbContext`

The following controllers should be migrated incrementally to Application-owned contracts:

- `AdminAccountsController`
- `AdminAuditLogsController`
- `DonationImagesController`
- `HomeStatisticsController`
- `HomeTickerController`

`HealthController` may query infrastructure health directly, but its database probe can also be hidden behind a health-check registration.

### Large Infrastructure services

Large services such as supply-chain, medicine import, chat, pharmacy management, and user features should be split by use case rather than by technical helper. Do this feature-by-feature with tests; avoid a single large rewrite.

## Review checklist for new features

- Does the controller inject an Application/Domain interface rather than `PharmacyDbContext`?
- Are transport DTOs outside Domain?
- Is EF Core code confined to Infrastructure?
- Are external API clients behind interfaces?
- Are authorization and validation performed once, consistently?
- Are 400, 401, 403, 404, and 409 failures semantically distinct?
- Is there a test for the main success path and at least one authorization/conflict path?
