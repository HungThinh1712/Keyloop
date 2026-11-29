# Vision and Scope — Unified Service Scheduler

## Artifact Header

| Field | Value |
| --- | --- |
| Project/Client | Keyloop Technical Assessment — Scenario A |
| Module/Process/Domain | Unified Service Scheduler (automotive dealership service appointments) |
| Artifact Purpose | Align stakeholders on the business problem, product boundary, MoSCoW scope, assumptions, and decisions that must be made before solution design |
| Audience | Sponsor, product owner, business SME, solution architect, delivery manager, QA |
| Source Inputs | Stakeholder brief, 2026-11-29 (this engagement). Repository check: scaffold only (`AGENTS.md`, NashTech skills, Spec Kit). No application source, SRS, or prior backlog. |
| Version/Date | 0.1 / 2026-11-29 |
| Author/Reviewer | Senior Business Analyst (BA Agent) / not yet reviewed |
| Status | Draft |

This is a greenfield vision. It is not an acceptance-test specification. Detailed behavior is in the functional decomposition, the TO-BE booking process, and the user stories.

## Source inventory

| Document | Date | Owner | Reliability for this product | Use |
| --- | --- | --- | --- | --- |
| Stakeholder brief, Scenario A | 2026-11-29 | Stakeholder (this engagement) | High — named source of truth | All product statements below |
| `AGENTS.md` | Scaffold template | Project setup | Low for product scope — placeholders say architecture, database, and tests are still open | Context only. Conflicts with the brief are listed in the appendix. |
| `.specify/memory/constitution.md` | Spec Kit template | Project setup | Not a product decision | Not used as requirements |
| Application source | — | — | Missing | No current-state behavior to reconstruct |

Market research supplied with the brief: none. This document does not estimate market size.

## 1. Introduction

### Purpose

Describe what the Unified Service Scheduler is for, who it serves, and what is inside the first release, so architecture and delivery do not invent a different product or close open business rules in design.

### Document scope

Business vision, users, capability boundary, feature priority, assumptions, constraints, risks, and open decisions. Bounded contexts named by the stakeholder are treated as scope constraints. This document does not design services, APIs, or data schemas.

### References

- Functional decomposition: `working-artifacts/functional-decomposition/unified-service-scheduler/`
- TO-BE booking process: `working-artifacts/diagrams/unified-service-scheduler/`
- User stories: `working-artifacts/user-stories/unified-service-scheduler/`

## 2. Positioning

### Business opportunity

Dealership service scheduling fails when a visit is promised without both a qualified technician and a suitable bay for the whole visit. The opportunity in this assessment is a single booking capability that will not confirm an appointment unless both resources, at the requested dealership, are reserved together for the configured service duration, including when two requests arrive together.

No commercial market sizing was provided. Addressable-market figures are intentionally omitted.

### Problem statement

| | |
| --- | --- |
| Problem | A service appointment can be recorded even though the technician, the bay, or both are missing, unqualified, at the wrong dealership, or already taken for part of the visit. Separate “check then book” steps allow two simultaneous requests to take the same resource. |
| Affected stakeholders | Customer (missed or invalid visit), service advisor (cannot trust the diary), admin (cannot rely on resource and service setup), dealership (double-booked workshop). |
| Impact | Overlapping bookings, appointments that cannot be performed, and manual repair of the diary. Impact is qualitative only; no volume or cost baseline was provided. |
| Successful-solution benefit | A confirmed appointment always names the customer, vehicle, technician, bay, and service type, and both resources were free and eligible for the entire duration at that dealership. A conflicting request does not create a second confirmed appointment. A booking that fails in flight does not leave a held resource or a live appointment behind. |

### Product position

| | |
| --- | --- |
| Target customer | An automotive dealership workshop scheduling its service appointments, used by the customer, the service advisor, and an admin. |
| Need | Book a service visit only when a qualified technician and a suitable bay at that dealership are held for the whole configured duration. |
| Key benefit | One confirmed appointment, no overlap, including under simultaneous requests. |
| Alternative | Informal diary, or a scheduler that checks availability and books as two steps. Neither alternative is a measured competitor study. |
| Differentiation (scenario, not a market claim) | Confirmation is refused unless technician and bay are reserved atomically for the full duration. Availability decisions use the durable store, not the cache. |

