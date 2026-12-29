# Architecture Overview

## Decision

Start with a **Modular Monolith**. Keep business capabilities separated by module and dependency boundaries while deploying one API application for the MVP. Do not introduce microservices until scale, team boundaries, or independent deployment needs justify the operational cost.

## Backend

ASP.NET Core Web API on .NET 10 LTS, C#, Entity Framework Core, and PostgreSQL via Npgsql. API routes are versioned under `/api/v1`. OpenAPI is exposed in Development only in this foundation.

## Planned modules

- Identity and Access
- User Profiles
- Organizations and Memberships
- Service Catalog
- Applications and Attachments
- Appointments
- Payments (sandbox adapters only initially)
- Notifications
- Partner Integrations
- Audit and Reporting

## Integration boundary

Use explicit interfaces and adapters for partner systems. A service must be classified as platform-delivered, partner-delivered, or guidance-only. Government APIs and payment providers remain unavailable until contracts, credentials, security review, and authorization are in place.

## Data and tenant isolation

PostgreSQL is the primary relational store. Partner-facing records must be scoped by organization/tenant and enforced server-side. Audit sensitive reads and writes. Do not trust tenant identifiers supplied by clients without authorization checks.

## Initial runtime endpoints

- `GET /health` — process health probe.
- `GET /api/v1/platform` — platform metadata.
- `/openapi/v1.json` — development-only OpenAPI document.
