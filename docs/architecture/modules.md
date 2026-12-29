# Module Boundaries and Delivery Status

## Identity and access

ASP.NET Core Identity user model, registration/login/refresh API endpoints, bearer-token authentication, password complexity, lockout policy, and an identity endpoint rate limit are configured. Platform roles are `PlatformAdmin` and `ServiceOfficer`; initial role creation and assignment are documented in `docs/operations/database-and-admin-bootstrap.md`. Email confirmation, account recovery UI, MFA, and production token policy remain release gates.

## Services

Active public service catalogue reads, service details, and requirements metadata reads are implemented. Admin-only service creation is available to `PlatformAdmin`. Service delivery type distinguishes platform, partner, and guidance-only services. Binary upload and storage adapters are not enabled yet.

## Applications

Authenticated submission, JSON payload validation, owner-scoped reads, status enum and explicit lifecycle transition policy, event history, and audit records are implemented. Admin/service-officer status transitions append an event and audit record in a database transaction. Attachment metadata is modeled; a secure object-storage adapter and upload/download authorization remain pending.

## Organizations

Organization and membership persistence models and an authenticated current-user organization list are implemented. Organization creation, invitation, membership administration, and deeper tenant isolation remain pending.

## Appointments

Appointment requests are user-scoped and validated for future dates. Availability/capacity slot records are modeled; slot publishing, atomic reservation, cancellation, and rescheduling workflows remain pending.

## Notifications

In-app notification listing and read marking are implemented. Delivery-attempt records are modeled; event-driven dispatch, email/SMS providers, retries, and templates remain pending.

## Payments

A sandbox-only initiation endpoint, payment record, provider reference, and payment-event model are available. No real money movement or live provider integration is enabled. Idempotency, reconciliation, refund workflow, and provider webhooks remain pending.

## Partner integrations

Partner records can be created only in a disabled and unauthorized state. No partner or government API calls are made. Contract verification, secrets management, signed callbacks, retries, and explicit authorization review are required before enabling any adapter.

## Audit and reporting

Sensitive application, appointment, payment, service, and partner actions write audit records. Admin audit reads are limited to the latest 200 entries. Reporting, export, retention, tamper-evidence, and broader event coverage remain pending.

## Delivery sequence

1. Generate and test EF Core migrations; run PostgreSQL integration tests.
2. Add service category/requirement management, organization administration, and role/tenant isolation tests.
3. Add attachment object storage, validation, malware scanning and signed download URLs.
4. Add appointment slot reservation and cancellation with concurrency control.
5. Add notification dispatch/retry and payment idempotency/reconciliation.
6. Add Next.js end-to-end tests, accessibility checks, observability, backup/restore, and deployment automation.