Build versus buy versus partner: the brief is an assessment scenario that asks for this product. A buy-or-partner option was not offered. No vendor evaluation was performed.

### Business objectives and success measures

Measures are binary business outcomes. No revenue, volume, or latency targets were supplied, and none are invented here.

| ID | Objective | Success measure | Evidence |
| --- | --- | --- | --- |
| OBJ-01 | Confirm a visit only when it can be performed | Every confirmed appointment has one technician and one bay at the requested dealership, both eligible, for the whole service duration | Stakeholder brief |
| OBJ-02 | Make double-booking impossible | Two overlapping requests for the same resource produce one confirmed appointment and one conflict | Stakeholder brief |
| OBJ-03 | Leave no orphan hold or live appointment after failure | A booking that does not finish releases the reservation, cancels any pending appointment, and is marked failed | Stakeholder brief |
| OBJ-04 | Keep the appointment lifecycle honest | Confirm, cancel, and complete follow allowed transitions; any other transition is rejected and does not change the appointment | Stakeholder brief |

## 3. Stakeholder and user description

### Market and domain demographics

Not available. The domain is automotive dealership aftersales service appointments. No demographic, dealer-count, or competitor-share data was in the brief or the repository. Public category awareness (dealer service scheduling exists inside dealer-management products) is not evidence for this scenario and is not used as a requirement.

### Stakeholders

| Stakeholder | Represents | Responsibilities | Decision rights |
| --- | --- | --- | --- |
| Customer | Vehicle owner requesting service | Submit a booking request for a customer, vehicle, dealership, service type, and date/time | Who a customer may book for is **not** decided (OQ-WHO) |
| Service advisor | Dealership staff | Same booking request on behalf of workshop operations; later cancel or complete where permitted | Same open decision (OQ-WHO) |
| Admin | Configuration and oversight | Dealership service setup is in the dealership context; admin authority is not specified beyond the role name | OQ-WHO |
| Product owner / stakeholder | Scenario brief | Accept scope and close open questions | Owns every open question in section 9 |
| Solution architect | Downstream design | Design within constraints; must not close section 9 questions inside architecture | No authority to decide section 9 |
| QA | Acceptance | Prove confirmed rules and keep blocked rules visible | Does not invent expected results for open questions |

### User profiles

| User | Technical background | Responsibilities in this product | Success looks like | Pain |
| --- | --- | --- | --- | --- |
| Customer | Not stated. No channel or device was specified. | Request a service appointment | A confirmation that names the visit, or a clear refusal that does not hold a bay or technician | A promised slot that the workshop cannot staff or house |
| Service advisor | Not stated | Request an appointment and move a confirmed visit through cancel or complete | The diary matches workshop reality, including when two requests race | Overlapping bookings and appointments stuck after a failed attempt |
| Admin | Not stated | Named role. Exact duties are open. | Service types, durations, and requirements used at booking match what the workshop offers | Bookings evaluated against stale or wrong service rules |

### User environment

| Topic | What is known | What is not known |
| --- | --- | --- |
| Task cycle | Request → checks → atomic hold → appointment → confirmation → mock notice. Later: cancel or complete. | How often, peak concurrency, and typical duration values |
| Volume | Not stated | No peak, no dealer count |
| Devices and locations | Not stated. No UI was requested. | Desktop, phone, or advisor desk |
| Current systems | Repository has no application. No incumbent scheduler was described. | AS-IS dealer process |
| Integrations | Mock email only. Messaging is at-least-once. No external DMS, OEM, or payment interface was named. | — |
| Time | Store instants in UTC and respect dealership time zones | The conversion and hours rules (OQ-TZ, OQ-HOURS) |

## 4. Product overview

