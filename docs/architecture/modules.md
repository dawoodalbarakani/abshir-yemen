# Module Boundaries and Delivery Status

## Current foundation

- **Identity:** ASP.NET Core Identity user model and bearer-token API endpoints. Production hardening (email confirmation, recovery, MFA, throttling, operational token policy) remains required.
- **Services:** public read-only active catalogue; delivery type distinguishes platform, partner, and guidance-only services.
- **Applications:** authenticated submission, JSON payload validation, owner-scoped reads, status enum and explicit lifecycle transition policy, event history and audit record on submission.
- **Organizations:** organization and membership persistence model; organization administration endpoints and tenant-scoped authorization are pending.
- **Appointments:** persistence model; booking and availability workflows are pending.
- **Notifications:** in-app notification persistence model; dispatch providers and user inbox endpoints are pending.
- **Payments:** payment persistence model and sandbox gateway interface only; no real money movement.
- **Partner Integrations:** explicit partner integration record with authorization flags; no live government or partner API calls.
- **Audit:** append-oriented audit record model for sensitive operations; broader coverage and retention controls are pending.

## Application lifecycle

Draft → Submitted → UnderReview → AwaitingUser / InProgress → Completed, with rejection and cancellation paths. Terminal states cannot be reopened through the current transition policy. Every future state mutation must verify actor permissions and append an application event in the same database transaction.

## Next delivery increments

1. Generate and test EF Core migrations; add PostgreSQL integration test environment.
2. Add role and permission seeding, admin-only service management, organization membership authorization, and tenant isolation tests.
3. Add authorized application review and state-transition endpoints with transactional event/audit writes.
4. Add appointment availability/booking, notifications inbox and delivery adapters.
5. Add payment sandbox workflow, partner adapter contracts, idempotency, retry, and observability.
6. Build Next.js Arabic RTL frontend, end-to-end tests, accessibility and performance checks.
