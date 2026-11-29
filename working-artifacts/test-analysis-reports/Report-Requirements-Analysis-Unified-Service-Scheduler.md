# Requirement Analysis Report

## 0. Source Inventory and Analysis Boundary

| Item | Status |
|---|---|
| Analysis ID | RA-USS-A-2026-11-29 |
| Topic | Unified Service Scheduler (Keyloop Technical Assessment Scenario A) |
| Source | Stakeholder master prompt, dated 2026-11-29, supplied in the approved QC request. It is not stored as a requirements file in the repository. |
| Repository evidence | No application code. Search of `C:\Keyloop` found no `.sln`, `.csproj`, or `.cs` files. No API contracts, migrations, OpenAPI documents, user stories, or acceptance-criteria files exist for this product. |
| Workspace testing conventions | `.cursor/skills/testing-analyze-requirements` standards, clarification rules, checklist, and template were applied. `instructions/testing/copilot-instructions.md` (referenced by the test-strategy skill) is not present in this repository. |
| Analysis boundary | Quality and testability of the supplied prompt only. This report does not replace the prompt with a new specification, does not design the test-case catalog, and does not record any test execution. |
| Confirmed facts vs assumptions | Section 1 lists only statements present in the prompt. Section 6 lists QC assumptions. Assumptions are not acceptance criteria. |

### Requirement statements used as evidence (not a rewritten spec)

| Ref | Source statement (compressed) |
|---|---|
| S-01 | Product is a dealership Unified Service Scheduler backend. |
| S-02 | Actors are CUSTOMER, SERVICE_ADVISOR, and ADMIN, authenticated with JWT. |
| S-03 | Before confirm, a qualified technician must be available for the whole duration, a suitable service bay must be available for the whole duration, both must belong to the requested dealership, and both must satisfy service requirements. The appointment is then persisted with customer, vehicle, technician, bay, and service type. Overlapping bookings, including simultaneous requests, must be prevented. |
| S-04 | Services: YARP gateway with no domain logic; Customer; Vehicle (VIN, ownership); Dealership (hours, service types, duration, requirements); Resource (technicians, qualifications, schedules, bays, capabilities); Appointment (core); Notification (mock email). |
| S-05 | Availability is not check-then-book. An atomic POST reservation holds technician and bay together. Reservation states are HELD, CONFIRMED, RELEASED, and EXPIRED. Five minutes is given as a hold example. |
| S-06 | PostgreSQL exclusion constraints and transactions are the source of truth. Redis must never decide a booking. A stale cache must not cause a wrong booking. |
| S-07 | If appointment persistence fails, the hold must be released or allowed to expire. |
| S-08 | Saga orchestration uses persisted state, idempotency, retry, and compensation (release reservation, cancel pending appointment, mark failed). There is no distributed database transaction. Messaging is at-least-once RabbitMQ, with Outbox and Inbox. |
| S-09 | `Idempotency-Key` prevents duplicate HTTP creates from creating duplicate appointments. HTTP 409 is returned on conflict. |
| S-10 | Lifecycle: illegal cancel vs complete transitions are rejected. End is after start. A confirmed appointment must have resource assignments. |
| S-11 | Timestamps are UTC. Dealerships have time zones. |
| S-12 | A concurrency test is mandatory: many simultaneous bookings for the same technician and bay; only one overlapping reservation succeeds; the others conflict; no duplicate assignments; no partial appointments; no inconsistent saga state. |
| S-13 | Assessment stack named for later implementation and test strategy: .NET 10, xUnit, FluentAssertions, NSubstitute or Moq, Testcontainers (PostgreSQL, Redis, RabbitMQ), WebApplicationFactory, architecture tests (Clean Architecture dependency rules, no cross-service database, no shared EF entities), contract tests, OpenTelemetry, Docker Compose for local environment. |

## 1. Requirement Summary

- Requirement ID: USS-A (Unified Service Scheduler, Technical Assessment Scenario A)
- Feature/Module: Dealership service booking across gateway, customer, vehicle, dealership, resource, appointment, and notification services
- Source Document: Stakeholder master prompt, 2026-11-29 (request text). No in-repo specification.
- Business Goal: Confirm a service appointment only when the requested dealership can commit one qualified technician and one suitable bay for the entire interval, without double-booking under concurrency, and without a cache or a partial saga leaving a false booking.