### Context

Actors send a booking request through an entry point that must not apply booking rules. The product then checks the customer, the vehicle ownership, and the dealership service, reserves a technician and a bay together, stores the appointment, confirms the hold, and records a mock confirmation. PostgreSQL is the authority for whether a resource is free. Redis may cache, and a stale cache must not create an overlap. RabbitMQ-style messaging is a delivery constraint (at-least-once), not a business capability.

```text
Customer / Service advisor / Admin
        |  booking request (JWT role)
        v
Entry point (no booking rules)
        |
        +--> Customer facts
        +--> Vehicle and ownership (VIN)
        +--> Dealership hours, service types, duration, requirements
        +--> Technicians, qualifications, schedules, bays, capabilities, atomic reservation
        +--> Appointment, lifecycle, history
        +--> Mock email and notification history
        |
        v
Confirmed appointment  OR  conflict  OR  failed booking with compensation
```

### Boundaries the stakeholder already fixed

These are scope constraints. They are not a design to implement in this phase.

| Boundary | Business responsibility | Explicit limit |
| --- | --- | --- |
| API Gateway (YARP) | Entry | No business logic |
| Customer | Who the customer is | Verification before booking continues |
| Vehicle | VIN and ownership | Ownership must match the customer on the request |
| Dealership | Hours, service types, duration, requirements | Duration and required capabilities come from this configuration |
| Resource Management | Technicians, qualifications, schedules, bays, capabilities | Reservation is atomic; not “read availability, then book” |
| Appointment | Core booking, lifecycle, history | Links customer, vehicle, technician, bay, and service type |
| Notification | Mock email and history | Not a live email product |

### External interfaces

| Interface | Role | Notes |
| --- | --- | --- |
| Caller | Submits the booking request and idempotency key | Contract fields are fixed; protocol details beyond HTTP 409 for conflict are not |
| Mock email | Receives the confirmation content | No real provider |
| Durable availability store | Decides overlap | PostgreSQL, per the brief |
| Cache | Optional read model | Redis. Not authoritative |
| Message transport | At-least-once publication and consumption | Duplicate delivery is in scope as a business risk |

### Key data domains

| Domain | Business facts required |
| --- | --- |
| Customer | Identity sufficient to verify the person on the request |
| Vehicle | VIN and ownership by a customer |
| Dealership | Identity, time zone, hours, service types |
| Service type | Duration and requirements, as configured for that dealership |
| Technician | Dealership, qualifications, schedule |
| Service bay | Dealership, capabilities, availability |
| Reservation | HELD, CONFIRMED, RELEASED, EXPIRED; tied to the resources and the interval |
| Appointment | Customer, vehicle, technician, bay, service type; lifecycle |
| Notification | Mock send and a history of it |
| Identity | JWT; roles CUSTOMER, SERVICE_ADVISOR, ADMIN |

## 5. Product features

Priority uses MoSCoW. Source is the 2026-11-29 brief unless marked inferred.

