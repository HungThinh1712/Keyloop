# Findings — Test Strategy — Unified Service Scheduler

| Field | Value |
|---|---|
| Strategy ID | TS-USS-A-001 |
| Strategy | `working-artifacts/Test-Strategy-Unified-Service-Scheduler.md` |
| Status | Draft |
| Date | 2026-11-29 |
| Linked analysis | RA-USS-A-2026-11-29, readiness Needs Clarification |
| Execution | None. No test passed. No test was run. |

## Blockers

| ID | Finding | Owner | Action | Residual risk if ignored |
|---|---|---|---|---|
| SF-01 | Strategy cannot move from Draft to Approved while BQ-01–BQ-08 are open. Gates G-00, G-02, G-05, G-07, and G-08 have no deterministic oracle. | Product | Answer the eight questions in the requirements report | Test cases would freeze the wrong booking rules |
| SF-02 | No solution, Compose proof, or test project exists. G-01–G-08 are Not run and must stay Not run. | Development | Build the .NET 10 solution and the DoD tests later | A document could be misread as a test result |
| SF-03 | HTTP and event schemas are absent, so contract-test scope is planned only. | Development / Product | Publish the contract before G-05 is included in a release decision | Integration tests could pass against unpublished payloads |
| SF-04 | Workspace skill `testing-implement-automation` targets Playwright. This product is a backend. Automation handoff is xUnit, FluentAssertions, NSubstitute or Moq, Testcontainers, and WebApplicationFactory, as written in the strategy. | Test / Development | Do not start Playwright for Scenario A unless a UI is added | UI automation would miss the booking invariant |

## Ambiguities carried from requirements analysis

F-01 through F-09 are blocking. F-10 through F-16 block detailed cases in their own areas. The strategy does not resolve them by assumption. Assumptions A-01–A-08 are labeled and are not oracles.

## Unsupported claims avoided

- No pass rate, coverage percentage, or defect count is stated.
- “Many” simultaneous users is not converted into a throughput SLA.
- Five minutes is not adopted as the hold TTL.
- Reschedule, cancellation windows, qualification strictness, and post-confirm compensation outcomes are not specified here as product rules.

## Highest-risk scenarios the later catalog must include

These are planning targets, not test cases and not results.

1. Many parallel overlapping bookings for one technician and one bay: one winner, HTTP 409 for the others, one assignment, no partial appointment, saga agrees with PostgreSQL.
2. The same race when Redis still says the slot is free.
3. Appointment insert fails after a hold: resources return by release or by the agreed expiry, and no confirmed appointment remains.
4. Saga crash or retry after confirm, once BQ-07 defines the legal outcome, including at-least-once redelivery.
5. Same `Idempotency-Key` replay does not create a second appointment.
6. Interval boundaries and dealership time zones, once BQ-05 and BQ-09 define the stored range.
7. Unauthorized role and wrong vehicle owner, once BQ-03 defines the matrix.
8. Illegal cancel and complete transitions, and a confirmed appointment missing a technician or bay.

## Approval

Human approval of this strategy: not recorded. The parent QC run was approved to produce the draft only. Next owner action is the clarification set, then a review of TS-USS-A-001.
