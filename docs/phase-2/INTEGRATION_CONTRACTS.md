# Integration contracts (draft)

Status: **Draft**. QC finding F-15: these contracts are not frozen until the assumptions in `ARCHITECTURE.md` are accepted. No code exists yet.

## Synchronous commands and queries

Called by Appointment through an anti-corruption layer. Bodies are JSON. Every call carries `traceparent` and `X-Correlation-Id`.

| Call | Success | Failure the saga treats as terminal |
| --- | --- | --- |
| `GET /api/v1/customers/{id}` | 200 profile summary | 404 unknown customer |
| `GET /api/v1/vehicles/{id}` | 200 including `ownerCustomerId` | 404, or 200 whose owner is not the requested customer |
| `GET /api/v1/dealerships/{id}/service-types/{serviceTypeId}` | 200 duration, requirements, time zone, hours | 404 unknown dealership or service type |
| `POST /api/v1/resources/reservations` | 201 `reservationId`, `expiresAt`, technician id, bay id. Header `Idempotency-Key` = saga id | 409 no eligible pair or overlap. 422 interval outside hours or schedule |
| `POST /api/v1/resources/reservations/{id}/confirm` | 204 | 409 expired or not `HELD` |
| `POST /api/v1/resources/reservations/{id}/release` | 204, idempotent if already `RELEASED` or `EXPIRED` | 404 unknown id |

`GET /api/v1/resources/availability` is a non-binding query for `GetAvailableSlots`. It must not insert a hold.

## Appointment HTTP

| Call | Result |
| --- | --- |
| `POST /api/v1/appointments` with `Idempotency-Key` | 201 confirmed appointment, or the original 201 on replay. 409 conflict or idempotency body mismatch. 400 validation. 403 role. |
| `PATCH /api/v1/appointments/{id}/cancel` | 200. 409 illegal state. |
| `PATCH /api/v1/appointments/{id}/complete` | 200. 409 illegal state. |

## Integration events

Envelope: `messageId`, `occurredAt`, `correlationId`, `causationId`, `version` (integer, start at 1), payload.

| Event | Publisher | Consumer in this assessment |
| --- | --- | --- |
| `AppointmentConfirmedIntegrationEvent` | Appointment outbox | Notification |
| `AppointmentCancelledIntegrationEvent` | Appointment outbox | Notification |
| `AppointmentCompletedIntegrationEvent` | Appointment outbox | Notification, optional |
| `AppointmentRequestedIntegrationEvent` | Appointment outbox | None required for the happy path |
| `ResourceReservedIntegrationEvent` | Resource outbox | None required; the HTTP response drives the saga |
| `ResourceReservationFailedIntegrationEvent` | Resource outbox | None required |
| `ResourceReservationReleasedIntegrationEvent` | Resource outbox | None required |

Resource events exist so the catalog matches the brief. The saga does not wait for them. Notification ignores unknown versions and dead-letters a payload it cannot deserialize. Inbox deduplicates on `messageId`.