The prompt is an architecture and consistency brief. It is strong on the booking invariant and on the technical controls that protect it (atomic reservation, PostgreSQL exclusion, saga compensation, idempotency, 409). It does not yet define the business rules a tester needs to judge pass or fail for matching, time, authorization, cancellation, reschedule, or failure after confirm.

## 2. Completeness Assessment

- Complete Areas:
  - Booking invariant is stated: technician and bay, whole duration, same dealership, service requirements, then persist customer, vehicle, technician, bay, and service type (S-03).
  - Overlap control under simultaneous requests is an explicit product rule (S-03, S-12).
  - Reservation is atomic for technician and bay, with named states HELD, CONFIRMED, RELEASED, EXPIRED (S-05).
  - PostgreSQL is the booking authority; Redis is forbidden from deciding a booking (S-06).
  - Persist failure must not leave a permanent hold: release or expiry (S-07).
  - Saga properties are named: persisted state, idempotency, retry, compensation, no distributed transaction, at-least-once delivery, Outbox, Inbox (S-08).
  - Duplicate HTTP create and conflict outcomes are named: `Idempotency-Key`, HTTP 409 (S-09).
  - Two lifecycle guards are named: illegal cancel/complete transitions rejected; confirmed appointments have resource assignments; end is after start (S-10).
  - Service boundaries are named, including a gateway that must not hold domain logic (S-04).
  - One mandatory test scenario is named (S-12).
- Missing Areas:
  - No user-story IDs, acceptance criteria with measurable pass/fail text, priority, or owner.
  - No permission matrix for CUSTOMER, SERVICE_ADVISOR, and ADMIN.
  - No definition of qualified, suitable, or service requirements (match strictness, partial skills, empty requirements).
  - No rule for how start and end are calculated (client clock vs service-type duration) or how dealership local time converts to the UTC interval that exclusion constraints use.
  - No cancellation policy, no legal state list, and no statement on whether reschedule exists.
  - Hold length is an example (“5 minutes”), not a committed TTL. Expiry versus an in-flight saga is undefined.
  - Behavior after a successful confirm when a later step fails (notification, message duplicate, compensation) is undefined.
  - No API contracts, event catalog, error payload, idempotency scope/TTL, or overlap boundary (touching intervals).
  - No rule for dealership hours, technician schedules versus hours, ownership checks, buffers, or past-dated bookings.
  - No measurable performance, security, privacy, or observability acceptance thresholds beyond the named mechanisms.
  - No application implementation to analyze. Testability of code cannot be assessed yet.

## 3. Quality Assessment

- Clarity: The consistency controls in S-05 through S-09 are clear enough to name test oracles for double-booking, cache authority, and duplicate HTTP creates. Terms that decide those oracles are still vague: qualified, suitable, service requirements, whole duration, conflict, pending, and the example hold. Several sentences describe architecture (“saga”, “outbox”) without the business outcome of each failure point.
- Consistency: S-03 can be read as check-then-book (“before confirm” then persist). S-05 forbids check-then-book and requires one atomic hold of technician and bay. QC treats S-05 as the controlling rule for implementation, and treats S-03 as the preconditions that the reservation transaction must enforce. That reading needs stakeholder confirmation because a literal two-step implementation would violate S-05. S-07 allows either release or expiry, so both are currently acceptable and a single expected path does not exist. S-08 compensation includes “cancel pending appointment”, which conflicts with an undefined post-confirm failure (a confirmed appointment might be cancelled by a later step, or must stay confirmed). S-10 rejects illegal lifecycle transitions but does not list legal ones. S-11 requires UTC and dealership time zones but does not say which clock defines the stored range.
- Testability: High for invariants that already have observable outcomes (one overlapping reservation, HTTP 409, no appointment row without both resources, Redis cannot authorize a booking, gateway contains no booking decision). Low for rules that have no oracle (who may book, how a qualification matches, DST conversion, cancellation, reschedule, hold TTL versus a running saga, clock skew, failure after confirm). State-transition, decision-table, and boundary techniques apply once those rules exist. They cannot be finalized now. No test has been executed.

