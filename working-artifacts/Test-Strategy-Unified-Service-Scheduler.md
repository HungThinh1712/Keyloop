# Project Test Strategy: Unified Service Scheduler

## 1. Document Control

| Field | Value |
|---|---|
| Strategy ID | TS-USS-A-001 |
| Project | Keyloop Unified Service Scheduler (Technical Assessment Scenario A) |
| Owner | Senior Test Engineer / QC |
| Status | Draft |
| Version | 0.1 |
| Date | 2026-11-29 |
| Products / systems | YARP gateway; Customer; Vehicle; Dealership; Resource; Appointment; Notification (mock email); PostgreSQL; Redis; RabbitMQ |
| Related roadmap / requirements | Stakeholder master prompt, 2026-11-29. QC analysis `working-artifacts/test-analysis-reports/Report-Requirements-Analysis-Unified-Service-Scheduler.md` (RA-USS-A-2026-11-29). Readiness of that analysis: Needs Clarification. |

This document plans coverage. It does not report execution. No unit, integration, architecture, contract, or concurrency test has been run. The repository has no application code (no `.sln`, `.csproj`, or `.cs` files).

Draft blockers: requirement findings F-01 through F-09 (blocking questions BQ-01 through BQ-08). Entry to test-case finalization and any pass/fail gate stays closed until those answers exist or are formally risk-accepted by the product owner. The QC run that produced this strategy was approved. This strategy itself is not approved.

## 2. Purpose and Quality Objectives

### Purpose

The assessment delivers a backend that can commit one dealership appointment without double-booking a technician or a bay, including when many requests arrive together. The strategy turns that risk into planned test levels aligned to the assessment definition of done. It is one project strategy. Later stories, if any, become coverage inputs. They do not get separate strategies.

### Quality objectives

- A confirmed appointment always has one technician and one bay at the requested dealership, both satisfying the service requirements for the whole stored interval, with customer, vehicle, and service type persisted.
- Overlapping reservations for the same technician or the same bay cannot both succeed. Conflict is HTTP 409. Losers do not leave a partial appointment or an inconsistent saga.
- PostgreSQL exclusion constraints and transactions are the booking authority. A stale Redis value cannot create a booking the database would reject.
- Duplicate HTTP creates that carry the same `Idempotency-Key` cannot create a second appointment. At-least-once RabbitMQ delivery cannot create a second appointment or a second side effect that breaks the invariant.
- Failed persistence or a failed saga releases the hold or expires it, and does not leave a confirmed appointment without resources.
- Illegal lifecycle transitions are rejected. End is after start.
- Architecture boundaries hold: Clean Architecture dependency direction, no cross-service database, no shared EF entities, no domain booking rules in YARP.
- Every objective above is planned. None is evidenced by a test run on 2026-11-29.

Objectives that cannot yet be measured, because the prompt does not define them, stay open: qualification strictness, authorization matrix, cancellation outcomes, reschedule, time-zone conversion, clock skew, and post-confirm failure. See Section 10.

## 3. Project Scope and System Landscape

### In scope

- Booking invariant and atomic reservation states HELD, CONFIRMED, RELEASED, EXPIRED.
- Appointment lifecycle guards that the prompt already states, expanded only after BQ-04 and BQ-11 are answered.
- Service boundaries listed in the prompt, including the gateway prohibition on domain logic.
- Persistence and messaging controls: PostgreSQL transactions and exclusion constraints, Redis as a non-authority, RabbitMQ outbox and inbox, saga persistence, retry, idempotency, and compensation.
- Assessment definition of done, as planned coverage only:
  - Unit: aggregates, lifecycle, qualification, bay compatibility, strategies, interval conflicts, saga transitions, compensation.
  - Integration: API, PostgreSQL, migrations, Redis, RabbitMQ, outbox, inbox, reservation transactions.
  - Architecture tests.
  - Contract tests.
  - The critical concurrency test (mandatory).
- Security checks that follow from JWT roles once BQ-03 is answered (authentication present, forbidden actor rejected, tenant/dealership boundary).
- Observability wiring checks limited to “OpenTelemetry is present and a booking attempt emits a trace.” Span-level contracts wait for a stated requirement.
- Local environment: Docker Compose and Testcontainers for PostgreSQL, Redis, and RabbitMQ; WebApplicationFactory for API tests.