| ID | Feature | Description | End-user benefit | Priority | Source | Confidence |
| --- | --- | --- | --- | --- | --- | --- |
| F-01 | Booking request | A request names customer, vehicle, dealership, service type, and requested date/time | The visit is specific enough to check | Must | Brief | Confirmed |
| F-02 | Customer verification | The customer is verified before resources are held | No hold for an unknown customer | Must | Brief flow | Confirmed |
| F-03 | Ownership verification | The vehicle (VIN) is owned by that customer | The visit is for the right vehicle | Must | Brief flow | Confirmed |
| F-04 | Service configuration check | Duration and required capabilities come from the dealership’s service type | The workshop is booked for the real job, not a caller-supplied length | Must | Brief flow | Confirmed |
| F-05 | Atomic resource reservation | One qualified technician and one suitable bay are reserved together for the entire duration, both at the requested dealership, both satisfying the service requirements | The promise is staffable and houseable | Must | Brief | Confirmed. Match policy open (OQ-QUAL). |
| F-06 | Overlap prevention | Overlapping bookings cannot be stored, including when requests are simultaneous | The diary does not double-book | Must | Brief | Confirmed |
| F-07 | Appointment record | Persist the link among customer, vehicle, technician, bay, and service type | One record is the visit | Must | Brief | Confirmed |
| F-08 | Reservation lifecycle | States HELD, CONFIRMED, RELEASED, EXPIRED. Unconfirmed hold expires (example given: 5 minutes). | Capacity returns if confirmation never happens | Must | Brief | Confirmed. TTL value open (OQ-HOLD). |
| F-09 | Appointment lifecycle | Confirm, cancel, and complete. Illegal transitions are rejected. | Staff can close or cancel a real visit and cannot corrupt history | Must | Brief | Confirmed. Full state list conflicts with the saga; see C-01. |
| F-10 | Booking compensation | On failure: release reservation, cancel pending appointment, mark booking failed | A crash does not leave a ghost booking | Must | Brief | Confirmed |
| F-11 | Idempotent creation | Appointment creation carries an Idempotency-Key | A retry does not create a second visit | Must | Brief | Confirmed. Different payload for the same key is open (OQ-IDEM). |
| F-12 | Conflict response | Booking conflict is HTTP 409 | The caller can tell a clash from a bad request | Must | Brief | Confirmed |
| F-13 | Authenticated roles | CUSTOMER, SERVICE_ADVISOR, ADMIN via JWT | Only identified roles participate | Must | Brief | Confirmed. Permission matrix open (OQ-WHO). |
| F-14 | Time handling | UTC storage with dealership time zones | Visits are not stored as ambiguous local clocks | Must | Brief | Confirmed. Interpretation rules open (OQ-TZ). |
| F-15 | Confirmation notice | After confirmation is published, record a mock email | The customer path includes a notice without a real mail vendor | Must | Brief | Confirmed |
| F-16 | Histories | Appointment history and notification history | Advisors can see what happened | Should | Context names | Confirmed as capability names. Contents of “history” are thin (OQ-HIST). |
| F-17 | Prerequisite lookups | Read customer, ownership, and dealership service facts as part of booking | Callers learn why a request cannot proceed, before any hold | Must | Brief flow | Confirmed |

Each feature maps to OBJ-01, OBJ-02, OBJ-03, or OBJ-04. F-16 supports operational trust in OBJ-01 and OBJ-04 and is not required to prove the first confirmed booking.

## 6. Scope

### In scope

- The booking flow in the brief, in that order, for one technician and one bay.
- Refusal when customer, ownership, service configuration, dealership membership, eligibility, or overlap fails.
- Simultaneous requests.
- Reservation states, hold expiry, appointment confirm / cancel / complete, illegal transitions, and saga compensation.
- Idempotency-Key on appointment creation.
- JWT and the three named roles, without inventing the permission matrix.
- UTC persistence and retention of the dealership time zone.
- Mock notification and the fact of notification history.
- PostgreSQL as the availability authority and Redis as cache only.
- At-least-once message handling as a business requirement: a duplicate must not create a second confirmed appointment.

### Out of scope

| Item | Why it is out |
| --- | --- |
| Real email, SMS, push, reminders | Notification is a mock email |
| Payments, parts, warranty, recalls, loaner cars, quotes, invoicing | Not in the brief |
| Optimised dispatch, load balancing, skill ranking, travel time | No selection policy was given; see OQ-SELECT and OQ-BUFFER |
| Multi-bay or multi-technician jobs | Wording is singular; OQ-BAY must be closed before this enters scope |
| Walk-in appointments with no requested date/time | Request always includes date/time; OQ-WALK |
| No-show handling | No such transition; OQ-NOSHOW |
| Reschedule as its own outcome | OQ-RESCHED. Cancel plus a new booking is not automatically a reschedule feature. |
| Customer-facing UI, advisor UI, admin UI | No screen was specified |
| Sharing a technician or bay across dealerships | Resources must belong to the requested dealership |
| Gateway business rules | Explicitly forbidden |
| Using Redis as the availability authority | Explicitly forbidden |
| Check-availability then book as two steps | Explicitly forbidden |
| Market-sizing model, pricing, packaging | No evidence |
| Production hosting design, infrastructure, and code | Phase 1 is requirements only. Stack items are constraints, not a design. |