## 4. Missing Information

| Item | Impact |
|---|---|
| Permission matrix: which actor may create, hold, confirm, cancel, complete, and read which appointment | Authorization tests have no expected result. A customer booking another customer’s vehicle cannot be judged. |
| Qualification and bay-capability matching rules | The core confirm predicate cannot be turned into a decision table. Over-matching and under-matching would both look plausible. |
| Start, end, and duration source | Interval conflicts and “end after start” cannot be calculated. Client-supplied end and catalog duration can disagree. |
| Dealership time zone and DST conversion | The same local appointment can map to two UTC ranges. Exclusion constraints would then be tested against the wrong interval. |
| Hold TTL and the winner between expiry and an in-flight saga | “Release or expire” is not time-bounded. A slow saga can confirm an expired hold or lose a valid one. |
| Cancellation policy and full appointment state machine | Illegal-transition tests need the legal graph. Release of technician and bay on cancel is implied, not specified. |
| Reschedule in scope or out of scope | A scheduler product usually includes it. Leaving it implicit will cause untested behavior or scope creep. |
| Failure after the appointment is confirmed | Compensation might cancel a committed booking or leave a confirmed booking with a failed notification. Both are currently possible. |
| Idempotency-Key scope, TTL, and mismatched replay body | Duplicate-create tests can assert “no second appointment” only for an identical retry. A reused key with a different payload has no expected status. |
| Overlap boundary (end equal to next start), buffers, hours, and schedule precedence | PostgreSQL exclusion constraints need a concrete range predicate. Adjacent bookings are the usual off-by-one defect. |
| API and event contracts | Contract tests and 409 payload checks have nothing to freeze. |
| Clock authority and acceptable skew | Hold expiry and “many simultaneous” winners depend on which clock is trusted. |
| Notification obligation | Mock email may be required for success, or best-effort after confirm. Saga completion criteria change with that choice. |
| Numeric non-functional targets | Load, latency, and availability tests cannot pass or fail. Concurrency in S-12 is a correctness test, not a performance SLA. |

## 5. Ambiguities and Conflicts

| Statement | Why ambiguous or conflicting | Impact |
|---|---|---|
| S-03 “before confirm” versus S-05 “not check-then-book” | Two legal implementations: a read of availability followed by a separate insert, or one transaction that holds both resources. Only the second matches S-05. | A test suite aimed at the wrong reading would approve a race. |
| “Qualified”, “suitable”, “satisfy service requirements” | No match mode: all skills required, any skill, bay capability list, vehicle constraint, or empty-requirement default. | False confirms and false 409s are both untestable. |
| “Example hold 5 minutes” | Example, not a rule. No expiry job, no grace, no behavior when the saga is still running at expiry. | Expiry tests have no expected timestamp or winner. |
| S-07 release or expire | Both outcomes comply. No upper bound if the implementation chooses expiry. | Orphan holds can block bays until an undefined TTL. |
| S-08 compensation list versus a confirmed appointment | “Cancel pending” does not say what happens after confirm if notification or a later message fails. | Data loss (cancelled good bookings) or stuck work (confirmed with no notice). |
| S-10 lifecycle | Cancel versus complete is named. States, actors, and from-states are not. “End after start” does not say whether equal timestamps are rejected. | State-transition tests cannot list valid and invalid edges. |
| S-11 UTC and dealership time zones | No conversion, no DST, no storage of the original local wall time, no closing-hours clip. | Overlap oracles disagree across zones. |
| “Only one overlapping reservation succeeds” | Success might mean HELD or CONFIRMED. Others “conflict” (409) but saga retry could turn a conflict into a second attempt that should still fail. | Concurrency oracle can be mis-counted if retries create a second hold. |
| `Idempotency-Key` and at-least-once delivery | HTTP idempotency and inbox idempotency are both required and are different keys. Interaction is unspecified. | Duplicate appointments through the message path can pass an HTTP-only test. |
| Dealership hours and technician schedules (S-04) versus confirm preconditions (S-03) | Hours and schedules are service data. They are not listed in the confirm predicate. | Tests cannot require rejection of a booking outside hours. |
| Vehicle ownership (S-04) versus persisted customer and vehicle (S-03) | Ownership is stored. The prompt does not say the customer must own the vehicle. | Cross-customer booking may be accepted or rejected. |
| YARP “no domain logic” | Clear as a constraint. No statement of what the gateway must do (auth forwarding, route map, header propagation, `Idempotency-Key` pass-through). | Architecture tests can ban domain logic. Positive gateway contract tests cannot. |
| Actors and JWT | Three roles exist. Unauthorized and forbidden outcomes are not specified. | Security tests lack expected status codes. |

