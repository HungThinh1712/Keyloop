# Functional Decomposition — Unified Service Scheduler

## Artifact Header

| Field | Value |
| --- | --- |
| Project/Client | Keyloop Technical Assessment — Scenario A |
| Module/Process/Domain | Unified Service Scheduler |
| Artifact Purpose | Break the booking product into business capabilities, functions, and release slices without turning bounded contexts into the functional tree |
| Audience | Product owner, solution architect, delivery, QA |
| Source Inputs | Stakeholder brief, 2026-11-29. Vision and scope 0.1 (`working-artifacts/vision-scope/unified-service-scheduler/vision-scope.md`) |
| Version/Date | 0.1 / 2026-11-29 |
| Author/Reviewer | Senior Business Analyst (BA Agent) / not yet reviewed |
| Status | Draft |

Business objective carried forward: confirm a dealership service visit only when one qualified technician and one suitable bay at that dealership are reserved for the entire configured duration, with overlap impossible and a failed attempt compensated (OBJ-01–OBJ-04).

Target users: Customer, Service advisor, Admin.

This decomposition is business behavior. PostgreSQL, Redis, the gateway, and messaging appear only as notes on rules that change outcomes. They are not capabilities.

## 1. Boundaries

| | |
| --- | --- |
| In scope | Prerequisite checks, atomic reservation, appointment persistence, confirmation notice, conflict, expiry, compensation, legal cancel and complete |
| Out of scope | Real email, payments, parts, warranty, loan cars, UI, multi-bay, walk-in, no-show, reschedule, cross-dealership resources, gateway business rules, cache as availability authority |
| External actors | Authenticated caller (one of three roles), mock email destination, at-least-once message delivery |
| Organisational boundary | One requested dealership per booking. Resources from another dealership are not eligible. |

## 2. Context view

| Actors | Customer, Service advisor, Admin, clock (hold lifetime), message delivery (duplicate) |
| --- | --- |
| Inputs | Booking request: customer, vehicle, dealership, service type, requested date/time. Idempotency-Key on create. JWT role. Existing customer, VIN ownership, dealership service configuration, technician and bay facts. |
| Outputs | Confirmed appointment; conflict (HTTP 409) with no second appointment; validation/verification refusal with no hold; expired hold; failed booking after compensation; mock notification record; later, history reads |

## 3. Functional tree

```text
Unified Service Scheduler
  CAP-01 Establish that a request is bookable
    FN-01 Validate the booking request
      Feature F-01
      Data: customer, vehicle, dealership, service type, requested date/time, Idempotency-Key
      Rule BR-01. Past time: OQ-PAST. Time meaning: OQ-TZ.
    FN-02 Verify the customer
      Feature F-02
      Outcome: known customer, or stop with no hold
    FN-03 Verify vehicle ownership
      Feature F-03
      Outcome: VIN is owned by that customer, or stop with no hold
    FN-04 Verify dealership service configuration
      Feature F-04
      Outcome: duration and required capabilities for that service at that dealership
      Rule: caller does not supply duration (A-DURATION). Hours gate: OQ-HOURS / C-02.
  CAP-02 Promise workshop resources
    FN-05 Select and atomically reserve one technician and one bay
      Feature F-05
      Not a standalone "GET availability then book"
      Rules BR-02–BR-05, BR-08. Match: OQ-QUAL / A-QUAL. Choice among pairs: OQ-SELECT / A-SELECT. Cardinality: A-BAY.
    FN-06 Refuse an overlap
      Feature F-06, F-12
      Includes simultaneous requests and partial-interval overlap
      Durable store wins over cache (note, not a function)
      Back-to-back boundary: OQ-EDGE / A-EDGE
    FN-07 Expire an unconfirmed hold
      Feature F-08
      Example lifetime 5 minutes (A-HOLD, OQ-HOLD)
  CAP-03 Commit and unwind the visit
    FN-08 Persist and confirm the appointment
      Features F-07, F-08, F-11, F-15
      Order: reserve → persist → confirm reservation → publish confirmation → mock notice
    FN-09 Compensate a failed booking
      Feature F-10
      Release reservation, cancel pending appointment, mark booking failed
      Duplicate delivery must not undo a confirmed visit or create a second one
    FN-10 Cancel a visit
      Feature F-09
      Window: OQ-CANCEL / A-CANCEL. Actor: OQ-WHO.
    FN-11 Complete a visit
      Feature F-09
      Illegal transitions rejected. Actor: OQ-WHO.
  CAP-04 Explain what happened
    FN-12 Read appointment history
      Feature F-16 Should / later
    FN-13 Read notification history
      Feature F-16 Should / later
  Cross-cutting notes (not capabilities)
    Access: JWT and roles CUSTOMER, SERVICE_ADVISOR, ADMIN. Matrix is OQ-WHO. Missing token: A-AUTH.
    Time storage: UTC plus dealership zone. Rules: OQ-TZ.
    Entry point applies no booking rules.
```