### Release phasing

| Release | Outcome | Features |
| --- | --- | --- |
| MVP | A caller can be refused before a hold, or receive one confirmed appointment that survived conflict, expiry, and failure compensation, then cancel or complete it legally | F-01–F-15, F-17. F-13 and F-14 only to the level the open questions allow. |
| Later | Read appointment and notification history | F-16 |
| Not in this product until a stakeholder decision | Reschedule, walk-in, no-show, multi-bay, partial qualification, cancellation window, cross-person booking | Open questions in section 9 |

### Precedence

1. Overlap impossibility and atomic reservation outrank cache freshness and convenience reads.
2. A failed in-flight booking outranks keeping a partial appointment.
3. Named lifecycle transitions outrank extra states invented for convenience, except where C-01 shows the brief already requires pending and failed outcomes.
4. Stakeholder decisions outrank architect assumptions.

## 7. Assumptions, dependencies, constraints, risks

### Assumptions

Each assumption has an owner who must confirm or replace it. None of these authorise the architect to treat the question as closed.

| ID | Assumption (working, unconfirmed) | Validation path | Owner |
| --- | --- | --- | --- |
| A-QUAL | Until OQ-QUAL is decided, a resource is eligible only when it has every required capability (extra capabilities are allowed; any missing required capability fails). Partial match is not accepted under this assumption. | Stakeholder decision | Product owner |
| A-BAY | An appointment holds exactly one bay and one technician. | Confirm OQ-BAY stays out | Product owner |
| A-SELECT | Any eligible technician/bay pair is acceptable. No ranking. | OQ-SELECT | Product owner |
| A-HOLD | The example hold lifetime of 5 minutes is the default used in acceptance until a different TTL is set. | OQ-HOLD | Product owner |
| A-HOURS | The requested interval must fall inside published dealership hours. The brief names hours but does not put them in the booking-step list (C-02). | OQ-HOURS | Product owner |
| A-CANCEL | Cancel is allowed from a confirmed appointment with no time window and no fee, once the actor is allowed. | OQ-CANCEL | Product owner |
| A-AUTH | A booking or lookup without a valid JWT is rejected and creates no hold and no appointment. | Security confirmation | Product owner |
| A-NOTIFY | If the mock notice fails after confirmation has been published, the appointment stays confirmed and the notice is retried. Compensation does not undo a confirmed visit because of the notice. | OQ-NOTIFY | Product owner |
| A-STATES | Working labels only, to talk about C-01: pending (held, not confirmed), confirmed, cancelled, completed, failed. Not an approved state model. | OQ-STATES | Product owner |
| A-DURATION | The caller cannot override configured duration. No buffer is added. | OQ-BUFFER | Product owner |
| A-EDGE | The slot end is exclusive, so a visit that starts when another ends is not an overlap. | OQ-EDGE | Product owner |
| A-OWNER | Ownership is checked inside the booking attempt. A later ownership change does not rewrite a confirmed appointment. | Product owner confirmation | Product owner |
| A-SEED | MVP can assume customer, vehicle, dealership, and resource facts already exist so lookups and booking can be proven. Full master-data administration is not required to prove the booking. | Delivery planning | Product owner |
| A-HIST | “History” means an ordered record of booking and notification outcomes, not analytics. | OQ-HIST | Product owner |
| A-MARKET | No market-size claim is required for this assessment. | Already true | Product owner |

### Dependencies

