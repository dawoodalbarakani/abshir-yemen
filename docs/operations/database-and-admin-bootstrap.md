# Database Migrations and Initial Administrator

## Generate and review the initial EF Core migration

The repository intentionally does not run schema changes automatically at application startup. The API project includes an EF Core design-time factory, so `dotnet ef` can build the model without opening a PostgreSQL connection. Set `ConnectionStrings__DefaultConnection` to the target database only when applying the migration.

Install the .NET 10 SDK and EF Core CLI:

```bash
dotnet tool install --global dotnet-ef --version 10.0.16
```

Generate the migration and an idempotent SQL deployment script:

```bash
dotnet ef migrations add InitialCreate \
  --project src/AbshirYemen.Api \
  --startup-project src/AbshirYemen.Api \
  --output-dir Infrastructure/Persistence/Migrations \
  --configuration Release

dotnet ef migrations script --idempotent \
  --project src/AbshirYemen.Api \
  --startup-project src/AbshirYemen.Api \
  --configuration Release \
  --output artifacts/initial-create.sql
```

Review all generated migration operations and the SQL script before applying them to any shared environment. The pull-request CI workflow generates a review artifact containing the migration source and idempotent SQL script; it does not apply the migration. On direct pushes to the protected implementation branch `feature/core-modules`, a separate CI job commits the generated initial migration files to that branch if they do not already exist. Production database changes are never applied by CI.

Apply the reviewed migration only when a valid database connection string is configured:

```bash
dotnet ef database update \
  --project src/AbshirYemen.Api \
  --startup-project src/AbshirYemen.Api \
  --configuration Release
```

Production deployment should apply reviewed migrations as a controlled release step, not from every API replica at startup.

## Create platform roles

After applying the migration and registering the intended administrator account through the Identity API, use a database administrator session to insert the platform roles:

```sql
INSERT INTO "AspNetRoles" ("Id", "Name", "NormalizedName", "ConcurrencyStamp")
VALUES
  (gen_random_uuid(), 'PlatformAdmin', 'PLATFORMADMIN', gen_random_uuid()::text),
  (gen_random_uuid(), 'ServiceOfficer', 'SERVICEOFFICER', gen_random_uuid()::text)
ON CONFLICT ("NormalizedName") DO NOTHING;
```

Assign `PlatformAdmin` only to a verified, authorized operator. Replace the email below with the intended account email and execute it only in a controlled admin database session:

```sql
INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
SELECT u."Id", r."Id"
FROM "AspNetUsers" u
JOIN "AspNetRoles" r ON r."NormalizedName" = 'PLATFORMADMIN'
WHERE u."NormalizedEmail" = upper('REPLACE_WITH_ADMIN_EMAIL')
ON CONFLICT DO NOTHING;
```

Do not put real administrator credentials, user data, or connection strings in source control. Consider a reviewed administrative provisioning tool and MFA before production.

## Current operational boundaries

- Partner records are created disabled and without authorization by default.
- Payment initiation uses the sandbox adapter only; no real payment provider is connected.
- Government or partner integrations must not be enabled without documented authorization and a security review.