## 4. Decomposition table

| ID | Level | Parent | Name | Actor/system | Trigger | Input | Output | Rule / data notes | Priority | Open question |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| OBJ-01 | Outcome | — | Confirm only a performable visit | Dealership | Booking request | Request + master facts | Confirmed appointment or refusal | Both resources, full duration, same dealership | Must | OQ-QUAL, OQ-TZ |
| OBJ-02 | Outcome | — | No double booking | Dealership | Overlapping or simultaneous requests | Two attempts | One confirmation and one conflict | HTTP 409; durable authority | Must | OQ-EDGE |
| OBJ-03 | Outcome | — | No orphan hold or live appointment | Dealership | Failure or expiry before confirm | In-flight booking | Released reservation, cancelled pending appointment, failed booking | Saga compensations; at-least-once | Must | OQ-HOLD, OQ-NOTIFY, OQ-STATES |
| OBJ-04 | Outcome | — | Honest lifecycle | Advisor / customer | Cancel, complete, or illegal move | Existing appointment | New legal state or rejection | Confirm, cancel, complete | Must | OQ-WHO, OQ-CANCEL, OQ-STATES |
| CAP-01 | Capability | OBJ-01 | Establish that a request is bookable | Caller | Request submitted | Request | Bookable facts or a refusal before any hold | Checks run in brief order; failure stops the flow | Must | OQ-PAST, OQ-HOURS |
| CAP-02 | Capability | OBJ-01, OBJ-02 | Promise workshop resources | Resource function | Bookable request | Duration, requirements, interval, dealership | Both resources HELD, or conflict, with neither left held | Atomic; not check-then-book | Must | OQ-QUAL, OQ-SELECT, OQ-BAY |
| CAP-03 | Capability | OBJ-01, OBJ-03, OBJ-04 | Commit and unwind the visit | Appointment function | Hold succeeded, or later lifecycle action, or failure | Reservation + request | Confirmed appointment, failed booking, cancelled, or completed | Idempotency-Key; compensation trio | Must | OQ-STATES, OQ-IDEM |
| CAP-04 | Capability | OBJ-04 | Explain what happened | Advisor / admin | After an attempt | Appointment or notice id | Ordered history | Contents not specified | Should | OQ-HIST |
| FN-01 | Function | CAP-01 | Validate the booking request | System | Request received | Five business fields + key | Accepted shape or rejection; no hold | Missing any named field stops the flow | Must | OQ-PAST, OQ-TZ, OQ-HTTP |
| FN-02 | Function | CAP-01 | Verify the customer | System | Shape valid | Customer identity | Customer verified or stop | No resource change | Must | — |
| FN-03 | Function | CAP-01 | Verify vehicle ownership | System | Customer verified | VIN + customer | Ownership confirmed or stop | Ownership change after confirm does not rewrite the visit (A-OWNER) | Must | — |
| FN-04 | Function | CAP-01 | Verify dealership service configuration | System | Ownership confirmed | Dealership + service type | Duration and requirements, or stop | Duration from configuration (A-DURATION) | Must | OQ-HOURS, OQ-BUFFER, OQ-TZ |
| FN-05 | Function | CAP-02 | Atomically reserve technician and bay | System | Configuration known | Interval, dealership, requirements | HELD pair or no hold | Entire duration; same dealership; satisfy requirements | Must | OQ-QUAL, OQ-SELECT |
| FN-06 | Function | CAP-02 | Refuse an overlap | System | Reservation attempted | Existing HELD or CONFIRMED use | HTTP 409; no new confirmed appointment | Simultaneous attempts included; cache ignored for the decision | Must | OQ-EDGE |
| FN-07 | Function | CAP-02 | Expire an unconfirmed hold | Clock | Hold lifetime elapsed before confirm | HELD reservation | EXPIRED and capacity available | Example 5 minutes | Must | OQ-HOLD |
| FN-08 | Function | CAP-03 | Persist and confirm the appointment | System | Hold acquired | Held pair + request | Appointment linked to all five parties; reservation CONFIRMED; confirmation published; mock notice recorded | Idempotent create | Must | OQ-IDEM, OQ-NOTIFY |
| FN-09 | Function | CAP-03 | Compensate a failed booking | System | Failure after hold or pending persist, or expiry | In-flight booking | RELEASED or EXPIRED, pending appointment cancelled, booking failed | Duplicate message is safe | Must | OQ-STATES |
| FN-10 | Function | CAP-03 | Cancel a visit | Permitted actor | Cancel requested | Confirmed appointment | CANCELLED, or rejection | No window under A-CANCEL | Must | OQ-CANCEL, OQ-WHO |
| FN-11 | Function | CAP-03 | Complete a visit | Permitted actor | Complete requested | Confirmed appointment | COMPLETED, or rejection | Cannot complete cancelled, failed, or pending | Must | OQ-WHO, OQ-STATES |
| FN-12 | Function | CAP-04 | Read appointment history | Permitted actor | History requested | Appointment | Ordered outcomes | Not required to prove first booking | Should | OQ-HIST, OQ-WHO |
| FN-13 | Function | CAP-04 | Read notification history | Permitted actor | History requested | Booking / notice | Mock notice outcomes | Real email is out of scope | Should | OQ-HIST |

