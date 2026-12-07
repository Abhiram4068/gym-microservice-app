# GEMINI.md — Gym Membership Automation Platform (GymFlow)

> **Purpose:** This file is the engineering constitution and working plan for the **Gym Membership Automation Platform (GMAP / GymFlow)**. Every contributor and AI assistant working in this repository must follow the architecture, code quality, reusability, security, and delivery standards defined here, aligned with [`docs/Gym_Membership_Automation_Platform_SRS.md`](docs/Gym_Membership_Automation_Platform_SRS.md) and the intentional architecture decisions documented in §7.

---

## 1. Project Overview & Target Architecture

GMAP is a **multi-tenant, event-driven SaaS platform** (free for gym owners; only member-to-gym membership payments are billed) that automates gym operations: tenant onboarding, staff access control, member registration, membership lifecycle, online Razorpay Payment Link invoicing & webhooks, automated email/SMS notifications, and owner operational reporting.

> **Core Product Rule (No Member Login / No Cash in MVP):**
> - **Only staff & platform admins authenticate**: `SuperAdmin`, `GymOwner`, and `Receptionist`. **Gym members do NOT have login accounts or a member portal.**
> - **Member touchpoints are notification-driven**: Members receive automated Email/SMS notifications on registration (welcome + initial payment link), renewal/upcoming expiry (renewal payment link), and verified payment (receipt).
> - **Online Razorpay Payment Links only**: Physical cash/offline payment recording is excluded from the MVP.