Vague wording that blocks an oracle: qualified, suitable, requirements, whole duration, conflict, pending, example (hold), many (simultaneous). No numeric performance words such as “quickly” are used. The gap is missing quantities, not soft adjectives.

## 6. Assumptions

These are QC working assumptions for planning only. They are not requirements. If any assumption is wrong, the linked tests change.

| Assumption | Rationale | Risk if incorrect |
|---|---|---|
| A-01. S-05 controls S-03: the confirm predicate runs inside the atomic reservation transaction. | The prompt states availability is not check-then-book. | Tests that allow a prior availability read to authorize the insert would miss the main race. |
| A-02. HELD and CONFIRMED occupy the technician and the bay for the interval. RELEASED and EXPIRED do not. | Hold means the resources are reserved; released and expired are terminal free states. | If HELD does not block, simultaneous holds double-book. If EXPIRED still blocks, capacity leaks. |
| A-03. One appointment uses one technician and one bay. | S-03 names both in the singular. | Multi-resource jobs are untested and may be in scope. |
| A-04. HTTP conflict for an overlapping reservation is 409, and the loser does not get a persisted confirmed appointment. | S-09 and S-12. | A 200 with a failed saga, or a 500, would be scored wrong. |
| A-05. The concurrency scenario is a correctness test. Parallelism count is a test parameter, not a product SLA. QC will not treat “many” as a throughput target. | S-12 has no latency or RPS number. | A performance gate could be invented and then failed or passed without a requirement. |
| A-06. UI, browser, and WCAG flows are out of the assessment product until a UI is specified. | The prompt is a backend. | Accessibility of a future UI would be uncovered. Residual risk is accepted only for this backend scope. |
| A-07. No production load test is in scope until numeric NFRs exist. | None are in the prompt. | Capacity risk stays open. It is not a reason to skip the concurrency correctness test. |
| A-08. Architecture constraints in S-13 are test obligations for the assessment definition of done, separate from business acceptance criteria. | The user asked the strategy to align to that definition of done. | Business sign-off could be confused with architecture sign-off. |

## 7. Dependencies

| Dependency | Owner/System | Risk |
|---|---|---|
| Stakeholder answers to blocking questions BQ-01 through BQ-08 | Product owner of the master prompt | Test cases finalized before answers will encode the wrong rules. |
| PostgreSQL exclusion constraints and transactional reservation | Appointment and Resource persistence | If the database is not the authority, concurrency tests fail in production while cache tests pass. |
| Redis as a non-authoritative cache | Resource or read model | Stale reads can be shown to users and must still lose to PostgreSQL on write. |
| RabbitMQ at-least-once, Outbox, Inbox | Each participating service | Duplicates and reordering are guaranteed. Inbox behavior is unspecified. |
| Saga store | Appointment orchestration | Crash between steps can leave HELD resources or pending appointments. |
| YARP gateway | Edge | Domain logic leaking into the gateway bypasses service tests. |
| JWT issuer and role claims | Identity, not described | Roles cannot be tested until claims and status codes exist. |
| Customer, Vehicle, Dealership, Resource data | Owning services | Appointment cannot confirm without their data. Cross-service DB access is forbidden by S-13, so contracts are mandatory. No contracts exist. |
| Mock email | Notification | Downstream failure policy is undefined. |
| OpenTelemetry | All services | No required spans or trace assertions yet. Observability tests would be invented. |
| Docker Compose and Testcontainers images | Local and CI environment | Integration and concurrency tests cannot run without them. Nothing has been executed. |
| .NET 10 solution layout | Development | Absent. Architecture tests have no project graph to enforce. |