| ID | Dependency | Needed for | Owner |
| --- | --- | --- | --- |
| D-01 | Customer, vehicle ownership, dealership service, technician, and bay facts exist before a booking attempt | F-02–F-05 | Delivery (data setup), under A-SEED |
| D-02 | Stakeholder answers in section 9 | Sprint-ready permission, time, eligibility, and lifecycle stories | Product owner |
| D-03 | Durable store enforces non-overlap even when the cache is stale or wrong | OBJ-02 | Architect implements; BA does not design it |
| D-04 | Message delivery may duplicate | OBJ-03, F-11 | Architect implements idempotent handling |

### Constraints

Recorded only. Not a design.

| ID | Constraint |
| --- | --- |
| CSTR-01 | C# 14, .NET 10, ASP.NET Core, EF Core |
| CSTR-02 | PostgreSQL per service is the availability source of truth |
| CSTR-03 | Redis is cache only |
| CSTR-04 | RabbitMQ and MassTransit; outbox/inbox; at-least-once messaging |
| CSTR-05 | Docker Compose for the runtime the assessment expects |
| CSTR-06 | xUnit, FluentAssertions, Testcontainers |
| CSTR-07 | OpenTelemetry and Serilog |
| CSTR-08 | API Gateway is YARP and contains no business logic |
| CSTR-09 | HTTP 409 on booking conflict |
| CSTR-10 | Idempotency-Key on appointment creation |
| CSTR-11 | JWT; roles CUSTOMER, SERVICE_ADVISOR, ADMIN |
| CSTR-12 | UTC storage with dealership time zones |
| CSTR-13 | Phase 1 produces no application code |

### Risks

| ID | Risk | Why it matters |
| --- | --- | --- |
| R-01 | Architect closes OQ-TZ, OQ-WHO, OQ-CANCEL, OQ-QUAL, OQ-BAY, OQ-WALK, OQ-NOSHOW, or OQ-RESCHED inside design | The built product would answer a business question the stakeholder reserved |
| R-02 | Hold expiry is treated as a shopping-cart feature, or ignored because the happy path confirms immediately | The brief requires HELD and EXPIRED even though the happy path confirms in the same flow |
| R-03 | Availability is served from Redis | Overlap becomes possible despite OBJ-02 |
| R-04 | Idempotency covers only the HTTP create, not duplicate messages | At-least-once delivery creates a second visit |
| R-05 | Appointment states are invented differently by each context | Cancel, complete, compensation, and expiry disagree (C-01) |
| R-06 | Hours are silently added or silently ignored | C-02 |
| R-07 | AGENTS.md placeholders are followed instead of the brief | Wrong stack or a generic scaffold product |

## 8. Other requirements

| Theme | Requirement level statement |
| --- | --- |
| Documentation | Phase 1 artifacts are the business contract. No API specification is written here. |
| Licensing | Not discussed. |
| Migration | No legacy appointments to migrate. |
| Security and privacy | JWT and three roles are required. The permission matrix is open. The brief does not state a privacy regulation; do not invent a compliance regime. Do not log secrets in stories as an implementation task; that belongs to delivery standards. |
| Standards | HTTP 409 is the only mandated status code. |
| Reporting | No management report was requested. History (F-16) is Should. |
| Support | A booking attempt must be explainable after the fact as confirmed, conflict, expired, or failed with compensation. Tooling is a stack constraint (CSTR-07), not a separate product feature. |
| Audit | Appointment history is the business audit of the visit. Its event list is OQ-HIST. |

## 9. Open questions and decisions needed

The architect must not silently decide these. Stories may cite a working assumption; the assumption is not a decision.

