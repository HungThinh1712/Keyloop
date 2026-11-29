# ADR 003: PostgreSQL exclusion constraints for overlapping resources

## Status

Proposed

## Context

Application locks and Redis locks expire, and they are not the source of truth. Two transactions can still both observe “free” and both insert.

## Decision

We will prevent overlap with a PostgreSQL exclusion constraint on `tstzrange` for each of technician and service bay, for rows in `HELD` or `CONFIRMED`. Intervals are half-open. The reservation insert and the eligibility checks run in one transaction. Redis is not consulted.

## Consequences

The conflict path is a constraint violation mapped to HTTP 409. Tests must use real PostgreSQL (Testcontainers), not the EF in-memory provider.

## Alternatives

- `SERIALIZABLE` isolation alone: considered as a complement, not a replacement. The constraint states the invariant even if a query misses a row.
- Redis lock as the authority: rejected by the brief.