## 8. Clarification Questions

Blocking questions are BQ-01 through BQ-08. Later questions are required before detailed test design of that area. They do not by themselves change the readiness verdict, which is already Needs Clarification.

1. BQ-01 Hold expiry versus in-flight saga. What is the hold TTL (is five minutes the rule)? Which component expires the hold? If the saga is still running at expiry, does the confirm abort, does the hold extend, or may confirm still commit? What is the maximum time until a failed persist leaves the technician and bay free?
2. BQ-02 Qualification and bay matching. Which attributes must match, and is the match all-of, any-of, or ranked? What happens when service requirements are empty? Does the technician need every qualification for the whole duration, and must the bay capabilities cover every requirement? Do technician schedule and bay capability both have to pass, or is either enough?
3. BQ-03 Who can book. For CUSTOMER, SERVICE_ADVISOR, and ADMIN, who may create a hold, confirm, cancel, complete, and read? May a customer book only an owned vehicle? May an advisor book any customer at their dealership? What status is returned for an authenticated actor who is not allowed (expected 403 or 404)?
4. BQ-04 Cancellation policy. From which states may an appointment be cancelled, by whom, until when, and what happens to the reservation (immediate RELEASED)? Are completed appointments cancellable? Is a reason required? Is any fee or notice period in scope?
5. BQ-05 Time zone conversion. What is stored (UTC range, dealership zone id, original local wall times)? How are DST gaps and overlaps resolved? Does the interval get clipped to dealership hours? Which timezone database is authoritative?
6. BQ-06 Reschedule. Is reschedule in scope? If yes, is it a new atomic reservation plus release of the old one in one business action, and can it leave the customer with neither slot if the new hold fails?
7. BQ-07 Partial failure after confirm. If the appointment row is committed and a later step fails (notification, outbound message), does the appointment stay CONFIRMED, move to a failed state, or get compensated? Which of those steps are allowed to cancel a confirmed appointment?
8. BQ-08 Clock skew. Whose clock decides hold expiry and interval overlap (database clock only)? What skew is tolerated between gateway, services, and PostgreSQL? Are client-supplied timestamps trusted?
9. BQ-09 Overlap boundary. Is an appointment that starts when another ends a conflict? Are buffers or cleanup minutes added to the stored range? Are multi-day jobs that cross closed hours one interval or several?
10. BQ-10 Idempotency. What is the key scoped to (actor, route, body hash)? How long is it stored? What is the response when the same key is replayed with a different body, or when two identical requests arrive in parallel before the first completes?
11. BQ-11 Appointment states. List legal states and edges among pending, confirmed, cancelled, completed, and failed, including who may complete and whether complete requires end greater than start by a minimum duration.
12. BQ-12 Hours and schedules. Is a booking outside dealership hours rejected? Does the technician schedule override dealership hours? Are breaks inside the duration a conflict?
13. BQ-13 Duration authority. Is the end time computed only from the dealership service-type duration, or may the client send start and end? What is the response when they disagree?
14. BQ-14 Notification. Is mock email required before the saga is successful? If email fails, is that retried, compensated, or ignored?
15. BQ-15 Contracts. Is there an intended route list, 409 problem body, and event list for Outbox/Inbox so contract tests can be written against a frozen schema?

## 9. Testing Risks

- High:
  - Double-booking if reservation is check-then-book or if Redis is consulted as the authority (S-05, S-06, S-12).
  - Partial appointments or orphan HELD rows when persist fails or the saga crashes (S-07, S-08).
  - Duplicate appointments through HTTP retries or at-least-once consumers when idempotency scope is wrong (S-08, S-09).
  - Wrong interval because time zone, DST, or end-time source is undefined (S-11, S-03), so exclusion constraints pass tests and fail dealerships.
  - Compensation cancelling a confirmed appointment, or leaving resources held after a failed saga (S-08, BQ-07).
  - Authorization gaps allowing the wrong actor to commit a bay (S-02, BQ-03).
- Medium:
  - Adjacent-interval off-by-one once BQ-09 is answered.
  - Gateway drift into domain rules (S-04).
  - Cross-service database or shared EF entities undermining service tests (S-13).
  - Notification failure interpreted differently by each service (S-04).
  - Illegal lifecycle edges implemented inconsistently because the state list is incomplete (S-10).
