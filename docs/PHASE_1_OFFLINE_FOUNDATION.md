# Phase 1 — Offline foundation

## Implemented in DEVUI2

- SQLite database file is stored under the platform app-data directory.
- ILocalDatabase abstracts persistence from application services.
- OutboxMessage stores a client-generated message ID, aggregate identity, operation, JSON payload, retry count, status and error metadata.
- IOfflineQueue provides an application-facing queue contract.
- OfflineQueue serializes payloads using web JSON defaults and persists commands locally.
- NetworkStatusService exposes MAUI connectivity state and change notifications.

## Sync safety rules

1. A queued command retains its original client-generated ID when retried.
2. The API must accept an idempotency key before a command is replayed.
3. Sync in dependency order; do not send payment records before bill/order dependencies.
4. Never silently overwrite server-side financial records during conflict resolution.
5. Do not mark a digital payment successful based only on local connectivity.
6. Keep failed/conflicted records for operator review; do not delete automatically.

## Not yet complete

This is the persistence and queue foundation, not a complete synchronization engine. API replay, idempotency endpoint support, retry/backoff scheduling, conflict UI and database schema migrations remain follow-up tasks. Windows and Android builds must pass before this foundation is marked verified.
