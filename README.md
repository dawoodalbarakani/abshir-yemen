# أبشر اليمن | Abshir Yemen

منصة خدمات رقمية خاصة ومستقلة، تعمل بنموذج **Hybrid**: خدمات تقدمها المنصة مباشرة، وخدمات عبر شركاء معتمدين عند وجود اتفاقيات وتصاريح، وخدمات توجيهية عند عدم توفر تكامل رقمي.

> **تنبيه قانوني:** أبشر اليمن ليست منصة حكومية ولا تمثل أي جهة حكومية. لا تمنح هذه المنصة صلاحية الوصول إلى قواعد بيانات حكومية أو إصدار وثائق رسمية. لا تُفعّل خدمة حكومية أو تكامل خارجي إلا بعد الحصول على التفويضات والاتفاقيات اللازمة، ويجب إظهار الجهة المقدمة لكل خدمة بوضوح.

## التقنية المعتمدة

- Backend: ASP.NET Core Web API, C#, .NET 10 LTS
- Data: PostgreSQL + Entity Framework Core + Npgsql
- Frontend (planned): Next.js + React + TypeScript, Arabic-first RTL
- Architecture: Modular Monolith
- Tests: xUnit + ASP.NET Core integration testing
- Local infrastructure: Docker Compose

## Repository layout

```text
src/AbshirYemen.Api/       ASP.NET Core API
  Infrastructure/Persistence/  EF Core database context
tests/AbshirYemen.Api.Tests/   API integration tests
docs/architecture/        Architecture decisions
docker-compose.yml        Local PostgreSQL
```

## Prerequisites

- .NET SDK 10.0.100 or later 10.0 feature band
- Docker Engine / Docker Desktop with Compose

## Run locally

1. Copy `.env.example` to `.env` and replace the sample password with a strong local value.
2. Start PostgreSQL: `docker compose up -d db`
3. Export the API connection string (PowerShell example): `$env:ConnectionStrings__DefaultConnection = 'Host=localhost;Port=5432;Database=abshir_yemen;Username=abshir_app;Password=YOUR_LOCAL_PASSWORD'`.
4. Run the API: `dotnet run --project src/AbshirYemen.Api`
5. Run tests: `dotnet test AbshirYemen.sln`

The API exposes `GET /health`, `GET /api/v1/platform`, and the development OpenAPI document at `/openapi/v1.json`.

## Delivery approach

Implementation is staged. The first increment is the API/database foundation; identity, service catalog, applications, partner operations, and payment adapters will follow only after this foundation is built and verified.

## Security baseline

- Never commit `.env`, credentials, API keys, or production secrets.
- Use environment variables or a managed secret store for deployment configuration.
- Keep government integrations disabled until written authorization and technical contracts exist.
- Use synthetic data in development and test environments.
