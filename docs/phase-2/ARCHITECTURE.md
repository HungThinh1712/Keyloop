# Phase 2 — Unified Service Scheduler architecture

Status: **Accepted for implementation**. The product owner asked to build the end-to-end flow with assumptions A1–A10. Those rules are now the booking behavior in `src/`.

Sources:

- Stakeholder brief, 2026-11-29
- [BA Agent](working-artifacts/vision-scope/unified-service-scheduler/vision-scope.md) Phase 1 artifacts
- [Test Agent](working-artifacts/test-analysis-reports/Report-Requirements-Analysis-Unified-Service-Scheduler.md) QC verdict: **Needs Clarification**

## 1. What this system is

A dealership books one service visit only when a qualified technician and a suitable bay at that dealership are free for the whole job. Those two resources are held together in one database transaction. The appointment is then stored in a different service. A notification is sent after confirmation, and a failed notice does not undo a confirmed visit.

PostgreSQL in the Resource service is the only authority for “is this slot free”. Redis is a cache. RabbitMQ delivers integration events at least once.

## 2. Bounded contexts

| Context | Service | Owns | Does not own |
| --- | --- | --- | --- |
| Edge | API Gateway (YARP) | Routing, JWT check, rate limit, correlation id, API version | Booking rules |
| Customer Management | Customer Service | Customer profile | Vehicles, appointments |
| Vehicle Management | Vehicle Service | Vehicle, VIN, ownership link to a customer id | Customer profile |
| Dealership Management | Dealership Service | Dealership, IANA time zone, hours, service types, duration, required qualifications and bay capabilities | Live resource diaries |
| Workshop Resource Management | Resource Service | Technician, bay, qualifications, capabilities, schedules, reservations | Appointments, customers |
| Appointment Management | Appointment Service | Appointment aggregate, booking saga, idempotency record | Resource rows |
| Customer Communication | Notification Service | Notification history, mock email | Whether a visit is valid |

Each service has its own PostgreSQL database: `CustomerDb`, `VehicleDb`, `DealershipDb`, `ResourceDb`, `AppointmentDb`, `NotificationDb`. No cross-database foreign keys. No service reads another service’s tables. EF Core entities stay inside one Infrastructure project.

Shared kernel: none. `BuildingBlocks.*` may share technical primitives (outbox row shape, correlation, clock abstraction). They must not share a `Customer` or `Appointment` domain model. `Contracts/IntegrationEvents` holds versioned message and HTTP DTO contracts only.

## 3. Context map

```mermaid
flowchart LR
  Client[Client]
  Gw[API Gateway]
  Appt[Appointment]
  Cust[Customer]
  Veh[Vehicle]
  Deal[Dealership]
  Res[Resource]
  Notif[Notification]
  Client --> Gw --> Appt
  Appt -->|sync ACL query| Cust
  Appt -->|sync ACL query| Veh
  Appt -->|sync ACL query| Deal
  Appt -->|sync reserve and confirm| Res
  Appt -->|AppointmentConfirmed event| Notif
```

Relationship types:

- Gateway → Appointment: customer/supplier, open host. Gateway is not upstream of the domain.
- Appointment → Customer, Vehicle, Dealership: customer/supplier. Appointment is the downstream consumer and translates responses through an anti-corruption layer. It stores ids, not their entities.
- Appointment → Resource: customer/supplier with a synchronous command (hold, confirm, release). Resource is the upstream consistency boundary for capacity.
- Appointment → Notification: published language. Notification is a downstream conformist. It does not call back into booking rules.

## 4. C4

### Context

```mermaid
flowchart TB
  Advisor[Service advisor]
  Customer[Customer]
  Admin[Admin]
  USS[Unified Service Scheduler]
  Mail[Mock email]
  Advisor --> USS
  Customer --> USS
  Admin --> USS
  USS --> Mail
```

### Containers