| ID | Decision needed | Why it cannot be guessed | Blocks | Priority |
| --- | --- | --- | --- | --- |
| OQ-TZ | How is the requested date/time interpreted in the dealership time zone? Is the input local wall time or UTC? How are DST gaps and overlaps handled? Are hours compared in local time? | Two clocks book different slots | F-14, booking interval | Critical |
| OQ-WHO | Who may book, cancel, and complete for whom, and at which dealership? Customer for self only? Advisor for any customer at their dealership? Admin across dealerships? | The three role names have no matrix | F-13, lifecycle | Critical |
| OQ-CANCEL | Is there a cancellation window, a fee, or a notice? | A window changes whether cancel succeeds | F-09 | Critical |
| OQ-QUAL | Must eligibility be a full match, a superset, or is a partial qualification/capability match enough? | Changes who can be reserved | F-05 | Critical |
| OQ-BAY | Are multi-bay jobs in scope? | Changes how many resources an appointment holds | Scope | Critical |
| OQ-WALK | Are walk-ins in scope? | The request always has a date/time today | Scope | High |
| OQ-NOSHOW | Are no-shows a lifecycle outcome? | Adds a state and a timer the brief does not name | F-09 | High |
| OQ-RESCHED | Is reschedule in scope, or only cancel and a new booking? | A move can overlap the old hold | Scope | Critical |
| OQ-HOLD | Is 5 minutes the required hold lifetime or only an example? | Expiry acceptance | F-08 | High |
| OQ-SELECT | When several technician/bay pairs qualify, which pair is chosen? | Test oracle and fairness | F-05 | High |
| OQ-STATES | What is the appointment state set, given confirm/cancel/complete plus pending and failed from the saga, plus reservation states? | Illegal-transition tests | F-08, F-09, F-10 | Critical |
| OQ-IDEM | What happens when the same Idempotency-Key is reused with a different body? What is returned for a replayed conflict? | Retry safety | F-11 | High |
| OQ-PAST | May the requested time be in the past? | Validation | F-01 | Medium |
| OQ-BUFFER | Are buffers included in the duration? | Interval length | F-04 | Medium |
| OQ-HOURS | Are dealership hours a booking gate? What is a closed day or a break? Is a miss a validation error or a conflict? | C-02 | F-04 | Critical |
| OQ-EDGE | Is the end instant exclusive? | False overlap on back-to-back visits | F-06 | High |
| OQ-NOTIFY | Does mock-notice failure after publish leave the appointment confirmed? | Compensation boundary | F-10, F-15 | High |
| OQ-HIST | Which events are appointment history and notification history, and for how long? | F-16 content | F-16 | Medium |
| OQ-HTTP | Which status codes apply to validation and authorisation failures? 409 is reserved for booking conflict. | Caller handling | F-12 | Medium |

Placement of the saga among business contexts is an architecture choice. It is not in the list above. The gateway must not own it. The observable outcomes (release, cancel pending, mark failed) are already required.

## 10. Appendix

### Requirement conflicts

| ID | Conflict | Evidence | Proposed handling | Confidence |
| --- | --- | --- | --- | --- |
| C-01 | Appointment lifecycle is confirm, cancel, and complete. The saga also requires a pending appointment and a failed booking. Reservation uses a different set: HELD, CONFIRMED, RELEASED, EXPIRED. | Brief lifecycle, saga, and reservation states | Keep both vocabularies. Do not collapse them. Close OQ-STATES before design freezes transitions. A-STATES is only a discussion label. | Confirmed conflict |
| C-02 | Dealership scope includes hours. The booking steps require duration and required capabilities, and do not mention hours. | Context list vs flow list | Do not add or drop an hours gate in design. Close OQ-HOURS. A-HOURS is unconfirmed. | Confirmed gap |
| C-03 | “Satisfy the service requirements” / “qualified” reads as all-or-nothing, while partial match is explicitly undecided. | Brief eligibility vs decision list | Record the obligation to satisfy requirements, and leave the match rule open. A-QUAL is a temporary test stance, not a decision. | Confirmed tension |
| C-04 | A 5-minute hold is an example, but expiry must be testable. The happy path also confirms inside the same flow, so the hold can look unnecessary. | “Example: 5 minutes”; states HELD and EXPIRED; flow confirms immediately after persist | The hold is real for in-flight and abandoned bookings. The number stays configurable in meaning until OQ-HOLD. | Confirmed tension |
| C-05 | PostgreSQL is the authority and overlap is impossible, while Redis is also in the stack as cache. | Brief | Cache may serve non-authoritative reads. It must never be the overlap decision. Not a license to skip the durable constraint. | Resolved by the brief if design obeys it |
| C-06 | Idempotency-Key is on appointment creation (request scope). Messaging is at-least-once (delivery scope). | Brief | Both stand. Duplicate HTTP and duplicate messages must not create two appointments. OQ-IDEM covers mismatched payloads. | Complementary, easy to under-implement |
| C-07 | `AGENTS.md` says .NET version, architecture, database, and tests are undecided. The brief specifies the stack and the booking rules. | Scaffold vs brief | The brief wins for Scenario A. Do not “choose a stack” again. | Confirmed conflict of sources |

