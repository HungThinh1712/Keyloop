# ADR 001: One database per bounded context

## Status

Proposed

## Context

The assessment requires microservices, DDD boundaries, and no cross-service foreign keys. A modular monolith would be simpler to run and to test, and it would still host the same booking invariant.

## Decision

We will deploy Customer, Vehicle, Dealership, Resource, Appointment, Notification, and a YARP gateway as separate processes. Each owns one PostgreSQL database. Appointment calls the others over HTTP for queries and for the atomic reservation. Integration events cross the process boundary only after a local commit.

## Consequences

Local correctness of a hold stays inside ResourceDb. Cross-service correctness is a saga. Operations need compose, health checks, and contract tests. A shared EF model is forbidden.

## Alternatives

- Modular monolith: rejected because the brief requires separate ownership and messaging.
- Shared database with schemas only: rejected because a schema boundary is easy to violate with a join.