### Out of scope

| Exclusion | Reason | Follow-up owner |
|---|---|---|
| Full test-case catalog, Playwright, page objects, and C# test code in this run | Approved QC scope stopped at requirements analysis and this strategy | Test, after BQ-01–BQ-08 |
| Test execution and any pass result | No product build and no environment run | Test, when code and Compose exist |
| Browser UI and WCAG 2.2 execution | Prompt is a backend. No screens. | Product, if a UI is added. Residual risk: no assisted-technology journey |
| Load, stress, soak, and spike tests against numeric SLAs | No latency, RPS, or error-budget targets in the prompt | Product. Concurrency correctness remains in scope and is not a substitute SLA |
| Production testing | No production environment is described | Operations. Prohibited until a later explicit approval |
| Rewriting the stakeholder prompt into a new specification | QC analyzes the prompt; product owns requirement text | Product |
| Distributed-transaction testing | Prompt forbids a distributed database transaction | Development. Residual risk is saga compensation, which is in scope |
| Shared database or shared EF entity models across services | Explicitly forbidden by the assessment constraint | Development, enforced by architecture tests |

### Products, systems, and delivery stages

| Area | Responsibility / owner | Criticality | Releases or stages |
|---|---|---|---|
| Appointment + reservation + saga | Development | Critical | Assessment delivery. Single stage until a release plan exists |
| Resource (technicians, bays, schedules, capabilities) | Development | Critical | Same |
| Dealership (hours, service types, duration, requirements) | Development | High | Same |
| Customer and Vehicle (VIN, ownership) | Development | High | Same |
| Notification (mock email) | Development | Medium | Same. Business criticality rises if BQ-14 makes email part of confirm success |
| YARP gateway | Development | High | Same. Criticality is boundary control, not booking logic |
| PostgreSQL, Redis, RabbitMQ | Development / local Compose | Critical | Same |
| QC analysis and this strategy | Test | High | 2026-11-29 draft |

## 4. Product and Risk Context

Risk scores are qualitative. The prompt has no incident history, and there is no code to measure. Likelihood is “expected under concurrency and retries” for booking races, and “unknown until rules exist” for undefined business rules.

### Project-critical journeys and business rules

| ID | Journey or rule | Business impact |
|---|---|---|
| J-001 | Atomic hold of technician and bay, then confirm and persist the appointment | Critical |
| J-002 | Simultaneous overlapping attempts: one success, others 409, no duplicates, no partial rows, consistent saga | Critical |
| J-003 | PostgreSQL wins over a stale Redis availability cache | Critical |
| J-004 | Persist or saga failure frees the hold (release or expiry) and does not confirm a partial appointment | Critical |
| J-005 | `Idempotency-Key` and inbox dedupe under at-least-once delivery | Critical |
| J-006 | Lifecycle: reject illegal cancel/complete; end after start; confirmed implies assignments | High |
| J-007 | Qualification, bay compatibility, dealership membership, and service requirements | Critical once BQ-02 is answered. Currently an undefined rule |
| J-008 | Role-restricted booking and vehicle ownership | High once BQ-03 is answered |
| J-009 | Cancel, and reschedule if BQ-06 includes it | High. Policy undefined |
| J-010 | UTC interval versus dealership local time | Critical once BQ-05 is answered |

### Risk register

