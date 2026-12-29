# Database Migrations and Initial Administrator

## Generate the initial EF Core migration

The repository intentionally does not run schema changes automatically at application startup. After installing the .NET 10 SDK and configuring `ConnectionStrings__DefaultConnection`, run:

```bash
dotnet tool install --global dotnet-ef --version 10.0.0
dotnet ef migrations add InitialCreate --project src/AbshirYemen.Api --startup-project src/AbshirYemen.Api --output-dir Infrastructure/Persistence/Migrations
dotnet ef database update --project src/AbshirYemen.Api --startup-project src/AbshirYemen.Api
```

Review the generated migration before applying it to any shared environment. Commit the migration files. Production deployment should apply reviewed migrations as a release step, not from every API replica at startup.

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
