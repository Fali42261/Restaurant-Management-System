# Phase 1 — Foundation

## Confirmed scope
- Product: SwapDigit Universal Restaurant POS.
- Devices: Windows desktop, Android phone and Android tablet.
- Connectivity: offline-first; core order capture must survive temporary network loss.
- UI: .NET MAUI, MVVM, dependency injection and responsive layout.
- Backend remains separate and will use ASP.NET Core + Repository Pattern + SQL Server.
- DEVUI2 is isolated from DEVUI and DEVAPI.

## Phase 1 deliverables
- [x] Confirm target frameworks for Windows and Android.
- [x] Keep explicit Microsoft.Maui.Controls package reference.
- [x] Establish architecture and offline-sync design.
- [x] Define shared order/payment/sync lifecycle vocabulary.
- [ ] Move dashboard into Views/DashboardPage when navigation shell is introduced.
- [ ] Add app-level navigation and placeholder pages for major modules.
- [ ] Add environment/device configuration and structured logging.
- [ ] Add SQLite local database package, schema versioning and migrations.
- [ ] Add Outbox abstraction and sync status indicator.
- [ ] Add CI build for Windows and Android; verify on GitHub Actions.
- [ ] Run local Windows and Android builds on a machine with matching workloads.

## Acceptance criteria
1. App starts on Windows and Android.
2. Dashboard opens through navigation, not code-behind business logic.
3. Navigation adapts to desktop, tablet and phone widths.
4. ViewModels depend on interfaces and are registered through DI.
5. No UI code accesses SQL Server directly.
6. Offline status is visible; local transaction and outbox writes are atomic once persistence is added.
7. Windows and Android builds pass in CI before Phase 1 is marked complete.

## Build note
A GitHub commit does not prove a MAUI build. Build status must be checked from an actual Windows runner with .NET 10 MAUI workloads installed. The earlier CS2001 missing GeneratedMSBuildEditorConfig file can be caused by an incomplete/stale obj build state or concurrent build/clean activity; clean bin/obj and rebuild before treating it as a source-code defect. Do not suppress MA002 to hide a missing implicit package reference; this project already declares Microsoft.Maui.Controls 10.0.110 explicitly.