| Risk ID | Risk | Impact | Likelihood | Priority | Treatment / coverage | Owner |
|---|---|---|---|---|---|---|
| R-001 | Check-then-book or split technician/bay writes double-book under concurrency | Lost bay, two customers, one technician | High | Critical | Mandatory concurrency test plus reservation transaction integration test. Unit tests for interval conflict. Finding F-01 | Development implements; Test designs after clarification |
| R-002 | Redis authorizes a booking the database would reject | Wrong booking from stale cache | Medium | Critical | Integration: poison cache, assert PostgreSQL result. Architecture/review note that no booking decision reads Redis as authority | Development / Test |
| R-003 | Crash after hold and before appointment commit leaves a stuck HELD or a partial row | Capacity leak or ghost appointment | High | Critical | Saga transition and compensation unit tests; integration test that fails the appointment insert and asserts release or expiry. Blocked on BQ-01 for the deadline | Development / Test |
| R-004 | Compensation cancels a confirmed appointment or fails to free resources | Customer loses a valid booking, or the bay stays blocked | Medium | Critical | Saga tests for each failure point. Blocked on BQ-07 | Product answers; Test covers |
| R-005 | HTTP retry or duplicate message creates two appointments | Duplicate work on the same visit | High | Critical | API idempotency tests and inbox tests. Blocked on BQ-10 for mismatched body | Development / Test |
| R-006 | Interval is computed in the wrong zone or with an off-by-one boundary | Silent overlap or false 409 | Medium | Critical | Boundary tests on ranges and DST cases after BQ-05 and BQ-09. Exclusion constraint inspected via integration test | Product / Test |
| R-007 | Wrong actor confirms or completes | Unauthorized schedule change | Medium | High | Authz tests after BQ-03. Until then, residual risk is open | Product / Test |
| R-008 | Matching rules guessed by implementation | Unqualified technician or idle qualified technician | High | Critical | Decision-table unit tests after BQ-02. Do not invent the table in tests before the answer | Product |
| R-009 | Cross-service database or shared EF model hides contract drift | Tests pass against a shortcut the assessment forbids | Medium | High | Architecture tests. Contract tests once schemas exist (F-15) | Development |
| R-010 | Gateway embeds booking rules | Rules diverge from Appointment | Low | High | Architecture and gateway characterization tests: routes and headers only | Development |
| R-011 | Undefined cancellation or reschedule ships as accidental behavior | Unrepeatable lifecycle defects | High | High | State model after BQ-04 and BQ-06. Exclude reschedule from pass criteria until answered | Product |
| R-012 | No performance targets, so capacity is unknown | Assessment can meet correctness and still be slow | Unknown | Medium | Exclude SLA tests. Record residual risk. Do not block correctness gates on missing SLAs | Product accepts residual risk for this assessment stage |
| R-013 | No UI accessibility coverage | Future UI could ship inaccessible | Low for this backend | Low | Excluded with reason. Reopen if UI appears | Product |

## 5. Project Test Operating Model

### Test levels

| Level | In scope? | Objective | Ownership |
|---|---|---|---|
| Unit | Yes | Aggregates and pure rules: lifecycle edges, qualification and bay compatibility (after BQ-02), strategy selection, interval conflict, saga transitions, compensation decisions. Fast, no Docker. | Development writes; Test reviews against this strategy |
| Component | Yes | Domain service inside one bounded context with ports faked (NSubstitute or Moq): reservation application service, saga orchestrator, outbox writer. Still no real broker. | Development |
| Integration | Yes | API through WebApplicationFactory; PostgreSQL via Testcontainers including migrations and exclusion constraints; reservation transactions; Redis non-authority; RabbitMQ outbox and inbox. | Development / Test |
| API | Yes | Included in integration, not a separate pyramid layer: status codes (409 on conflict), `Idempotency-Key`, auth once BQ-03 exists, validation once payloads exist. | Development / Test |
| Contract | Yes | Consumer/provider contracts between gateway and services and between services for commands and events. Blocked on a schema (BQ-15) for final assertions. | Development |
| Architecture | Yes | Clean Architecture dependency rules; Appointment does not reference another service’s EF entities; no cross-service connection strings; YARP project does not reference domain booking types. | Development |
| UI / End to end | No | No user interface in the prompt. API plus concurrency coverage is the system check for this assessment. | Test. Residual risk R-013 |
| Performance SLA | No | No numeric NFR. See exclusion in Section 3. | Product |
| Concurrency correctness | Yes | Mandatory. Many parallel overlapping creates for one technician and one bay. This is an integration test, not a load-test product. | Development / Test |

### Test types and techniques

