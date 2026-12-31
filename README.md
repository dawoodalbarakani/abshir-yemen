# أبشر اليمن | Abshir Yemen

منصة خدمات رقمية خاصة ومستقلة تعمل بنموذج **Hybrid**: خدمات تقدمها المنصة مباشرة، وخدمات عبر شركاء معتمدين عند وجود اتفاقيات وتصاريح، وخدمات توجيهية عند عدم توفر تكامل رقمي.

> **تنبيه قانوني:** أبشر اليمن ليست منصة حكومية ولا تمثل أي جهة حكومية. لا تمنح المنصة صلاحية الوصول إلى قواعد بيانات حكومية أو إصدار وثائق رسمية. لا تُفعّل خدمة حكومية أو تكامل خارجي إلا بعد الحصول على التفويضات والاتفاقيات اللازمة، ويجب إظهار الجهة المقدمة لكل خدمة بوضوح.

## التقنية
- Backend: ASP.NET Core Web API, C#, .NET 10 LTS
- Data: PostgreSQL + Entity Framework Core + Npgsql
- Frontend: Next.js + React + TypeScript, Arabic-first RTL
- Architecture: Modular Monolith
- Tests: xUnit + ASP.NET Core integration testing
- Infrastructure: Docker Compose + GitHub Actions

## Current API surface
- `GET /health` — process health probe.
- `GET /api/v1/platform` — platform metadata.
- `/api/v1/auth/*` — ASP.NET Core Identity bearer API endpoints.
- `GET /api/v1/services` and `GET /api/v1/services/{slug}` — active service catalogue.
- `POST /api/v1/applications` — authenticated application submission with JSON payload validation.
- `GET /api/v1/applications` and `GET /api/v1/applications/{id}` — authenticated, owner-scoped application access.
- `POST /api/v1/applications/{id}/attachments` — private attachment upload (PDF, PNG, JPEG; max 10 MB; signature validation and SHA-256 checksum).
- `GET /api/v1/applications/{id}/attachments` — owner-scoped attachment metadata.
- `GET /api/v1/applications/{id}/attachments/{attachmentId}/content` — owner-scoped private download.
- `POST /api/v1/admin/applications/{id}/attachments/{attachmentId}/review` — PlatformAdmin document review with audit logging.

## Local development

### 1. Database

```bash
cp .env.example .env
# Replace the sample password in .env before starting the database.
docker compose up -d db
```

### 2. API

```bash
# Set this to the same local password used in .env.
export ConnectionStrings__DefaultConnection='Host=localhost;Port=5432;Database=abshir_yemen;Username=abshir_app;Password=YOUR_LOCAL_PASSWORD'
dotnet run --project src/AbshirYemen.Api
```

API base URL: `http://localhost:5000`. Private local attachments are stored under `App_Data/private-attachments` by default; set `FileStorage__RootPath` to a persistent, non-public directory in deployment.

### 3. Web

```bash
cd src/AbshirYemen.Web
cp .env.example .env.local
npm install
npm run dev
```

Web URL: `http://localhost:3000`.

### 4. Tests

```bash
dotnet test AbshirYemen.sln
```

The GitHub Actions workflow also type-checks and builds the Next.js app.

## Module status

Identity and bearer API foundation, service catalogue, authenticated application submission, private attachment upload/download, document review workflow, organization administration, appointment booking, in-app notifications, sandbox payment flow, partner integration records, and audit logging are implemented in the repository. Production object storage, malware scanning, external partner integrations, and real payment processing are not enabled.

EF Core migrations are maintained in source control. Review and apply them through a controlled release process before persistent deployment.

## Security release gates

- Never commit `.env`, credentials, API keys, or production secrets.
- Configure production CORS with explicit origins.
- Add role/permission seeding, email confirmation, recovery, MFA policy, rate limiting, and security review before production launch.
- Keep government integrations and real payment processing disabled until written authorization, provider contracts, credentials, and security review are complete.
- Use synthetic data until lawful processing purposes, notices, and retention schedules are approved.