### Edge cases the scope must already acknowledge

These are boundaries, not approved rules. Where a rule is missing, the open question stays in force.

| Case | In MVP conversation | Rule status |
| --- | --- | --- |
| Technician free, bay not (and the reverse) | Yes | Neither resource stays held (atomic reservation) |
| Resource belongs to another dealership | Yes | Rejected |
| Overlap on part of the duration | Yes | Rejected |
| Two simultaneous requests, one resource | Yes | One confirmation, one 409 |
| Same Idempotency-Key, same body | Yes | One appointment |
| Same key, different body | Yes | OQ-IDEM |
| Hold not confirmed before lifetime ends | Yes | EXPIRED; compensate pending work |
| Failure after hold or after pending persist | Yes | Release, cancel pending, mark failed |
| Duplicate message | Yes | No second confirmed appointment |
| Cache says free, durable store says busy | Yes | Busy wins |
| Illegal cancel/complete/confirm | Yes | Rejected, state unchanged |
| Requested time outside hours, DST gap/overlap, back-to-back slots | Yes | OQ-HOURS, OQ-TZ, OQ-EDGE |
| Partial qualifications | Named | OQ-QUAL |
| Multi-bay job | Named | Out of scope pending OQ-BAY |
| Walk-in | Named | Out of scope pending OQ-WALK |
| No-show | Named | Out of scope pending OQ-NOSHOW |
| Reschedule | Named | Out of scope pending OQ-RESCHED |
| Booking for another person | Named | OQ-WHO |
| Cancel inside a window | Named | OQ-CANCEL |
| Past requested time | Gap | OQ-PAST |
| Notification fails after publish | Gap | OQ-NOTIFY / A-NOTIFY |

### Glossary

| Term | Meaning in this scenario |
| --- | --- |
| Appointment | The persisted visit linking customer, vehicle, technician, bay, and service type |
| Reservation | The hold on a technician and a bay for a time interval; states HELD, CONFIRMED, RELEASED, EXPIRED |
| Qualified technician | A technician at the requested dealership whose qualifications satisfy the service requirements. Match rule: OQ-QUAL |
| Suitable bay | A bay at the requested dealership whose capabilities satisfy the service requirements. Match rule: OQ-QUAL |
| Service duration | The length configured for that service type at that dealership |
| Conflict | The requested interval overlaps a resource that is already HELD or CONFIRMED for another booking |
| Booking failed | Compensation finished; there is no confirmed appointment for that attempt |
| Idempotency-Key | Caller key that must not create two appointments for one create operation |

### Source reconciliation

| Topic | Current evidence | Future intent | Conflict/gap | Proposed statement | Confidence |
| --- | --- | --- | --- | --- | --- |
| Product | Brief: Scenario A Unified Service Scheduler | Build that scheduler | None in-repo | This document | Confirmed |
| Stack | AGENTS.md: undecided. Brief: named stack. | Use the brief as constraints | C-07 | Record constraints; do not design | Confirmed |
| AS-IS process | No dealer process documented | TO-BE booking flow | AS-IS unknown | Do not invent today’s workshop | Open |
| Hours vs flow | Hours exist on dealership; flow omits them | Unknown | C-02 | OQ-HOURS | Open |
| States | Three vocabularies | One operable lifecycle | C-01 | OQ-STATES | Open |
| Market | No study | Not required for the assessment | Thin research | No TAM/SAM/SOM | Confirmed absence |