- Functional: Use-case flows for hold-confirm, conflict, cancel, and complete once states exist. Decision tables for qualification × bay capability × dealership membership × schedule (rows stay pending until BQ-02). State transition for reservation states and saga steps, including illegal edges. Equivalence partitioning and boundary value analysis for intervals (adjacent end/start, zero length, end before start), hold TTL, and VIN format once rules exist. Error guessing for duplicate submit, poison Redis, broker redelivery, process kill after hold, and idempotency-key reuse. Risk-based priority puts J-001 through J-005 ahead of notification content.
- Regression: The concurrency test, exclusion-constraint test, idempotency test, and architecture test are permanent regression gates on every change to reservation, saga, cache, or project references. Broader regression grows only from approved test cases.
- Accessibility: Excluded for this backend. No screens, no WCAG target in the prompt. Owner: Product if a UI is added.
- Security: Planned, not executed. JWT required on booking routes; missing and invalid tokens rejected; role matrix from BQ-03; dealership isolation; no secrets in repo or logs assertion once logging exists; injection is low-risk if queries are parameterized through EF, and architecture/integration review should confirm parameterization rather than raw string SQL. OWASP focus for this system: broken access control, identification failures, and integrity of the booking record. No security test has been run, so there is no pass.
- Performance: Concurrency fan-out is a correctness check (exactly one overlapping winner). Throughput, latency percentiles, soak, and stress are excluded until numeric targets exist (R-012). OpenTelemetry presence is an operability check, not a performance result.
- Compatibility: .NET 10 and the stated libraries only. No browser matrix. Docker Compose is the local compatibility target.
- Exploratory: Time-boxed charters after a build exists: DST midnight, expiry during saga, advisor and customer racing, redelivery after confirm. Charters do not replace the mandatory concurrency test. Findings feed `testing-analyze-bug` only when a defect is observed. None have been observed.

### Definition-of-done mapping (planned coverage)

| DoD item | Planned test level | Oracle once rules allow | Current blocker |
|---|---|---|---|
| Aggregates | Unit | Invariants on appointment and reservation entities | State list BQ-11; matching BQ-02 |
| Lifecycle | Unit | Illegal cancel/complete rejected; end after start; confirmed has assignments | Legal graph BQ-04, BQ-11 |
| Qualification | Unit | Decision table from the answered match rule | BQ-02 |
| Bay compatibility | Unit | Bay capabilities cover service requirements; same dealership | BQ-02 |
| Strategies | Unit | Whichever selection strategy the design documents; tests follow that design and the prompt invariant | Design not written. Do not invent strategies in this document |
| Interval conflicts | Unit and PostgreSQL integration | Overlap rejected; non-overlap admitted; boundary per BQ-09 | BQ-05, BQ-09, BQ-13 |
| Saga transitions | Unit | Persisted states move only on defined edges; retry does not double-apply | Saga step list is incomplete |
| Compensation | Unit and integration | Release reservation, cancel pending, mark failed, without a second appointment | BQ-01, BQ-07 |
| API | Integration | 409 on conflict; idempotent create; authz | BQ-03, BQ-10, BQ-15 |
| PostgreSQL and migrations | Integration | Migration applies on an empty Testcontainer; exclusion constraint present and enforced | None for “constraint exists”; boundary rules still blocked |
| Redis | Integration | Stale “available” cache still loses to a committed overlap | None for the authority rule |
| RabbitMQ, outbox, inbox | Integration | Dispatch at least once; inbox records the message id; redelivery does not double-book | Event catalog BQ-15; key scope BQ-10 |
| Reservation transactions | Integration | Technician and bay held in one transaction; neither held alone | F-01 confirmation |
| Architecture tests | Architecture | Dependency and persistence boundaries fail the build when violated | Needs a solution layout |
| Contract tests | Contract | Gateway and service schemas and events match | BQ-15 |
| Critical concurrency test | Integration | See quality gate G-01 | Fan-out count is a test parameter (assumption A-05). Business winner rule still needs F-01 and BQ-08 |

### Automation approach

Automate the DoD rows above in xUnit with FluentAssertions. Use NSubstitute or Moq for unit and component fakes. Use Testcontainers for PostgreSQL, Redis, and RabbitMQ, and WebApplicationFactory for HTTP. Architecture tests run in the same `dotnet test` pipeline. Contract tests run when schemas exist.

Keep exploratory charters manual. Do not automate a UI. Do not generate Playwright or page objects for this product unless a UI enters scope.

Automation is planned. This strategy does not add test projects, and it does not claim that automation exists or passed.

### Concurrency test shape (specification of the mandatory scenario, not an implementation)

