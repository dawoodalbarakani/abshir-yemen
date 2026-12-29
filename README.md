# أبشر اليمن | Abshir Yemen

منصة خدمات رقمية خاصة ومستقلة تعمل بنموذج **Hybrid**: خدمات تقدمها المنصة مباشرة، وخدمات عبر شركاء معتمدين عند وجود اتفاقيات وتصاريح، وخدمات توجيهية عند عدم توفر تكامل رقمي.

> **تنبيه قانوني:** أبشر اليمن ليست منصة حكومية ولا تمثل أي جهة حكومية. لا تمنح المنصة صلاحية الوصول إلى قواعد بيانات حكومية أو إصدار وثائق رسمية. لا تُفعّل خدمة حكومية أو تكامل خارجي إلا بعد الحصول على التفويضات والاتفاقيات اللازمة، ويجب إظهار الجهة المقدمة لكل خدمة بوضوح.

## التقنية
- Backend: ASP.NET Core Web API, C#, .NET 10 LTS
- Data: PostgreSQL + Entity Framework Core + Npgsql
- Frontend: Next.js + React + TypeScript (planned; Arabic-first RTL)
- Architecture: Modular Monolith
- Tests: xUnit + ASP.NET Core integration testing
- Infrastructure: Docker Compose + GitHub Actions

## Implemented API surface
- `GET /health` — process health probe.
- `GET /api/v1/platform` — platform metadata.
- `/api/v1/auth/*` — ASP.NET Core Identity API endpoints (register, login, refresh, profile and related identity operations).
- `GET /api/v1/services` and `GET /api/v1/services/{slug}` — active service catalogue.
- `POST /api/v1/applications` — authenticated application submission with JSON payload validation.
- `GET /api/v1/applications` and `GET /api/v1/applications/{id}` — authenticated, owner-scoped application access.
- `/openapi/v1.json` — development-only OpenAPI document.

## Modules in the current foundation
Identity, Services, Organizations, Applications, Appointments, Notifications, Payments (sandbox contract only), Partner Integrations (authorization-gated boundary), and Audit.

## Local setup
1. Copy `.env.example` to `.env` and replace the sample password with a strong local value.
2. Start PostgreSQL: `docker compose up -d db`.
3. Set `ConnectionStrings__DefaultConnection` in the API process environment using the credentials in your local `.env` file.
4. Run: `dotnet run --project src/AbshirYemen.Api`.
5. Test: `dotnet test AbshirYemen.sln`.

Database schema migrations have not yet been generated. Before a first persistent deployment, generate and review an EF Core migration, then apply it through a controlled deployment process.

## Security and release gates
- Never commit `.env`, credentials, API keys, or production secrets.
- Use a managed secret store for deployments.
- Configure production CORS with explicit origins.
- Apply database migrations as a controlled release step.
- Add rate limiting, email confirmation, account recovery, MFA policy, and security review before production launch.
- Keep government integrations and real payment processing disabled until written authorization, provider contracts, credentials, and security review are complete.
- Use synthetic data until lawful processing purposes, notices, and retention schedules are approved.