- Low:
  - OpenTelemetry coverage until span requirements exist (S-13).
  - Exact concurrency fan-out, as long as “more than one overlapping attempt and exactly one success” holds (S-12, A-05).
  - Mock email content wording, until a template is specified.

No execution evidence exists. These are requirement risks, not defect findings.

## 10. Readiness Decision

- Status: Needs Clarification
- Rationale: Critical booking rules are still undefined. A tester cannot decide pass or fail for qualification matching, who may book, cancellation, reschedule, time-zone conversion, clock skew, hold expiry while a saga is in flight, or failure after confirm. Those rules decide whether the mandatory concurrency scenario and the lifecycle tests assert the right outcome. The prompt is sufficient to plan a risk-based strategy and to name the invariants that are already testable. It is not sufficient to finalize test cases or to call the requirement set Ready.

## 11. Recommendations

- Immediate Actions:
  - Product owner answers BQ-01 through BQ-08 in writing and attaches the answers to the master prompt. Do not treat Section 6 assumptions as decisions.
  - Keep this analysis as the QC record. Do not start the full test-case catalog until those answers exist (`testing-design-test-case` stays blocked for final cases).
  - Use `working-artifacts/Test-Strategy-Unified-Service-Scheduler.md` as the draft strategy. It stays Draft for the same blockers.
- Follow-up Actions:
  - After clarification, derive decision tables for matching, a state model for reservation and appointment, and boundary cases for intervals and TTL.
  - Freeze a minimal HTTP and event contract (including 409 and `Idempotency-Key`) before contract tests are designed.
  - When code exists, implement the S-12 concurrency test against PostgreSQL before any cache optimization is accepted.
  - Re-run this analysis when the prompt or clarification log changes. Readiness can move to Ready only when BQ-01 through BQ-08 have deterministic expected results.

## 12. Checklist Application

Checklist: `.cursor/skills/testing-analyze-requirements/references/checklists/requirement-review-checklist.md`.

| Gate | Result | Evidence |
|---|---|---|
| 1. Story basics | Not met | Scenario prompt, no unique story IDs, status, or owner. |
| 2. Business value | Partial | Goal is implied by S-01 and S-03. No KPI or priority field. |
| 3. Actors and permissions | Partial | Actors named (S-02). Permissions and unauthorized behavior absent (BQ-03). |
| 4. Functional scope | Partial | Main booking rule and service list exist. Alternate flows, cancellation, reschedule, and out-of-scope list do not. |
| 5. Acceptance criteria | Not met | No independently testable AC set. S-12 is the only explicit test condition. |
| 6. Business rules | Partial | Overlap, atomic hold, and lifecycle guards exist. Precedence between S-03 and S-05 is unclear. Matching rules are absent. |
| 7. Data and validation | Not met | Field concepts exist (VIN, ownership, hours). Formats, boundaries, and duplicate payload rules do not. |
| 8. Error handling | Partial | 409, compensation, and persist-failure release/expiry are named. Messages, post-confirm failure, and retry limits are not. |
| 9. Dependencies | Partial | Services and brokers are named. Contracts and owners are not. |
| 10. Non-functional requirements | Partial | Consistency, idempotency, and UTC are stated. Latency, rate, accessibility, and compatibility targets are not. S-13 is an implementation constraint. |
| 11. Traceability | Partial | Traceable to Scenario A. Not traceable to stories or a test catalog, because that catalog was intentionally not written. |
| 12. Risk and readiness | Met | Risks, blockers, questions, and Needs Clarification are recorded in this report. |
| 13. Ambiguity checks | Not met | Qualified, suitable, requirements, example hold, many, pending, and conflict lack quantities or definitions. |

Quality gate for this skill:

- [x] Standards, checklist, and template are applied.
- [x] Findings cover ambiguity, dependencies, risks, completeness, consistency, and testability.
- [x] Questions, assumptions, evidence, and readiness recommendation are visible and actionable.

Companion finding list: `working-artifacts/test-analysis-reports/Findings-Requirements-Analysis-Unified-Service-Scheduler.md`.