```mermaid
flowchart TB
  subgraph edge [Edge]
    Gw[YARP gateway]
  end
  subgraph svc [Services]
    Appt[Appointment API]
    Res[Resource API]
    Cust[Customer API]
    Veh[Vehicle API]
    Deal[Dealership API]
    Notif[Notification API]
  end
  subgraph data [Data and messaging]
    Pg[(PostgreSQL per service)]
    Redis[(Redis cache)]
    Rmq[RabbitMQ]
  end
  subgraph obs [Local observability]
    Otel[OTel collector]
    Graf[Grafana]
    Jaeger[Jaeger]
  end
  Gw --> Appt
  Appt --> Cust
  Appt --> Veh
  Appt --> Deal
  Appt --> Res
  Appt --> Pg
  Appt --> Redis
  Appt --> Rmq
  Res --> Pg
  Notif --> Rmq
  Notif --> Pg
  Appt --> Otel
  Otel --> Graf
  Otel --> Jaeger
```

### Appointment component (the only place with the saga)

```mermaid
flowchart TB
  Api[API controllers]
  Med[MediatR pipeline]
  Saga[AppointmentBookingSaga]
  Dom[Appointment aggregate]
  Acl[ACL clients]
  Out[Outbox]
  Api --> Med --> Saga
  Saga --> Dom
  Saga --> Acl
  Dom --> Out
```

Clean Architecture inside every service: `Domain` ← `Application` ← `Infrastructure` and `API`. Domain does not reference EF Core, HTTP, or MassTransit.

## 5. Resource reservation

Availability is not “GET slots, then book later”. The only way to take capacity is:

`POST /api/v1/resources/reservations`

In one PostgreSQL transaction the Resource service:

1. Loads the dealership’s technicians and bays that are candidates (qualifications, capabilities, schedule covering the whole interval, same dealership).
2. Inserts one reservation row in state `HELD` with both resource ids, the half-open interval, and `ExpiresAt`.
3. Relies on two exclusion constraints so a second transaction cannot hold an overlapping `HELD` or `CONFIRMED` interval for the same technician or the same bay.

Proposed exclusion (ResourceDb only):

- Interval is `tstzrange(start, end, '[)')`.
- Constraint applies where `status in ('HELD','CONFIRMED')` and `status <> 'HELD' or expires_at > now()`.
- Expired holds do not block. A background sweep or the next insert marks them `EXPIRED`. The constraint expression must ignore expired holds so a sweep delay cannot lock the diary forever. Implementation will use a partial exclusion constraint plus a predicate that treats `HELD` past `expires_at` as free. If PostgreSQL cannot express “now()” inside an exclusion constraint cleanly, the sweep updates `HELD` → `EXPIRED` before the insert, under the same transaction advisory lock per resource. That choice is ADR-004 and stays proposed.

Confirm (`POST .../confirm`) moves `HELD` → `CONFIRMED` only if the hold has not expired. Release moves `HELD` or `CONFIRMED` → `RELEASED`. Confirm and release are idempotent.

Redis may cache qualifications and capabilities. The reservation transaction reads PostgreSQL, not Redis.

## 6. Saga

`AppointmentBookingSaga` is an orchestration saga stored in `AppointmentDb`. It is not a workflow engine. Steps are code, and the persisted state is the step name plus the foreign ids.

| Step | Action | Compensation |
| --- | --- | --- |
| 1 | Validate customer exists | none |
| 2 | Validate vehicle is owned by that customer | none |
| 3 | Load service type: duration, requirements, hours | none |
| 4 | Reserve resources | Release reservation |
| 5 | Persist appointment as `Pending`, then `Confirmed` | Mark `Failed` if not yet confirmed; if a pending row exists, cancel it |
| 6 | Confirm reservation | Release reservation |
| 7 | Write `AppointmentConfirmed` to the outbox | none (see assumption A7) |

The HTTP request runs the saga in process. RabbitMQ is for the integration event after commit, not for the steps that must return a 201 or 409 to the caller. That keeps the assessment saga real without pretending six network hops are a single ACID transaction.

Consistency model:

