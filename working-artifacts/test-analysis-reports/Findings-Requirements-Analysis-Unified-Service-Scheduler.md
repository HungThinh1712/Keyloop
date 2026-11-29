# Findings — Requirements Analysis — Unified Service Scheduler

| Field | Value |
|---|---|
| Analysis ID | RA-USS-A-2026-11-29 |
| Source | Stakeholder master prompt, 2026-11-29 |
| Full report | `working-artifacts/test-analysis-reports/Report-Requirements-Analysis-Unified-Service-Scheduler.md` |
| Readiness | Needs Clarification |
| Execution | None. No tests were run. The repository has no application code. |

Findings are gaps in the prompt. They are not code defects.

| ID | Dimension | Severity | Finding | Evidence | Blocking |
|---|---|---|---|---|---|
| F-01 | Consistency | Blocker | “Before confirm, check resources, then persist” can be implemented as check-then-book. The same prompt requires an atomic POST that holds technician and bay together. | S-03, S-05 | Yes, until the stakeholder confirms the atomic reservation is the only legal enforcement point (BQ related to A-01). |
| F-02 | Ambiguity | Blocker | Hold duration is an example of five minutes. Expiry versus an in-flight saga is undefined, so “release or let it expire” has no deadline. | S-05, S-07 | Yes. BQ-01 |
| F-03 | Ambiguity | Blocker | Qualified technician, suitable bay, and service requirements have no match strictness. | S-03, S-04 | Yes. BQ-02 |
| F-04 | Completeness | Blocker | JWT roles are named. Who may book, cancel, complete, or read is not. | S-02 | Yes. BQ-03 |
| F-05 | Completeness | Blocker | Cancellation policy and the legal appointment state graph are missing. Only “illegal cancel vs complete transitions are rejected” is stated. | S-10 | Yes. BQ-04, BQ-11 |
| F-06 | Ambiguity | Blocker | UTC storage and dealership time zones are both required. Conversion, DST, and hours clipping are undefined. | S-11, S-04 | Yes. BQ-05 |
| F-07 | Completeness | Blocker | Reschedule is neither required nor excluded. | Prompt has no reschedule statement | Yes. BQ-06 |
| F-08 | Consistency | Blocker | Compensation says cancel pending appointment and mark failed. Behavior when failure happens after confirm is undefined. | S-08, S-07, S-10 | Yes. BQ-07 |
| F-09 | Testability | Blocker | Clock authority and skew are undefined, so hold expiry and simultaneous winners have no oracle. | S-05, S-12 | Yes. BQ-08 |
| F-10 | Ambiguity | High | Overlap boundary (touching intervals), buffers, and multi-day spans across closed hours are undefined. | S-03, S-06 | No for readiness of the analysis. Yes before exclusion-constraint test cases. BQ-09 |
| F-11 | Ambiguity | High | `Idempotency-Key` scope, TTL, parallel first-use, and mismatched body are undefined. Inbox idempotency is a separate mechanism. | S-09, S-08 | No for this verdict. Yes before duplicate-create cases. BQ-10 |
| F-12 | Completeness | High | Dealership hours and technician schedules are data in scope, and they are not in the confirm predicate. | S-03, S-04 | BQ-12 |
| F-13 | Completeness | High | End time may come from the client or from service-type duration. “End after start” does not choose. | S-03, S-04, S-10 | BQ-13 |
| F-14 | Completeness | High | Mock email success is not tied to confirm success or to compensation. | S-04, S-08 | BQ-14 |
| F-15 | Dependencies | High | No HTTP or event contracts. Contract tests cannot be frozen. Cross-service calls are required because S-13 forbids a shared database. | S-04, S-13 | BQ-15 |
| F-16 | Testability | High | Vehicle ownership is stored and is not stated as a booking precondition. | S-03, S-04 | Fold into BQ-03 |
| F-17 | Completeness | Medium | Gateway positive duties (auth forwarding, idempotency header, routing) are unspecified. The negative duty (no domain logic) is testable. | S-04 | No |
| F-18 | Completeness | Medium | No measurable latency, throughput, or availability targets. S-12 must stay a correctness test. | S-12, S-13 | No, if performance SLA testing stays excluded |
| F-19 | Completeness | Medium | No privacy, retention, audit, or logging rules for customer, VIN, and email. | S-02, S-04 | No for functional readiness. Open security residual risk |
| F-20 | Testability | Low | “Many” simultaneous attempts has no count. A test design parameter can represent it without changing the product rule. | S-12 | No |
| F-21 | Dependencies | Low | OpenTelemetry is required by the stack constraint and has no required signals. | S-13 | No |
| F-22 | Completeness | Info | Repository contains no product code, so implementation testability and coverage baselines cannot be assessed. | No `.sln`, `.csproj`, or `.cs` under `C:\Keyloop` | Informational |

## Blocking clarification set (must be answered before test-case finalization)

1. BQ-01 Hold TTL and expiry versus an in-flight saga, including the deadline for freeing resources after a failed persist.
2. BQ-02 Qualification and bay-capability matching strictness, including empty requirements.
3. BQ-03 Which role may book, for whom, and for which vehicle.
4. BQ-04 Cancellation policy: who, from which states, and how resources are released.
5. BQ-05 Time-zone conversion, DST, and what timestamps are stored.
6. BQ-06 Whether reschedule is in scope and how the old and new reservations interact.
7. BQ-07 Partial failure after confirm: stay confirmed, fail, or compensate.
8. BQ-08 Which clock is authoritative, and what skew is allowed.

## Readiness

Needs Clarification. F-01 through F-09 leave the critical booking decision without a deterministic expected result.

## Explicit non-actions

- The prompt was not rewritten into a replacement specification.
- No test-case catalog, Playwright assets, page objects, or C# tests were produced.
- No test was executed and none is marked passed.
