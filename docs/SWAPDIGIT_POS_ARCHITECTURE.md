# SwapDigit Universal Restaurant POS — Architecture

## Product decisions
- Restaurant coverage: universal configuration for dine-in, quick service/cafe, takeaway, delivery and cloud kitchen.
- Clients: Windows desktop, Android phones and Android tablets. Tablet is a responsive device profile, not a separate application.
- Connectivity: offline-first for core order capture and billing, with queued synchronization when connectivity returns.
- UI and API remain separate projects/repositories or deployable units. DEVUI2 is the clean MAUI UI branch.
- UI pattern: .NET MAUI + MVVM + dependency injection.
- Backend: ASP.NET Core Web API, application services, DTO validation, Repository Pattern and Unit of Work.
- Database: SQL Server server-side; local SQLite database on each terminal/device.
- Design: own SwapDigit design system; use Petpooja only as workflow inspiration, not a pixel-for-pixel clone.

## High-level solution
```text
Windows / Android phone / Android tablet
                 |
          .NET MAUI UI (MVVM)
                 |
       Application service interfaces
          /                  \
 Local SQLite + Outbox     HTTP API client
          |                  |
    Offline queue       ASP.NET Core API
                             |
                 Application / Domain services
                             |
                 Repositories + Unit of Work
                             |
                         SQL Server
```

The UI must not access SQL Server directly. ViewModels call application-facing interfaces. Implementations choose local storage and/or remote API based on connectivity and operation policy.

## MAUI project structure target
```text
RestaurantManagement.UI2/
  Core/                 # enums, constants, result types
  Models/               # UI/domain read models
  Views/                # pages and reusable controls
  ViewModels/           # presentation state and commands
  Services/
    Abstractions/       # application-facing interfaces
    Local/              # SQLite repositories and outbox
    Remote/             # typed HTTP API clients
    Sync/               # sync coordinator and conflict handling
  Resources/            # styles, fonts, images
  Platforms/            # Windows and Android startup/config
```

## API project structure target (separate backend project)
```text
RestaurantManagement.API/
  Controllers/          # thin HTTP endpoints
  Application/
    Contracts/          # request/response DTOs
    Services/           # use cases and orchestration
    Validators/         # request and business validation
  Domain/
    Entities/           # Order, OrderItem, Bill, Payment, KOT, StockMovement
    Enums/
    Rules/
  Infrastructure/
    Persistence/        # DbContext, configurations, migrations
    Repositories/
    UnitOfWork/
    Integrations/       # printer, payment and online-order adapters
```

Controllers must not contain business logic or SQL. Application services enforce rules and use repositories. Repository methods should express intent; Unit of Work coordinates a single database transaction.

## Core business modules
1. Identity, outlet setup, staff roles and permissions.
2. Dashboard and operational alerts.
3. Menu: categories, products, variants, add-ons, modifiers, pricing and availability.
4. Floor and table management: floors, tables, reservations, move/merge/split.
5. POS/order management: dine-in, takeaway, delivery, cloud-kitchen and online orders.
6. KOT/kitchen: stations, tickets, ticket items, preparation status and re-fire/cancellation.
7. Billing: item snapshots, discounts, charges, tax breakdown, bill settlement and invoice.
8. Payments: cash, UPI, card, split tender, partial payment, refund and reconciliation.
9. Inventory: ingredients, recipes/BOM, stock movements, wastage and low-stock alerts.
10. Purchasing: suppliers, purchase orders, goods receipt and supplier invoices.
11. Customers/CRM: profiles, addresses, visit history and loyalty.
12. Reports: sales, tax, item mix, discounts, voids, refunds, inventory and day close.
13. Device operations: terminal identity, printer routing, local cache, backup and sync health.

## Order lifecycle and invariants
- Order and bill are separate records. Creating an order never means it is paid.
- One order has one or more order items and can produce multiple KOT rounds.
- KOTs contain only new/changed kitchen-routed items; never resend unchanged items as a new round.
- Item price, tax category and description are snapshotted when the order line is accepted. Later menu edits do not rewrite historical orders.
- Order states: Draft -> Placed -> InPreparation -> Ready -> Served/Dispatched -> Completed. Cancelled is a controlled terminal state; transitions require permission and a reason where appropriate.
- KOT item states: New -> Accepted -> Preparing -> Ready -> Served; cancellation/void is audited.
- A table is occupied while it has an active dine-in order. Settlement moves it to cleaning/available according to configured workflow.
- Bill states: Draft -> Issued -> PartiallyPaid/Paid; void/refund are audited financial actions, not hard deletes.
- Payment records are immutable transactions. Refunds create linked reversal records.
- Stock is tracked through append-only stock movements. Recipe consumption, voids, wastage and returns must be traceable.
- Totals are calculated by a single shared domain calculation policy; client-displayed totals are revalidated by the server before online settlement.