- Inside ResourceDb, the hold is strongly consistent.
- Inside AppointmentDb, the appointment row and the outbox row commit together.
- Across services, consistency is saga plus compensation. There is no two-phase commit.
- Delivery to Notification is at-least-once. The inbox makes consumption idempotent.
- A crash after the hold and before confirm is recovered by the saga record: retry confirm, or release if the appointment row is absent or `Failed`.

Appointment states, separate from reservation states: `Pending`, `Confirmed`, `Cancelled`, `Completed`, `Failed`.

Illegal transitions: `Cancelled` or `Completed` or `Failed` cannot become `Completed`. `Completed` cannot become `Cancelled`. `Failed` is terminal.

## 7. Concurrency

| Threat | Protection |
| --- | --- |
| Two requests take the same technician or bay | Exclusion constraint in one transaction. The loser gets a unique-violation, mapped to HTTP 409. |
| Two requests use the same `Idempotency-Key` | Unique key on `(caller, key)` in AppointmentDb. The second request returns the first result. A different body for the same key returns 409. |
| Lost update on cancel vs complete | Appointment row version (`xmin` or a version column). |
| Redis says free, database says taken | Reservation never reads Redis. |
| Duplicate `AppointmentConfirmed` | Notification inbox unique on message id. |
| Saga retry after a successful hold | Reserve call sends the saga id as an idempotency key. Resource returns the existing `HELD` row. |

The mandatory test is many parallel bookings for one overlapping slot. Expected: one `HELD`/`CONFIRMED`, every other request 409, no second appointment, saga rows match the databases. That test has not been run. There is no code yet.

## 8. CQRS, messaging, cache

Appointment commands: `CreateAppointment`, `CancelAppointment`, `CompleteAppointment`. Queries: by id, list, by customer, by dealership, available slots. Available slots calls Resource; it is a query, not a reservation.

MediatR pipeline on commands: validation, logging, timing. The saga transaction covers the appointment write and the outbox insert. Validation failures never open a hold.

Integration events, versioned, persistent, with correlation and causation ids: `AppointmentRequested`, `AppointmentConfirmed`, `AppointmentCancelled`, `AppointmentCompleted`, `ResourceReserved`, `ResourceReservationFailed`, `ResourceReservationReleased`. Failed reserve is also returned synchronously; the event is for observers, not for the saga’s next step.

Outbox: MassTransit transactional outbox on the appointment (and resource) DbContext. Inbox: MassTransit inbox on Notification and any other consumer. Dead-letter queues after the retry policy. No exactly-once claim.

Cache-aside keys: `dealership:{id}:service-type:{id}`, technician qualifications, bay capabilities, customer and vehicle summaries. TTL is configuration. Invalidate on write. If Redis is down, read PostgreSQL. Stampede: short lock or probabilistic early expiry on the hottest service-type key only.

## 9. Patterns and where they earn their place

| Pattern | Where | Why this and not the alternative |
| --- | --- | --- |
| Repository + unit of work | Each Infrastructure project | EF Core `DbContext` is the unit of work. A second UoW framework would duplicate it. |
| Specification | Resource eligibility query | Keeps qualification, schedule, and dealership filters composable. A single SQL string would hide the rules. |
| Factory | `Appointment.Request`, `Reservation.Hold` | Aggregates are created valid or not at all. Public constructors would allow a confirmed appointment with no bay. |
| Strategy | Technician then bay selection | Deterministic default now; a later ranking rule swaps the strategy. Not used in Customer or Vehicle. |
| Chain of responsibility | Pre-hold validation | Customer, ownership, and service-config checks fail fast before any hold. One god validator would mix three ACLs. |
| Mediator + CQRS | Appointment Application | The brief requires command/query separation here. Other services use simple application services. |
| Decorator | MediatR behaviors | Logging and timing wrap handlers without sitting in the domain. |
| Adapter + ACL | HTTP clients in Appointment | Foreign DTOs never enter the Appointment domain. |
| Facade | `AppointmentBookingSaga` | Callers see one create operation. They do not call seven steps. |
| Observer | Domain events inside the service, then outbox | In-process handlers must not publish to the broker themselves. |
| State | Appointment lifecycle | Transition table rejects illegal moves. A bag of booleans would not. |
| Outbox / inbox | Infrastructure messaging | At-least-once is the broker contract. |
| Saga | Appointment Application | The alternative, a distributed transaction, is rejected. |
| Retry, timeout, circuit breaker | Polly on ACL HTTP calls | Transient faults only. The reserve call is idempotent so a retry is safe. A non-idempotent POST would not be retried. |
| Cache-aside | Infrastructure | Broker and database remain authoritative. |
| Idempotency-Key | Appointment API | Duplicate submits are a client behavior, not a domain event. |