- Arrange a dealership, one technician, one bay, and one service type that the clarified matching rules accept.
- Fire many simultaneous create/hold requests for the same interval. “Many” is a test parameter of at least 10 parallel attempts (A-05), not a product requirement.
- Assert exactly one overlapping reservation reaches the success state the prompt allows.
- Assert every other overlapping attempt conflicts (HTTP 409) and does not persist a second assignment.
- Assert no appointment row exists without both resources, and no saga record claims confirmed while the database shows otherwise.
- Repeat with a poisoned Redis entry that says the slot is free.
- Repeat with the same `Idempotency-Key` on two of the calls and assert a single appointment.
- This test is mandatory before any assessment quality gate can be considered. It has not been executed.

## 6. Environment, Data, and Dependencies

- Environments:
  - Local: Docker Compose for PostgreSQL, Redis, and RabbitMQ. Not verified in this run.
  - Test: Testcontainers started by the test process, isolated per run, disposed after the run. Not executed.
  - Shared QA, staging, and production: not described. Out of scope for this strategy version.
- Platforms: .NET 10 on the developer OS. No browser matrix.
- Test data: Synthetic dealerships, technicians, bays, vehicles, and VINs. No production customer data. Each test creates its own rows and does not depend on order or leftover holds. Time values fixed in UTC inside the test, with a dealership zone id once BQ-05 names the conversion. Secrets and real mailbox credentials are forbidden; notification uses the mock.
- Tools: xUnit, FluentAssertions, NSubstitute or Moq, Testcontainers, WebApplicationFactory, architecture tests, contract tests, OpenTelemetry SDK as the system under test, `dotnet test` for evidence later. Evidence of a run must be a command result attached to a future status report. This document attaches none.
- Dependencies: Clarification answers BQ-01–BQ-08; a solution that compiles; Compose or container images available to the agent/CI; JWT test issuer; message and HTTP schemas. Analysis findings F-15 and F-22 record the absent contracts and absent code.

## 7. Roles and Reporting

| Role | Responsibility |
|---|---|
| Product | Owns the master prompt. Answers BQ-01–BQ-08. Accepts residual risk for excluded UI and missing performance SLAs if the assessment proceeds without them. |
| Development | Implements services and the automated tests mapped in Section 5. Does not weaken G-01 to a single-threaded check. |
| Test | Owns this strategy, the requirements analysis, later test-case design, and the review of automation. Does not mark a gate passed without execution evidence. |
| Operations / Security | Not staffed in this assessment. Security checks in Section 5 are development and test duties until an operations owner exists. |

Reporting cadence: On each QC run, publish the analysis and strategy paths and the readiness verdict. After tests exist, report gate G-01 through G-08 as pass, fail, blocked, or not run. Never report not-run work as pass. Defects found later go through `testing-analyze-bug` with a regression test before a fix is accepted.

## 8. Project Quality Governance and Readiness Criteria

Gates are criteria for a future build. Their current result is **Not run**, except where the criterion is a document state that this run can already see.

| Gate | Criterion | Result on 2026-11-29 |
|---|---|---|
| G-00 | BQ-01 through BQ-08 answered or explicitly risk-accepted in writing | Not met. Readiness remains Needs Clarification |
| G-01 | Critical concurrency test: many simultaneous bookings, one overlapping reservation succeeds, others 409, no duplicate assignments, no partial appointments, no inconsistent saga state, including a stale Redis attempt | Not run |
| G-02 | Unit tests exist and pass for aggregates, lifecycle, qualification, bay compatibility, strategies, interval conflicts, saga transitions, and compensation | Not run. Qualification and lifecycle oracles blocked |
| G-03 | Integration tests exist and pass for API, PostgreSQL, migrations, Redis, RabbitMQ, outbox, inbox, and reservation transactions | Not run |
| G-04 | Architecture tests exist and pass for Clean Architecture dependencies, no cross-service database, and no shared EF entities | Not run |
| G-05 | Contract tests exist and pass against the agreed gateway, HTTP, and event schemas | Not run. Schema missing |
| G-06 | No open Critical or High defect against the booking invariant, or a written waiver | Not run. No defect log because no execution |
| G-07 | Idempotency: duplicate HTTP create and duplicate inbox delivery do not create two appointments | Not run |
| G-08 | Confirmed appointment has technician and bay; failed persist does not leave a permanent hold beyond the agreed TTL | Not run. TTL undefined (BQ-01) |

### Entry criteria

