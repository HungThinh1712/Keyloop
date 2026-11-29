# ADR 002: Synchronous atomic reservation, asynchronous notification

## Status

Proposed

## Context

The caller must receive either a confirmed appointment or a 409. A pure choreography over RabbitMQ cannot give that answer without the client polling. A check-then-book pair races.

## Decision

We will hold and confirm resources with synchronous, idempotent HTTP commands inside the booking saga. We will publish `AppointmentConfirmed` through the transactional outbox after the appointment commit. Notification consumes that event at least once.

## Consequences

Appointment availability depends on Resource being up at booking time. Polly retries only the idempotent reserve and confirm calls. Notification downtime does not roll back the visit (assumption A7).

## Alternatives

- Choreographed saga for every step: rejected for the request/response booking API.
- Two-phase commit across AppointmentDb and ResourceDb: rejected. The services do not share a transaction manager.