### Technology Stack (Standardized Baseline)
| Layer | Standardized Platform Choice | Current Repo Reality |
| :--- | :--- | :--- |
| **Backend Runtime** | .NET 10 / ASP.NET Core (C# 14) | .NET 10 (`net10.0`) |
| **ORM & Database** | EF Core 10 + **SQL Server** (Database-per-Service) | SQL Server in `Identity`, `Members`, `Billing`, `Notifications` *(intentional deviation from SRS PostgreSQL — see §7)* |
| **API Gateway** | YARP (`/api/{resource}` routes) | `GymPlatform.Gateway` (`Yarp.ReverseProxy` 2.3.0) routing `/api/auth`, `/api/user`, `/api/members`, `/api/billing` |
| **Messaging & Outbox** | RabbitMQ + MassTransit + SQL Server EF Core Outbox | `GymPlatform.Messaging` wired in `Identity`, `Members`, `Billing`, `Notifications` |
| **Frontend** | React 19 + Vite 8 + Tailwind CSS (**JSX + ESLint**) | React 19 + Vite 8 + Tailwind CSS (`frontend/`, JSX) |
| **Auth & Validation** | JWT Bearer + `PasswordHasher` + Refresh Token rotation + FluentValidation | Implemented in `Identity` (`SuperAdmin`, `GymOwner`, `Receptionist` only) |
| **Observability** | Serilog + OpenTelemetry + Correlation IDs + Health Checks | Standard `ILogger` + Gateway `X-Correlation-ID` |
| **Payments** | Razorpay Payment Links + raw-body HMAC Webhooks (test mode) | `MembershipPlan` CRUD + `MembershipPlanSyncedV1` done; Invoices/Payment Links/Webhooks pending Stage 2 |
| **Notifications** | **SMTP Email + Twilio SMS** (`IEmailSender` / `ISmsSender`) | Implemented in `Notifications` (`SmtpEmailSender`, `TwilioSmsSender`); WhatsApp Cloud API dropped from MVP |

### Service Boundaries (Database-per-Service)
1. **`GymPlatform.Gateway`** — YARP reverse proxy (`http://localhost:5037`). Routes external HTTP/HTTPS traffic (`/api/auth/*`, `/api/user/*`, `/api/members/*`, and upcoming `/api/billing/*`, `/api/webhooks/*`, `/api/reports/*`), forwards `X-Correlation-ID`, applies rate limits/CORS. **Zero** business logic, **zero** database access, **never** consumes RabbitMQ events.
2. **`Identity`** — Authentication, JWT + refresh token rotation, `ChangePassword` for staff, SuperAdmin tenant approval/rejection (publishes `GymContactSyncedV1`), GymOwner & `Receptionist` management, and gym profile/timezone settings. **No member login accounts** (see §3 for cleanup of legacy member-login scaffolding).
3. **`Members`** — `Member` profile records, `Membership` time-bounded entitlements (strictly separate from `Member`), renewal without overwriting history, expiry scanning (`MembershipExpiringSoonV1`, `MembershipExpiredV1`), and membership activation upon verified payment (`PaymentCapturedV1`).
4. **`Billing`** — Membership plans/pricing catalogue (`MembershipPlan`), `Invoice` & `InvoiceLine` (preserving plan/price snapshots), `Payment`, `WebhookReceipt`, local `BillingMember` read model (synced via `MemberRegisteredV1`), Razorpay Payment Link creation (`PaymentLinkCreatedV1`), raw-body HMAC webhook signature verification, and publishing `PaymentCapturedV1`.
5. **`Notifications`** — Event-driven outbound messaging via `IEmailSender` (SMTP) and `ISmsSender` (Twilio), `GymContact` read model (`GymContactSyncedConsumer`), `Notification` & `NotificationAttempt` persistence with business-key deduplication. Delivers owner registration alerts, member welcome messages, registration & renewal Razorpay Payment Links, payment receipts, expiry reminders, and daily owner reports.
6. **`Reporting`** — CQRS read-model projections (`MemberCountByStatus`, `DailyTenantSummary`, revenue totals) populated solely by consuming integration events. Never queries other services' databases.
7. **`BuildingBlocks/`**:
   - `GymPlatform.Common` — Shared cross-cutting primitives (`ApiResponse<T>`, `ErrorType`, `PagedResult<T>`, `PaginationHelper`, `ClaimsPrincipalExtensions`, `IEventBus`, shared middleware). **Never** put service-specific domain entities here.
   - `GymPlatform.Contracts` — Immutable, versioned integration event/command contracts (`*V1`). **Never** reference EF entities or service implementations.
   - `GymPlatform.Messaging` — Shared MassTransit + RabbitMQ + SQL Server EF Core Outbox/Inbox configuration (`AddGymMessaging`, `AddGymEntityFrameworkOutbox<TDbContext>`, `MassTransitEventBus`).

### Target Event-Driven Payment Link Flow
1. **Registration & Initial Payment Link**:
   - Receptionist/Owner registers a member and selects a `MembershipPlan` -> `Members` persists `Member` (+ `PendingPayment` `Membership`) and commits `MemberRegisteredV1` via Outbox.
   - `Notifications` (`MemberRegisteredNotificationConsumer`) emails the Gym Owner and sends a welcome SMS to the Member.
   - `Billing` consumes `MemberRegisteredV1`, creates `Invoice` + Razorpay Payment Link, and commits `PaymentLinkCreatedV1` via Outbox.
   - `Notifications` consumes `PaymentLinkCreatedV1` and emails/SMSs the Razorpay Payment Link to the Member.
2. **Webhook Payment Capture & Activation**:
   - Member pays on Razorpay's hosted link -> Razorpay calls `POST /api/webhooks/razorpay` -> `Billing` verifies the HMAC signature against the **raw request body**, records `WebhookReceipt` idempotently, marks `Payment` Captured & `Invoice` Paid, and commits `PaymentCapturedV1` via Outbox.
   - `Members` consumes `PaymentCapturedV1` and activates the `Membership` (`PendingPayment` -> `Active`).
   - `Notifications` consumes `PaymentCapturedV1` and sends the payment receipt via Email/SMS.
   - `Reporting` consumes `PaymentCapturedV1` and updates revenue/status projections.
3. **Renewal & Expiry Automation**:
   - `Members` `BackgroundService` evaluates each tenant's configured local timezone (e.g., 09:00 `Asia/Kolkata`) to detect memberships expiring in 2 days and publishes `MembershipExpiringSoonV1` idempotently.
   - `Billing` consumes `MembershipExpiringSoonV1`, creates a renewal `Invoice` + Razorpay Payment Link, and publishes `PaymentLinkCreatedV1` (purpose: `Renewal`).
   - `Notifications` sends the renewal reminder + Razorpay Payment Link to the Member.

---

## 2. Current Implementation Snapshot

### Implemented
- **Solution & Scaffolding**: `GymPlatform.sln` / `GymPlatform.slnx` with all 5 service projects (`.Api`, `.Application`, `.Domain`, `.Infrastructure`), `GymPlatform.Gateway`, `GymPlatform.Common`, `GymPlatform.Contracts`, and `GymPlatform.Messaging`.
- **`GymPlatform.Common`**: `ApiResponse<T>`, `ErrorType`, `PagedResult<T>`, `PaginationHelper`, `ClaimsPrincipalExtensions` (`TryGetGymId`, `GetUserId`), and `IEventBus`.
- **`GymPlatform.Contracts`**: `MemberRegisteredV1` (with `PlanId?` & `MembershipId?`), `MemberDeletedV1`, `GymContactSyncedV1`, `MembershipPlanSyncedV1`, `PaymentLinkCreatedV1`, and `PaymentCapturedV1`.
- **`GymPlatform.Messaging`**: `MessagingExtensions` (`AddGymMessaging`, `AddGymEntityFrameworkOutbox<TDbContext>`) and `MassTransitEventBus`.
- **`GymPlatform.Gateway`**: Configured `Yarp.ReverseProxy` (`http://localhost:5037`) routing `/api/auth/*` & `/api/user/*` -> `Identity.Api` (`5256`), `/api/members/*` -> `Members.Api` (`5295`), `/api/billing/*` -> `Billing.Api` (`5011`), and `/api/webhooks/*` -> `Billing.Api` (`5011`), with `AllowFrontend` CORS, fixed-window rate limiting (`auth`, `webhooks`), `X-Correlation-ID` forwarding, and `/health`.
- **`Identity` Service** (Clean Architecture, SQL Server):
  - **Domain**: `Gym`, `User`, `RefreshToken`, `UserRole` (`SuperAdmin`, `GymOwner`, `Receptionist`), `UserStatus`.
  - **Infrastructure**: `IdentityDbContext` (with Outbox/Inbox tables), migrations (`InitialIdentityCreate`, `AddGym`, `EditGymUsers`, `AddMemberTable`, `AddMemberEmail`, `MemberTable`, `RemoveMemberFromIdentity`, `AddMemberIdToUser`, `AddMassTransitOutbox`, `RemoveProfileImageUrl`, `RemoveMemberIdFromUser`), `DbInitializer`, `JwtTokenGenerator`, `PasswordHasher`, repositories (`GymRepository`, `UserRepository`, `RefreshTokenRepository`).
  - **Application & API**: `AuthController` (`/api/auth`: `admin-login`, `gym-login`, `refresh`, `change-password`), `UserController` (`/api/user`: `gym-register`, SuperAdmin `gymowners` list/detail/approve/reject publishing `GymContactSyncedV1`, GymOwner `receptionist` CRUD/status/soft-delete).
- **`Members` Service** (Clean Architecture, SQL Server + EF Core Outbox):
  - **Domain**: `Member` (`MemberCode`, `Email`, `PhoneNumber`, `EmergencyContact*`, `JoiningDate`, `MemberStatus`, `DeletedAt`), `Membership` (`PendingPayment`, `Active`, `Expired`, `Cancelled`), `PlanSummary` (local read model), `MembershipPeriodCalculator` (`Asia/Kolkata` calendar math & renewal stacking), `Gender`, `MemberStatus`, `MembershipStatus`.
  - **Infrastructure**: `MembersDbContext` (`__MembersMigrationsHistory`, MassTransit Outbox/Inbox), migrations (`InitialMembersCreate`, `UpdateMemberSchema`, `AddMassTransitOutbox`, `RemoveProfileImageUrl`, `AddPlanSummariesAndMemberships`, `AddPlanSummaryPerks`), `MemberRepository` (tenant-scoped search, filter, sort, pagination), `PlanSummaryRepository`, `MembershipRepository`, `MembershipPlanSyncedConsumer`, `PaymentCapturedConsumer`.
  - **Application & API**: `MemberService` (validates active `PlanSummary`, creates `Member` + `PendingPayment` `Membership`, publishes `MemberRegisteredV1` / `MemberDeletedV1` via Outbox, supports `ToggleMemberStatusAsync` & `DeleteMemberAsync`), `MembersController` (`/api/members`, port `5295`).
- **`Billing` Service — Stage 1 Plans & Stage 2 Payment Links** (Clean Architecture, SQL Server + EF Core Outbox):
  - **Domain**: `MembershipPlan` (`Name`, `Description`, `Perks` list, `DurationValue`, `PlanDurationUnit`, `decimal(18,2)` INR `Price`, `IsActive`, `DeletedAt`), `BillingMember`, `Invoice` (`ReopenPending`, `MarkPaid`, `MarkExpired`), `InvoiceLine` (plan/price snapshot), `Payment`, `WebhookReceipt`.
  - **Infrastructure**: `BillingDbContext` (`__BillingMigrationsHistory`, MassTransit Outbox/Inbox), migrations (`InitialBillingPlansCreate`, `AddMembershipPlanPerks`, `AddBillingInvoicesPaymentsAndWebhooks`), `MembershipPlanRepository`, `BillingInvoiceRepositories`, `UnitOfWork`, `RazorpayClient` (+ `MockRazorpayClient` dev stub), `MemberRegisteredBillingConsumer`, `MemberDeletedBillingConsumer`.
  - **Application & API**: `MembershipPlanService` (per-gym unique names, publishes `MembershipPlanSyncedV1` via Outbox), `BillingInvoiceService`, `PaymentCaptureService`, `RazorpayWebhookService`, `PlansController` (`/api/billing/plans`, port `5011`), `InvoicesController` (`/api/billing/invoices`, `/api/billing/payment-links`, `/api/billing/invoices/{id}/sync`), `WebhooksController` (`POST /api/webhooks/razorpay` raw-body `FixedTimeEquals` HMAC verification).
- **`Notifications` Service** (Clean Architecture, SQL Server):
  - **Domain & Persistence**: `GymContact`, `NotificationsDbContext` (`__NotificationsMigrationsHistory`), `GymContactRepository`.
  - **Messaging & Senders**: `GymContactSyncedConsumer`, `MemberRegisteredNotificationConsumer` (owner alert email + member welcome email/SMS), `PaymentLinkCreatedNotificationConsumer` (Razorpay `ShortUrl` email + SMS), `PaymentCapturedNotificationConsumer` (HTML invoice receipt + SMS), `SmtpEmailSender`, `TwilioSmsSender`.
- **`frontend/`** (React 19 + Vite 8 + Tailwind CSS JSX):
  - `axiosClient.js` (single-flight 401 refresh-token rotation), `auth.js`, `user.js`, `members.js`, `billing.js` (plans + invoices + payment links + sync).
  - **SuperAdmin**: `Dashboard`, `ViewOwners`, `OwnerDetails`.
  - **GymOwner**: `GymOwnerDashboard` (currently contains `SAMPLE_EXPIRING_MEMBERSHIPS` and `SAMPLE_PLAN_REVENUE` placeholders), `ManagePlans` (`/owner/plans` with Perks builder), `ManageReceptionists`, `AddReceptionist`, `ViewReceptionistModal`, `GymOwnerRegister`.
  - **Receptionist**: `ReceptionistDashboard`, `MemberDirectory`, `DuePayments` (`/receptionist/payments` & `/receptionist/payments/due` wired to live `Billing` invoices with **+ New Payment Link**, **Copy Link**, **Verify**, and **Resend Link**), `CreateCustomer` (2-tab stepper + pricing card comparison with Perks), plus public `PaymentStatus` (`/payment-status`).
  - **Staff Password Management**: `frontend/src/pages/auth/ChangePassword.jsx` wired at `/owner/change-password` and `/receptionist/change-password`.

### Not Yet Implemented
- **`Identity` Fixes**: Gym profile/settings (`TimeZoneId`, notification preferences), and `UserController.RejectGymOwner` error mapping cleanup (`FromResult(result)`).
- **`GymPlatform.Gateway`**: `Reporting` (`/api/reports/*`) route.
- **`GymPlatform.Contracts`**: `MembershipExpiringSoonV1`, `MembershipExpiredV1`, `DailyOwnerReportV1`.
- **`Billing` Renewal Automation**: `MembershipExpiringSoonV1` consumer for automatic renewal payment link creation (pending Phase 3).
- **`Members` Stage 3**: Expiry scanner `BackgroundService` (`MembershipExpiringSoonV1`, `MembershipExpiredV1`).
- **`Notifications` Hardening**: `Notification` & `NotificationAttempt` persistence with business-key deduplication, plus consumers for `MembershipExpiringSoonV1`, `MembershipExpiredV1`, and `DailyOwnerReportV1`.
- **`Reporting` Service**: Currently empty template (`Class1.cs` / `WeatherForecast` `Program.cs`).
- **Observability, Testing & CI/CD**: OpenTelemetry, `/health/live` & `/health/ready`, `tests/` suite, `.github/workflows/`.

---

## 3. Codebase Cleanup Status (Member Login Removal & Architecture Alignment)

### 3.1 `Identity` Service Fixes (Completed for Member Login & `User.MemberId` Removal)
- [x] **Removed `Identity`'s member-provisioning & member-deletion consumers**:
  - Deleted `src/Services/Identity/Identity.Infrastructure/Messaging/Consumers/MemberRegisteredConsumer.cs` and `MemberDeletedConsumer.cs`, and removed their registrations from `Identity.Infrastructure/DependencyInjection.cs`.
  - *(Kept `Notifications`'s `MemberRegisteredNotificationConsumer` intact for owner registration emails and member welcome SMS.)*
- [x] **Removed `UserRole.Member`, `User.MemberId`, and `memberId` claim**:
  - Removed `User.MemberId` from `Identity.Domain/Entities/User.cs`, `UserConfiguration.cs`, `GymUserDto.cs`, `JwtTokenGenerator.cs`, `IUserRepository` (`ExistsByMemberIdAsync` & `GetByMemberIdAsync`), and `UserRepository`.
  - Removed `UserRole.Member` from `Identity.Domain/Enums/UserRole.cs` and enforced `GymOwner`/`Receptionist` role checks in `AuthService.GymLoginAsync` (plus valid-enum checks in `RefreshTokenAsync`).
  - Added migration `20261202102143_RemoveMemberIdFromUser` to delete legacy `Role = 4` rows, drop `IX_Users_MemberId`, and drop `MemberId` from `dbo.Users`.
  - Kept `ChangePasswordAsync` (`POST /api/auth/change-password`) and `User.MustChangePassword` intact for staff (`GymOwner` / `Receptionist`).
- [ ] **Remove string-based error matching in `UserController`**:
  - Replace `result.Message.Contains("not found")` in `UserController.RejectGymOwner` with `FromResult(result)` (consistent with `ApiControllerBase`).

### 3.2 `frontend/` Fixes (Completed for Member Portal Removal)
- [x] **Relocated `ChangePassword.jsx` for Staff (`GymOwner` / `Receptionist`)**:
  - Moved to `frontend/src/pages/auth/ChangePassword.jsx` and wired `/owner/change-password` and `/receptionist/change-password` in `AppRoutes.jsx`, `GymLogin.jsx`, `GymOwnerRoute.jsx`, and `ReceptionistRoute.jsx`.
- [x] **Deleted Member Portal files & role checks**:
  - Deleted `MemberLayout.jsx`, `MemberDashboard.jsx`, `MemberRoute.jsx`, and `pages/member/ChangePassword.jsx`.
  - Removed `UserRole.Member` checks/redirects from `AppRoutes.jsx`, `GymLogin.jsx`, `SuperAdminRoute.jsx`, `GymOwnerRoute.jsx`, `ReceptionistRoute.jsx`, `tokenStorage.js`, and `types/entities.js`.
- [ ] **Remove hardcoded Billing placeholders once `Billing` / `Reporting` are ready**:
  - Replace `SAMPLE_EXPIRING_MEMBERSHIPS` and `SAMPLE_PLAN_REVENUE` in `frontend/src/pages/gymowner/GymOwnerDashboard.jsx` with live API data.

---

## 4. Code Reusability, Clean Code & Engineering Standards

All new code and refactors must adhere to these non-negotiable standards:

### 4.1 Clean Architecture & Dependency Rules
- **Dependency direction**: `Api` -> `Application` -> `Domain` <- `Infrastructure`.
- **`Domain`**: Pure C#. Zero dependencies on EF Core, ASP.NET Core, MassTransit, or external SDKs. Enforce business invariants and state transitions (e.g., `Membership.Activate()`, `Invoice.MarkPaid()`, `Payment.MarkCaptured()`) inside domain entities/aggregates rather than anemic setters in services.
- **`Application`**: Use-case orchestration, DTOs, `FluentValidation` validators, repository/adapter interfaces. No raw `DbContext` or HTTP types (`HttpContext`, `IActionResult`).
- **`Infrastructure`**: EF Core `DbContext`, entity configurations (`IEntityTypeConfiguration<T>`), repository implementations, external adapters (Razorpay, SMTP, Twilio).
- **`Api`**: Thin controllers only. Delegate immediately to Application services, pass `CancellationToken` through every async call, and return consistent HTTP responses via a shared `ApiControllerBase` / `ErrorType` mapping.

### 4.2 Code Reusability & DRY Principles
- **Shared cross-service primitives in `GymPlatform.Common`**:
  - Reuse `ClaimsPrincipalExtensions`, `PaginationHelper`, `ApiResponse<T>`, and `ErrorType` across every service (`Identity`, `Members`, `Billing`, `Reporting`).
  - Centralize global exception handling (`IExceptionHandler` / RFC 9457 `ProblemDetails`) and Correlation ID propagation middleware in `GymPlatform.Common` rather than duplicating in each `Program.cs`.
- **Shared messaging in `GymPlatform.Messaging`**:
  - Always use `AddGymMessaging(...)` and `AddGymEntityFrameworkOutbox<TDbContext>()` for RabbitMQ, retry/backoff, and SQL Server EF Core Outbox/Inbox.
- **Reuse frontend primitives**:
  - Route all HTTP calls through `frontend/src/api/axiosClient.js` and domain API modules (`src/api/*.js`). Reuse `Toast.jsx`, `useToast.js`, modals, and `tokenStorage.js` helpers instead of duplicating fetch logic or status badges.

### 4.3 Clean Code Practices
- **Small, single-purpose functions**: Keep methods focused with shallow nesting and early returns.
- **Uniform variant handling**: Use mappings, dictionaries, or strategy/adapter interfaces (`IEmailSender`, `ISmsSender`, `IRazorpayClient`) instead of sprawling `if/else` or `switch` chains.
- **Immutability & precision**:
  - Use `record` types for DTOs and integration events (`GymPlatform.Contracts`).
  - Always use `decimal` (`decimal(18,2)`) for monetary amounts (INR-only in MVP), never `float` or `double`.
  - Always store and transmit instants in **UTC** (`DateTime` UTC / `DateTimeOffset`); use `DateOnly` for business dates (membership start/end) and convert using the tenant's configured `TimeZoneId` (e.g., `Asia/Kolkata`) for scheduling and display.
- **No magic strings or leaked internals**: Never expose EF entities in API responses or event contracts. Never leak stack traces, SQL errors, or secrets in API responses or logs.

### 4.4 Multi-Tenant Security & Data Integrity
- **Never trust client-supplied `TenantId` / `GymId`**: Derive `GymId` from verified JWT claims (`gymId`) on HTTP requests or from the event payload in message consumers (and validate it).
- **Defense in depth**: Apply EF Core global query filters on `GymId` **and** explicit tenant predicates in repositories/services **and** tenant-scoped unique indexes.
- **Cross-service references**: Store foreign service IDs as `Guid` values only—never database foreign keys across service databases.
- **Preserve financial & membership history**: Never overwrite historical `Membership` records on renewal, and never cascade-delete `Invoice`/`Payment` history when a member is deactivated.

### 4.5 Event-Driven Reliability & Payment Truthfulness
- **Transactional Outbox**: Critical events (`MemberRegisteredV1`, `PaymentLinkCreatedV1`, `PaymentCapturedV1`, `MembershipExpiringSoonV1`, `MembershipExpiredV1`) must be committed in the same database transaction as the business state change using MassTransit's EF Core Outbox.
- **Idempotent Consumers**: Every consumer must persist a processed-message/idempotency key (or leverage MassTransit Inbox + business-key unique constraints) atomically with its business update so duplicate RabbitMQ deliveries produce zero duplicate side effects.
- **Webhook Truthfulness**: Never activate a membership from a client-side redirect or UI click. Activate only after `Billing` verifies the Razorpay webhook HMAC signature against the **raw request body**, matches invoice/payment-link/amount/currency, persists `WebhookReceipt` idempotently, and commits `PaymentCapturedV1`.

---

## 5. Revised Phased Implementation Plan

### Phase 1 — Foundation Hardening & Gym Settings
- [x] **Execute Member-Login Cleanup (§3)**: Removed `Identity`'s `MemberRegisteredConsumer`, `User.MemberId` (+ migration `RemoveMemberIdFromUser`), `UserRole.Member`, and `/member/*` portal files; relocated `ChangePassword.jsx` for staff.
- [ ] **Shared Infra (`GymPlatform.Common`)**: Add global `ProblemDetails` exception handler, `X-Correlation-ID` propagation middleware, and shared `ApiControllerBase` `ErrorType` mapping.
- [ ] **Identity Enhancements**: Add `Gym` profile & settings (`TimeZoneId` defaulting to `"Asia/Kolkata"`, notification preferences, `GET/PUT` gym profile endpoints).
- [x] **Gateway Hardening**: Added fixed-window rate limiting on `/api/auth/*` (`auth`) and `/api/webhooks/*` (`webhooks`).
- [ ] **Local RabbitMQ / Secrets**: Store SQL Server, JWT, RabbitMQ, SMTP, Twilio, and Razorpay secrets per service via `dotnet user-secrets` (never committed).

### Phase 2 — `Billing` Service, Membership Plans & Razorpay Payment Links
- [x] **Membership Plans CRUD & Sync (Stage 1)**:
  - `MembershipPlanSyncedV1` contract + `MemberRegisteredV1` extended with `PlanId?` & `MembershipId?`.
  - `MembershipPlan` (`Billing.Domain` with `Perks`, `DurationValue`, `PlanDurationUnit`, `decimal(18,2)` INR `Price`, `IsActive`), `BillingDbContext` + migrations (`InitialBillingPlansCreate`, `AddMembershipPlanPerks`), `MembershipPlanService` (Outbox), and `PlansController` (`/api/billing/plans`).
  - YARP `/api/billing/{**catch-all}` route -> `Billing.Api` (`http://localhost:5011`).
  - GymOwner `ManagePlans.jsx` (`/owner/plans` with Perks builder) + `billing.js`.
- [x] **Contracts (`GymPlatform.Contracts`)**: Defined immutable `PaymentLinkCreatedV1` and `PaymentCapturedV1`.
- [x] **Billing Invoices & Payments (`Billing.*`, SQL Server + Outbox)**:
  - `Invoice` + `InvoiceLine` (preserving plan name, duration, and price snapshot at issue time).
  - `Payment` (`Created`, `LinkSent`, `Captured`, `Failed`, `Expired`, `Refunded` — no cash/offline mode in MVP) + `WebhookReceipt` (unique `(Provider, ProviderEventId)` + filtered unique `RazorpayPaymentId` for idempotency).
  - Local `BillingMember` read model populated by consuming `MemberRegisteredV1` & `MemberDeletedV1` (with snapshot fallback for pre-existing members), migration `AddBillingInvoicesPaymentsAndWebhooks`.
- [x] **Razorpay Payment Link Flow**:
  - `POST /api/billing/payment-links`, `GET /api/billing/invoices`, `GET /api/billing/invoices/{id}`, and `POST /api/billing/invoices/{id}/sync` (pull-reconciliation fallback): creates `Invoice` + Razorpay test-mode Payment Link (or config-gated `Mock` stub via `IRazorpayClient`), commits `PaymentLinkCreatedV1` via EF Core Outbox.
  - `POST /api/webhooks/razorpay` (public via Gateway, raw-body `EnableBuffering()`): verifies `X-Razorpay-Signature` HMAC-SHA256 (`FixedTimeEquals`) against raw request body, validates invoice/amount/currency (`INR`), records `WebhookReceipt`, updates `Payment`/`Invoice`, and commits `PaymentCapturedV1` via Outbox.
  - Consumes `MemberRegisteredV1` (when `PlanId` is present) to automatically generate initial registration payment links *(renewal link generation on `MembershipExpiringSoonV1` pending Phase 3)*.
- [x] **Gateway & Frontend (Stage 2)**:
  - Routed `/api/webhooks/{**catch-all}` to `Billing.Api` (`http://localhost:5011`).
  - Wired Receptionist `DuePayments.jsx` to live `Billing` invoices with **+ New Payment Link**, **Copy Link**, **Verify**, and **Resend Link** actions (plus `/payment-status`).

### Phase 3 — `Members` Membership Lifecycle & Expiry Automation
- [x] **Plan Sync & Registration Membership Creation (Stage 1)**:
  - `PlanSummary` read model + `MembershipPlanSyncedConsumer` in `Members` (`AddPlanSummariesAndMemberships`, `AddPlanSummaryPerks`).
  - `Membership` entity (`PendingPayment`, `Active`, `Expired`, `Cancelled`) separate from `Member`.
  - Mandatory `PlanId` on registration (`CreateMemberRequestDto`, `MemberRegisteredV1`, 2-tab `CreateCustomer.jsx` with pricing cards & perks), creating a `PendingPayment` `Membership` and publishing `MemberRegisteredV1`.
- [x] **Payment Activation (`Members` Stage 2)**:
  - `PaymentCapturedConsumer` + `MembershipPeriodCalculator` in `Members` activating `PendingPayment` memberships (`StartDate`/`EndDate` in `Asia/Kolkata`, calendar-accurate durations, early-renewal stacking).
- [ ] **Contracts**: Define `MembershipExpiringSoonV1` and `MembershipExpiredV1`.
- [ ] **Renewal & Expiry Job**:
  - `BackgroundService` in `Members` evaluating each tenant's local timezone (e.g., 09:00 `Asia/Kolkata`) to detect memberships expiring in 2 days (publishing `MembershipExpiringSoonV1` idempotently so `Billing` generates a renewal payment link) and transition past-due memberships to `Expired` (`MembershipExpiredV1`).

### Phase 4 — `Notifications` Persistence & Billing/Expiry Consumers
- [x] **Payment Link & Receipt Consumers**: Added `PaymentLinkCreatedNotificationConsumer` (delivers Razorpay `ShortUrl` via Email/SMS) and `PaymentCapturedNotificationConsumer` (delivers HTML invoice receipt & SMS), and removed the legacy `/member/payments` link from `MemberRegisteredNotificationConsumer`.
- [ ] **Delivery Tracking & Deduplication**: Add `Notification` and `NotificationAttempt` entities in `NotificationsDbContext` with unique business-key deduplication (preventing duplicate welcome, payment-link, receipt, or reminder sends on message retries).
- [ ] **Expiry & Daily Report Consumers (SMTP Email + Twilio SMS)**:
  - Keep `GymContactSyncedConsumer` and `MemberRegisteredNotificationConsumer`.
  - Add `MembershipExpiringSoonNotificationConsumer` & `MembershipExpiredNotificationConsumer` (expiry alerts).
  - Add `DailyOwnerReportNotificationConsumer` (delivers daily owner summary email).

### Phase 5 — `Reporting` Service & Live Owner Dashboard
- [ ] **`Reporting` Service (SQL Server)**: Separate read-model DB + idempotent consumers (`MemberRegisteredV1`, `PaymentCapturedV1`, `MembershipExpiringSoonV1`, `MembershipExpiredV1`) maintaining active/expired/pending-payment member counts, plan revenue breakdown, and daily owner summaries; expose `/api/reports/*` via YARP Gateway.
- [ ] **Frontend Live Data**: Replace `SAMPLE_EXPIRING_MEMBERSHIPS` and `SAMPLE_PLAN_REVENUE` placeholders in `GymOwnerDashboard.jsx` with live `Billing`, `Members`, and `Reporting` API data.

### Phase 6 — Observability, Testing & CI/CD
- [ ] **Observability**: Serilog structured logging (redacting secrets/PII), OpenTelemetry tracing across HTTP + MassTransit, `/health/live` and `/health/ready` endpoints.
- [ ] **Testing Suite (`tests/`)**:
  - Unit tests: Membership date/timezone math, state transitions, invoice/plan snapshot calculations, idempotency decisions.
  - Integration tests: EF tenant filters, Outbox + RabbitMQ delivery & consumer recovery, Razorpay raw-body HMAC webhook signature + duplicate replay.
  - Security & Architecture tests: Cross-tenant isolation, `UserRole.Member` login rejection, staff privilege escalation prevention, Clean Architecture dependency checks.
- [ ] **CI/CD**: `.github/workflows/` pipeline for `dotnet build`/`test`, `frontend` lint/build, and dependency vulnerability checks.

---

## 6. Verification & Definition of Done

Before considering any feature or PR complete:
1. **Backend**: `dotnet build GymPlatform.slnx` succeeds with zero new warnings; `dotnet test` passes all unit/integration tests.
2. **Frontend**: `npm run lint` and `npm run build` inside `frontend/` succeed cleanly.
3. **Tenant Isolation & Role Boundaries**: Every endpoint derives `GymId` from authenticated claims, rejects cross-tenant access, and rejects `UserRole.Member` logins.
4. **No Secrets**: Verify no connection strings, JWT keys, Razorpay secrets, SMTP passwords, or Twilio auth tokens are hardcoded or committed.

---

## 7. Resolved Architecture Decisions (Intentional Deviations from SRS)

1. **No Member Login / No Member Portal**: Unlike SRS §7.2 / §10.6 (`FR-MEM-012`), gym members do not log in or have a self-service portal. All member interactions occur through staff operations and automated Email/SMS notifications (including Razorpay Payment Links).
2. **Online Razorpay Payment Links Only (No Cash in MVP)**: Unlike SRS §10.8 (`FR-BILL-013`), offline/cash payment recording is excluded from MVP; payments flow exclusively through Razorpay Payment Links + verified webhooks.
3. **Notification Channels (SMTP Email + Twilio SMS Only)**: Instead of WhatsApp Business Cloud API (SRS §10.9), MVP uses the existing `SmtpEmailSender` and `TwilioSmsSender`.
4. **Database Provider (SQL Server)**: All services (`Identity`, `Members`, `Notifications`, `Billing`, `Reporting`) and `GymPlatform.Messaging` standardize on SQL Server (`Microsoft.EntityFrameworkCore.SqlServer`) rather than PostgreSQL.
5. **Frontend Language (React JSX + ESLint)**: `frontend/` standardizes on JavaScript/JSX with JSDoc and ESLint rather than migrating to TypeScript.
6. **API Routes (`/api/{resource}`)**: Gateway and microservices standardize on `/api/auth`, `/api/user`, `/api/members`, `/api/billing`, `/api/webhooks`, and `/api/reports` without `/v1/` prefixes.
7. **INR-Only Pricing**: Plans and memberships operate exclusively in INR (`₹`) without per-plan/per-event `Currency` fields; Razorpay integration uses `"INR"` directly.