- [ ] BQ-01 through BQ-08 are answered or risk-accepted (G-00).
- [ ] A .NET 10 solution builds.
- [ ] Docker is available for Testcontainers (PostgreSQL, Redis, RabbitMQ) or an equivalent approved local Compose.
- [ ] HTTP and event contracts exist for any contract test included in the run (G-05).
- [ ] Test data is synthetic. No production credentials.

### Exit criteria

- [ ] G-01 through G-08 are evidenced by test results, or a named owner has accepted the specific residual risk in writing.
- [ ] G-01 evidence shows the single-winner result under parallel overlapping requests, not a sequential simulation.
- [ ] No unwaived Critical or High defect remains against double-booking, partial appointment, or saga inconsistency.
- [ ] Traceability from J-001–J-006 to automated tests is present in the test-case or test-name map.
- [ ] The report states what was not run.

Current exit status: not met. Strategy remains Draft. Nothing has been executed.

### Suspension and resumption criteria

- Suspend when: the implementation decides availability from Redis; reservation of technician and bay is not a single database transaction; clarification answers change the booking predicate; or the concurrency test cannot start containers.
- Resume when: PostgreSQL is restored as the authority, the changed rule is written into the prompt or clarification log, this strategy is updated, and the affected gates are not run again until the new oracle is in the tests.

## 9. Defect and Risk Escalation

- Severity rules:
  - Critical: overlapping confirmed assignments, appointment without resources, saga state that contradicts the database, or a cache-authorized booking.
  - High: idempotency failure, compensation that strands a hold or cancels a committed booking contrary to BQ-07, authorization bypass, exclusion constraint missing.
  - Medium: wrong 409 body, non-boundary interval defect with a workaround, notification content defect when email is best-effort.
  - Low: naming, missing trace attribute, test-data hygiene.
- Escalation path: Test records the defect with reproduction notes. Development fixes. Critical and High block G-06. Product accepts residual risk only in writing.
- Release decision owner: Product owner for the assessment, advised by Test. A gate cannot be declared passed by this strategy document.
- Residual risk acceptance: Excluded UI accessibility and excluded performance SLAs remain open until Product accepts them for this backend-only stage. Undefined booking rules (BQ-01–BQ-08) are not residual risk. They block test-case finalization.

## 10. Assumptions, Constraints, and Open Questions

| Type | Description | Owner | Resolution / due date |
|---|---|---|---|
| Constraint | .NET 10, xUnit, FluentAssertions, NSubstitute or Moq, Testcontainers, WebApplicationFactory, architecture tests, contract tests, OpenTelemetry, Docker Compose | Assessment prompt | Binding for implementation and automation |
| Constraint | PostgreSQL is the booking authority. Redis must not decide a booking | S-06 | Test via G-01 and Redis integration |
| Constraint | No distributed database transaction. At-least-once RabbitMQ. Outbox and Inbox | S-08 | Saga and inbox tests |
| Constraint | No cross-service database and no shared EF entities | S-13 | G-04 |
| Assumption | A-01 through A-08 in the requirements report. They are not acceptance criteria | Test | Drop or replace when Product answers |
| Assumption | Concurrency fan-out parameter is at least 10 parallel attempts | Test | Adjust if Product defines “many” |
| Question | BQ-01 Hold expiry versus in-flight saga | Product | Blocks G-08 and compensation oracles |
| Question | BQ-02 Qualification and bay matching strictness | Product | Blocks qualification and bay unit oracles |
| Question | BQ-03 Who can book, for whom, and which vehicle | Product | Blocks authz tests |
| Question | BQ-04 Cancellation policy | Product | Blocks lifecycle completeness |
| Question | BQ-05 Time-zone conversion | Product | Blocks interval oracles |
| Question | BQ-06 Reschedule in or out of scope | Product | Blocks whether a reschedule journey exists |
| Question | BQ-07 Partial failure after confirm | Product | Blocks compensation oracle |
| Question | BQ-08 Clock skew and authoritative clock | Product | Blocks expiry and concurrency timing |
| Question | BQ-09 through BQ-15 (boundary, idempotency scope, states, hours, duration source, notification, contracts) | Product | Block detailed cases in those areas |
| Residual risk | No UI accessibility coverage | Product | Accept for backend scope or add a UI later |
| Residual risk | No performance SLA | Product | Accept for this stage or supply targets and route to the performance-test lifecycle |

## 11. Project Traceability and Handoff