## 5. Story map

Backbone is the customer and advisor journey. Depth is release. Story IDs are specified in the user-story artifact and repeated here so the slice stays stable.

| Backbone step | Activity / function | MVP slice | Later slice | Notes / dependencies |
| --- | --- | --- | --- | --- |
| 1. Ask | FN-01–FN-04 | US-01 Verify booking prerequisites | — | Supporting lookups. No hold on failure. Depends on A-SEED data. |
| 2. Promise | FN-05–FN-06, FN-08 | US-02 Reserve and confirm an appointment | — | Vertical happy path including mock notice and same-key replay |
| 2. Promise | FN-06 | US-03 Prevent overlapping bookings | — | Conflict and races, including cache disagreement |
| 2. Promise | FN-07, FN-09 | US-04 Expire a hold and compensate a failed booking | — | Exception path. Depends on US-02 states. |
| 3. Manage | FN-10, FN-11 | US-05 Cancel or complete an appointment | Reschedule, no-show, walk-in stay out (OQ-RESCHED, OQ-NOSHOW, OQ-WALK) | State machine is Must. Window and actor stay open. |
| 4. Explain | FN-12, FN-13 | — | US-06 Read appointment and notification history | Should. Not MVP. |

Slices rejected as too horizontal: a story per database, a story per bounded context, a public “check availability” API used as the booking step, and separate stories for technician versus bay. Technician and bay succeed or fail together.

## 6. Completeness check

| Check | Result |
| --- | --- |
| Main path | FN-01 → FN-04 → FN-05 → FN-08 |
| Alternate path | Already-free resources: US-02. History: later. |
| Exception path | Unknown customer, ownership mismatch, unknown service, wrong dealership, ineligible resource, overlap, expiry, crash after hold, duplicate message, illegal transition |
| Create / read / update | Create appointment and reservation. Read is the lookups (MVP) and history (later). Update is confirm, cancel, complete, release, expire. No delete of a confirmed visit was requested. |
| Permission | Roles named. Matrix open. A-AUTH rejects an unauthenticated caller. |
| Audit | History is Should. In-flight outcome must still be explainable (confirmed, conflict, expired, failed). |
| Import / export / report | None requested |
| Notification | Mock email after publish. Failure policy is A-NOTIFY / OQ-NOTIFY. |
| Integration handoff | Mock mail and at-least-once messages. No external DMS. |
| Configuration / master data | Service duration, requirements, hours, qualifications, schedules, bay capabilities. Admin maintenance UI is not a MVP slice (A-SEED). |
| Operational support | Compensation and expiry. No separate ops console. |

## 7. Priority, dependencies, risks

MVP is US-01 through US-05. Critical path: US-01 → US-02 → US-03 and US-04 in either order after US-02’s state vocabulary → US-05. US-06 waits.

Open questions inherited unchanged from the vision: OQ-TZ, OQ-WHO, OQ-CANCEL, OQ-QUAL, OQ-BAY, OQ-WALK, OQ-NOSHOW, OQ-RESCHED, plus OQ-HOLD, OQ-SELECT, OQ-STATES, OQ-IDEM, OQ-HOURS, OQ-EDGE, OQ-NOTIFY. The architect does not close them in the component design.

Traceability: every function maps to a feature ID in the vision and to a story in the map above. No function is an orphan. Stack constraints CSTR-01–CSTR-13 are delivery constraints, not extra functions.