## 10. API shape

Gateway exposes `/api/v1/...` and forwards. Appointment and Resource routes are the ones in the brief. Conflict is 409. Validation is 400 with Problem Details. Unknown ids from upstream are 404 or 422 as defined in the integration contract. Create requires `Idempotency-Key`.

## 11. Security

Development JWT bearer with roles `CUSTOMER`, `SERVICE_ADVISOR`, `ADMIN`. The permission matrix is assumption A3 until you accept it. Secrets are environment variables. Gateway rate-limits. Service-to-service calls on the compose network use a shared dev signing key. That is not a production identity design.

## 12. Assumptions awaiting acceptance

These are not requirements. QC marked them blocking. Phase 3 should not start until you accept or replace them.

| ID | Proposed default | If you reject it |
| --- | --- | --- |
| A1 | Hold TTL is 5 minutes, from ResourceDb `now()`. A confirm after expiry fails and the saga releases. | Set another TTL or an extend-while-saga-runs rule. |
| A2 | Technician qualifications and bay capabilities must each be a superset of the service type’s requirements. Empty requirements mean any on-shift resource at that dealership. | Partial match needs a scoring rule before coding selection. |
| A3 | Advisor and admin book any customer at the dealership. A customer books only their own vehicle. Advisor and admin cancel or complete. A customer may cancel their own confirmed visit. No cancellation window. | A different matrix changes the policies and the tests. |
| A4 | Cancel is allowed only from `Confirmed`, and it releases the reservation immediately. | A window or a fee is a new rule. |
| A5 | The client sends a UTC start instant. Hours and schedules are evaluated in the dealership IANA zone. Stored values are `timestamptz`. End is start plus the service-type duration. The client does not send duration. | Client-supplied duration would be a different invariant. |
| A6 | Reschedule, walk-in, no-show, and multi-bay jobs are out of scope. | Each one is a new saga path. |
| A7 | After the appointment is `Confirmed` and the reservation is `CONFIRMED`, a failed mock email does not compensate the visit. Notification retries. | Compensating a confirmed visit on mail failure would cancel real workshop work. |
| A8 | Overlap uses half-open intervals. Touching at the endpoint is allowed. Hours and schedules are part of the hold predicate. | A buffer minute or closed-hour clipping must be specified. |
| A9 | Selection is deterministic: lowest technician id among eligible, then lowest bay id. | A “best skill” ranking is a different strategy. |
| A10 | PostgreSQL `now()` on ResourceDb is the expiry clock. Skew tolerance is not a business window; nodes use NTP, and tests freeze time. | A distributed logical clock is unnecessary for this assessment. |

## 13. Implementation plan after approval

| Phase | Outcome | Stop if |
| --- | --- | --- |
| 3 | Solution, compose, Postgres, Redis, RabbitMQ, OTel, health | Compose does not become healthy |
| 4 | Domain models and unit tests for invariants | A lifecycle test fails |
| 5 | Reservation transaction, exclusion constraint, saga, idempotency | Concurrency fixture is flaky |
| 6 | MassTransit outbox, inbox, DLQ | Duplicate event creates a second notification |
| 7 | Controllers, JWT, Swagger | 409 and Problem Details drift |
| 8 | Testcontainers integration, architecture, contract, concurrency tests | Any of those fail |
| 9 | The remaining assessment documents | A diagram disagrees with the code |
| 10 | `docker compose up -d`, migrations, one success, one conflict, one cancel | A health check stays down |

Phase 3 is the next step. It needs your acceptance of this document, including A1–A10 or your replacements.