| Project objective or risk | Product / system / release coverage | Test case / automation reference |
|---|---|---|
| J-001, R-001, R-003 | Appointment, Resource, PostgreSQL | TBD. DoD unit + reservation transaction integration + G-01. Not written in this run |
| J-002, R-001 | Appointment API | TBD. Mandatory concurrency test. Not executed |
| J-003, R-002 | Redis, PostgreSQL | TBD. Cache-poison integration. Not executed |
| J-004, R-003, R-004 | Saga, Appointment | TBD. Compensation tests. Oracle blocked by BQ-01 and BQ-07 |
| J-005, R-005 | API, Inbox | TBD. G-07. Key scope blocked by BQ-10 |
| J-006, R-011 | Appointment aggregate | TBD. State transition. Blocked by BQ-04 and BQ-11 |
| J-007, R-008 | Resource, Dealership | TBD. Decision table. Blocked by BQ-02 |
| J-008, R-007 | Gateway, all services | TBD. Authz. Blocked by BQ-03 |
| J-010, R-006 | Dealership zone, PostgreSQL range | TBD. Boundary tests. Blocked by BQ-05 and BQ-09 |
| R-009, R-010 | Solution structure, YARP | TBD. G-04 and contract tests. Blocked by missing solution and BQ-15 |
| RA readiness | Requirements quality | `Report-Requirements-Analysis-Unified-Service-Scheduler.md`. Needs Clarification |

Release tailoring or next artifact:

1. Product answers BQ-01 through BQ-08.
2. Re-check this strategy if any answer changes a gate oracle.
3. Then, and only then, `testing-design-test-case` for the risk-based catalog. That catalog was intentionally not produced in this run.
4. After cases are reviewed, automation may be implemented with the stack in Section 5. `testing-implement-automation` in the workspace skills is Playwright-oriented and does not fit this backend. Backend automation should follow this strategy’s xUnit and Testcontainers plan rather than the Playwright skill, unless a UI is added.
5. Execution evidence goes to a later `testing-task-status` report. Until then every gate stays Not run.

## 12. Strategy Review Checklist

Checklist: `.cursor/skills/testing-test-strategy/references/checklists/test-strategy-review-checklist.md`.

| Check | Status |
|---|---|
| Project scope, products, systems, and lifecycle are clear | Met for the named services. Lifecycle beyond the assessment stage is not defined |
| In-scope and out-of-scope areas are explicit | Met |
| Business objectives and critical journeys are identified | Met, with undefined rules marked |
| Stories and releases are coverage inputs, not separate strategies | Met. No stories exist; the scenario is the input |
| Quality objectives are measurable or linked to observable outcomes | Partial. Booking invariant is observable. Matching, cancel, zone, and post-confirm outcomes are not, until clarifications |
| Assumptions and constraints are recorded | Met |
| Key business and technical risks are identified | Met |
| Risks have impact, likelihood, and priority | Met (qualitative) |
| High-risk areas have planned coverage or documented mitigation | Met as a plan. Not as evidence |
| Functional coverage is addressed | Met as a plan |
| Applicable non-functional coverage is addressed | Met. Security planned. Accessibility and performance SLAs excluded with owners |
| Excluded test types have a documented reason | Met |
| Residual risks have owners | Met. BQ items are blockers, not silently accepted residual risk |
| Test levels and types fit the architecture | Met |
| Techniques fit the rules | Met. Decision tables and state models wait on answers |
| Environment, data, tools, and dependencies are documented | Met. Environment not verified |
| Responsibilities and communication are clear | Met |
| Traceability from risks to coverage is defined | Met, references TBD |
| Entry criteria are measurable | Met |
| Exit criteria are measurable | Met. Current result is not met |
| Suspension and resumption criteria are defined | Met |
| Defect severity and escalation are defined | Met |
| Reporting and release inputs are defined | Met |
| Draft blockers and open questions are visible | Met. Status is Draft |
| Strategy follows the template | Met (Sections 1–11, plus this review record) |
| Claims are supported by the prompt or labeled assumption | Met |
| No unsupported execution results | Met. All gates Not run |
| Handoff is clear | Met |
| Human owner has approved the strategy | Not met. QC run was approved. Strategy approval is a follow-up after BQ-01–BQ-08 |

Companion findings: `working-artifacts/Findings-Test-Strategy-Unified-Service-Scheduler.md`.