## Billing calculation policy
1. Line gross = quantity x snapshotted unit price + configured modifiers.
2. Apply line-level discounts, then eligible bill-level discounts according to discount policy.
3. Determine taxable base per tax category after eligible discounts.
4. Apply configured tax components (for example CGST/SGST or IGST) using applicable rules and effective dates.
5. Add configured charges (service/packaging/delivery) with their own taxability settings.
6. Round using the outlet's configured currency/rounding policy.
7. Grand total = net lines + taxes + charges - discounts + rounding adjustment.
8. Payments may be split across tenders. Outstanding = grand total - successful payments + refunds/reversals as applicable.
Tax rules must be configurable and validated for the restaurant's registration and applicable law; do not hard-code one GST rate.

## Offline-first and synchronization design
### Local data
- SQLite stores outlet/device-scoped menu cache, tax/charge configuration, active tables, open orders, KOT queue, bill drafts, payment intents and sync metadata.
- Each locally created entity receives a globally unique client-generated ID (UUID/Guid) before it is sent to the server.
- Every pending mutation is written atomically to an Outbox table with entity ID, operation, payload/version, created time, retry count and idempotency key.
- UI reads local data first so menu browsing, order capture and draft calculations remain available offline.

### Sync flow
1. Local transaction writes the business change and outbox message together.
2. Sync worker sends pending messages in dependency order (menu/config before orders; orders before KOT/bill; bill before payment confirmation).
3. API validates outlet/device permission and idempotency key; duplicate retries return the original result rather than creating duplicate orders/payments.
4. Server returns canonical IDs, versions and accepted/rejected status.
5. Client marks accepted messages synced and updates local server version.
6. Transient failures retry with exponential backoff; permanent validation failures go to a visible conflict queue for staff action.
7. Reconnect triggers sync; app restart resumes pending work.

### Conflict policy
- Menu/configuration: server is authoritative; download newer version and flag locally edited configuration (not normally editable offline).
- Orders: append-only events and version checks; never silently overwrite another terminal's changes.
- Table assignment: server lease/optimistic concurrency when online; offline table actions are marked provisional and reconciled on reconnect.
- Payments: never assume a card/UPI payment succeeded while offline. Cash can be recorded as a locally pending tender; digital payment requires provider confirmation.
- Invoice numbering: server allocates final legal invoice numbers online. Offline receipts use a clearly marked provisional local reference until server numbering is assigned.
- If two devices edit the same order offline, preserve both event histories and surface a merge/review conflict; do not last-write-wins financial data.

### Offline limits and safety
- Cached menu and existing open orders can be used offline.
- Cash billing can be queued offline under outlet policy and credit/discount/void permissions.
- UPI/card requires network/provider confirmation unless a payment provider explicitly supports an approved offline mode.
- Tax/configuration cache has an expiry/version policy; block final invoice issuance if required tax settings are stale.
- Show a persistent Offline / Pending Sync indicator and pending transaction count.

## Security and reliability
- Role-based authorization enforced by API, not only hidden UI controls.
- Outlet and tenant scoping on every server query and mutation.
- Audit user, device, timestamp, reason and before/after state for discounts, voids, refunds, stock adjustments and cash close.
- Use idempotency keys for order submission, bill issuance and payment operations.
- Use database transactions for bill settlement, payment posting and stock movement creation.
- Never delete financial history; use void/reversal workflows.
- Protect local device data and credentials; do not store raw card data.

## Delivery phases
- Phase 1: solution foundation, MVVM shell, navigation, platform setup, architecture docs and build baseline.
- Phase 2: menu/category/item management and local cache.
- Phase 3: POS cart and order lifecycle.
- Phase 4: tables/floors and reservations.
- Phase 5: KOT and kitchen workflow.
- Phase 6: billing, tax, payments, invoice and printing.
- Phase 7: SQLite outbox, sync coordinator and conflict UI.
- Phase 8: API/SQL Server integration and end-to-end transaction tests.
- Phase 9: inventory, purchasing, CRM, staff and reports.
- Phase 10: multi-device concurrency, offline recovery, security, performance and deployment.
