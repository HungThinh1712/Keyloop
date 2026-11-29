# TO-BE Process — Book a Dealership Service Appointment

## Artifact Header

| Field | Value |
| --- | --- |
| Project/Client | Keyloop Technical Assessment — Scenario A |
| Module/Process/Domain | Book a dealership service appointment (Unified Service Scheduler) |
| Artifact Purpose | Describe the target booking process, swimlanes, and the conflict, expiry, and compensation exceptions so design and test share one flow |
| Audience | Product owner, service SME, solution architect, QA, delivery |
| Source Inputs | Stakeholder brief, 2026-11-29. Vision and scope 0.1. Functional decomposition 0.1. |
| Version/Date | 0.1 / 2026-11-29 |
| Author/Reviewer | Senior Business Analyst (BA Agent) / not yet reviewed |
| Status | Draft |

## 1. Process Context

- Summary: A customer or service advisor asks for a service visit. The process confirms the appointment only after the customer, the vehicle ownership, and the dealership service are accepted and one technician and one bay at that dealership are reserved together for the whole configured duration. Otherwise it refuses the request, expires the hold, or compensates.
- Details:
  - Process name: Book a dealership service appointment.
  - Business trigger: an authenticated caller submits customer, vehicle, dealership, service type, and requested date/time, with an Idempotency-Key.
  - Start event: booking request received.
  - Successful end: appointment confirmed, reservation CONFIRMED, confirmation published, mock notice recorded. The appointment links customer, vehicle, technician, bay, and service type.
  - Unsuccessful ends: refused before any hold; conflict (HTTP 409) and no new confirmed appointment; hold EXPIRED and booking failed; booking failed after compensation.
  - In-scope actors and systems: Customer, Service advisor, Admin (role exists; duties open), clock, message delivery, and the business responsibilities the stakeholder named (entry point with no rules, customer, vehicle, dealership, resources, appointment, notification).
  - Outcome measure: OBJ-01–OBJ-03. Cancel and complete are follow-on processes in section 4.4, not part of the booking happy path.
- Source/Evidence: Stakeholder brief booking flow and reservation states. Confidence: Confirmed for the step order. Hours gate, time-zone interpretation, match policy, and actor matrix are Open.
- Assumptions: A-QUAL, A-BAY, A-SELECT, A-HOLD, A-HOURS, A-DURATION, A-EDGE, A-NOTIFY, A-AUTH, A-SEED, A-STATES. Each is unconfirmed.
- Open Questions: OQ-TZ, OQ-WHO, OQ-QUAL, OQ-HOLD, OQ-SELECT, OQ-STATES, OQ-IDEM, OQ-HOURS, OQ-EDGE, OQ-NOTIFY, OQ-PAST, OQ-BUFFER, OQ-HTTP.

## 2. Actors and Systems

- Summary: People request and later manage the visit. Business responsibilities hand off facts in a fixed order. The entry point does not decide eligibility. The clock expires holds. Delivery may duplicate messages.
- Details:

| Lane | Kind | Responsibility in this process | Not this lane |
| --- | --- | --- | --- |
| Customer | Person | May submit a booking request | Whether they may book for someone else (OQ-WHO) |
| Service advisor | Person | May submit a booking request | Permission matrix (OQ-WHO) |
| Admin | Person | Named role | No step in the booking happy path is assigned to Admin |
| Entry point | Constraint | Accept the call and pass it on | Any booking rule, reservation, or compensation |
| Customer facts | Business responsibility | Say whether this customer is known | Vehicle, diary, notification |
| Vehicle facts | Business responsibility | Say whether this VIN is owned by this customer | Choosing a bay |
| Dealership facts | Business responsibility | Supply hours, service type, duration, requirements | Holding a resource |
| Workshop resources | Business responsibility | Atomically hold, confirm, release, or expire one technician and one bay | Persisting the appointment |
| Appointment record | Business responsibility | Persist, confirm the visit record, cancel pending, mark failed, reject illegal transitions | Deciding availability from a cache |
| Notification | Business responsibility | Record a mock email after confirmation is published | Real email; deciding the booking |
| Clock | Timer | End a hold that is still HELD when its lifetime elapses | Choosing the TTL (OQ-HOLD) |
| Message delivery | Mechanism | Carry the confirmation at least once | Exactly-once business outcome |

- Source/Evidence: Brief bounded contexts and flow. Lanes are business responsibilities from that list, not a deployment diagram.
- Assumptions: A-SEED (facts exist). A-AUTH (no JWT, no work).
- Open Questions: OQ-WHO. Saga placement among lanes is an architecture choice; the entry-point lane stays empty of rules; the three compensation outcomes stay mandatory.

## 3. AS-IS Flow

- Summary: No current-state booking process is documented. The repository has no application behavior. The brief does not describe today’s workshop diary.
- Details: There is nothing to model as activities, handoffs, or timings. Pain is inferred only from the problem statement: a visit can be promised without both resources, and a check followed by a later book can double-book under simultaneous requests. That pain is the reason for the TO-BE process. It is not an observed AS-IS map.
- Source/Evidence: Repository inventory in the vision. Confidence: Open — absence of evidence.
- Assumptions: None about dealer staff steps.
- Open Questions: A workshop walkthrough was not requested for Phase 1. Do not backfill AS-IS from industry habit.

## 4. TO-BE Flow

- Summary: Validate, verify customer, verify ownership, verify service configuration, atomically reserve, persist, confirm the reservation, publish, then mock-notify. Failures before the hold stop. Failures after the hold compensate. Overlap is a conflict. An abandoned hold expires.
- Details:

### 4.1 Swimlanes — happy path

| Step | Lane | Business action | Input | Output | Handoff |
| --- | --- | --- | --- | --- | --- |
| T-01 | Customer or Service advisor | Submit the booking request and Idempotency-Key | Customer, vehicle, dealership, service type, requested date/time | Request accepted by the entry point | To entry point |
| T-02 | Entry point | Forward the request unchanged | Request, JWT | Same request to the booking flow | No rule applied |
| T-03 | Appointment record (orchestration of checks) | Validate shape | Request | Valid shape, or refusal | Stop on refusal. No hold. |
| T-04 | Customer facts | Verify customer | Customer identity | Verified, or refusal | Stop on refusal |
| T-05 | Vehicle facts | Verify VIN ownership | Vehicle, customer | Owned, or refusal | Stop on refusal |
| T-06 | Dealership facts | Provide duration and required capabilities for the service type | Dealership, service type | Duration and requirements, or refusal | Hours: only if OQ-HOURS confirms A-HOURS |
| T-07 | Workshop resources | Atomically reserve one eligible technician and one eligible bay for the whole interval | Interval, dealership, requirements | Both HELD, or conflict with nothing held | Not a prior availability read |
| T-08 | Appointment record | Persist pending appointment | Customer, vehicle, technician, bay, service type, interval | Pending appointment linked to the hold | Uses A-STATES as a label only |
| T-09 | Workshop resources | Confirm the reservation | HELD reservation | CONFIRMED | If this fails, compensate |
| T-10 | Appointment record | Publish confirmation | Confirmed visit | Confirmation event | At-least-once |
| T-11 | Notification | Record mock email | Confirmation | Notification history entry | Failure after publish follows A-NOTIFY / OQ-NOTIFY |
| T-12 | Customer or Service advisor | Receive the outcome | — | Confirmed appointment or a refusal/conflict/failure | End |

Replay of the same Idempotency-Key and the same request returns the original outcome and does not run a second commit (T-08 onward once).

### 4.2 Diagram

```mermaid
flowchart TB
  subgraph people [Caller]
    startNode([Request submitted])
    outcome([Outcome returned])
  end
  subgraph entry [Entry point - no booking rules]
    forward[Forward request]
  end
  subgraph checks [Customer, vehicle, dealership facts]
    valid{Request shape valid?}
    cust{Customer verified?}
    own{Vehicle owned by customer?}
    cfg{Service config found?}
  end
  subgraph resources [Workshop resources]
    hold{Both resources reserved atomically?}
    confirmHold[Confirm reservation]
    release[Release or expire reservation]
  end
  subgraph appt [Appointment record]
    persist[Persist pending appointment]
    publish[Publish confirmation]
    cancelPending[Cancel pending appointment]
    markFailed[Mark booking failed]
  end
  subgraph notice [Notification]
    mockMail[Record mock email]
  end
  subgraph clock [Clock]
    expired([Hold lifetime elapsed])
  end

  startNode --> forward --> valid
  valid -->|no| outcome
  valid -->|yes| cust
  cust -->|no| outcome
  cust -->|yes| own
  own -->|no| outcome
  own -->|yes| cfg
  cfg -->|no| outcome
  cfg -->|yes| hold
  hold -->|conflict| outcome
  hold -->|HELD| persist --> confirmHold
  confirmHold -->|success| publish --> mockMail --> outcome
  confirmHold -->|failure| release --> cancelPending --> markFailed --> outcome
  persist -->|failure| release --> cancelPending --> markFailed
  expired --> release
  release --> cancelPending
```

The diagram is the business path. It is not a service map.

### 4.3 Conflict exception

| | |
| --- | --- |
| When | Another HELD or CONFIRMED use of the technician or the bay overlaps the requested interval, including when two requests are in flight together. Also when the durable record disagrees with the cache: the durable record wins. |
| Decision | Can both resources be reserved for the entire duration without overlap? |
| Yes | Continue to persist |
| No | Do not confirm an appointment. Return HTTP 409. Leave no new HELD resource. If the attempt never acquired the pair, there is nothing to release. |
| Simultaneous requests | Exactly one attempt may hold a given overlapping use. The other receives the conflict. |
| Partial overlap | Any overlap during the duration is a conflict. A visit that only shares the boundary instant is not a conflict under A-EDGE (open). |
| Wrong dealership or ineligible resource | This is a refusal, not a 409 conflict. 409 is only the overlap conflict (recommendation aligned to the brief; other codes are OQ-HTTP). |

### 4.4 Expiry exception

| | |
| --- | --- |
| When | A reservation is still HELD when its lifetime ends, before confirm. |
| Example lifetime | 5 minutes (A-HOLD). Not a closed decision (OQ-HOLD). |
| Outcome | Reservation becomes EXPIRED. Capacity can be booked by someone else. Any pending appointment for that hold is cancelled. The booking is marked failed. |
| After expiry | Confirming that hold is illegal. A later request must start again and can win the capacity. |
| Happy path | Confirm can happen before the clock fires. Expiry still exists for abandoned and stuck holds. |

### 4.5 Compensation exception

| | |
| --- | --- |
| When | The flow fails after a hold exists or after a pending appointment exists, and the visit is not confirmed. Includes expiry and a failed confirm. |
| Required actions | 1. Release the reservation (RELEASED), or leave it EXPIRED when the clock already expired it. 2. Cancel the pending appointment if one was persisted. 3. Mark the booking failed. |
| Order | Release capacity even if the appointment step failed. Do not leave HELD. Do not leave a pending appointment that can still be confirmed. |
| Not compensation | Refusal before any hold (nothing to undo). Conflict that never held (nothing to undo). Mock-notice failure after a published confirmation (A-NOTIFY: visit stays confirmed; notice retries). |
| At-least-once | A repeated compensation or a repeated confirmation message does not create a second appointment, does not re-hold a released resource for the same attempt, and does not confirm an already failed booking. |

### 4.6 Follow-on: cancel and complete

Not part of the booking commit. After confirmation:

| Action | From | To | Rejection |
| --- | --- | --- | --- |
| Cancel | Confirmed, under A-CANCEL | Cancelled. Capacity is no longer in use. | Any other source state. Window if OQ-CANCEL later adds one. Actor if OQ-WHO forbids the caller. |
| Complete | Confirmed | Completed | Pending, cancelled, failed, expired, or already completed |
| Confirm again | Already confirmed | No change on idempotent replay of the same request; a second distinct booking is a new request | Confirming a cancelled, completed, failed, or expired visit |

State names for pending and failed are A-STATES until OQ-STATES is decided. Reservation states stay HELD, CONFIRMED, RELEASED, EXPIRED.

- Source/Evidence: Brief flow, states, 409, idempotency, saga trio, at-least-once.
- Assumptions: Listed in section 1.
- Open Questions: Listed in section 1. Cancel window is OQ-CANCEL. Reschedule, walk-in, and no-show are not alternate paths in this process.

## 5. Business Rules

- Summary: Rules below are the testable policy inside the process. Open rules are listed as questions, not as fake gates.
- Details:

| ID | Type | Condition | Action | Exception | Owner |
| --- | --- | --- | --- | --- | --- |
| BR-01 | Validation | Request omits customer, vehicle, dealership, service type, or requested date/time | Reject. No hold. | — | Stakeholder brief |
| BR-02 | Rule | No qualified technician is free for the entire duration at that dealership | Do not confirm | Eligible match is OQ-QUAL | Brief |
| BR-03 | Rule | No suitable bay is free for the entire duration at that dealership | Do not confirm | Same | Brief |
| BR-04 | Rule | Technician or bay belongs to another dealership | Reject. Do not hold. | — | Brief |
| BR-05 | Rule | Resource does not satisfy service requirements | Reject. Do not hold. | Partial match undecided | Brief / OQ-QUAL |
| BR-08 | Rule | Reservation | Hold both resources in one atomic step, or hold neither | Check-then-book is forbidden | Brief |
| BR-06 | Rule | Both resources held and later steps succeed | Persist appointment linking customer, vehicle, technician, bay, service type | — | Brief |
| BR-07 | Constraint | Intervals overlap on a HELD or CONFIRMED resource, including simultaneous attempts | One winner. Other gets HTTP 409. | Boundary instant: OQ-EDGE | Brief |
| BR-09 | State | Reservation | Only HELD, CONFIRMED, RELEASED, EXPIRED | — | Brief |
| BR-10 | Timer | Hold not confirmed within lifetime | EXPIRED, then compensation | TTL example only | Brief / OQ-HOLD |
| BR-11 | Constraint | Cache and durable store disagree on availability | Durable store decides | Redis must not authorise a booking | Brief |
| BR-13 | Rule | Same Idempotency-Key and same create request | Return the original outcome. One appointment. | Different body: OQ-IDEM | Brief |
| BR-16 | Workflow | Transition is not an allowed confirm, cancel, or complete | Reject. State unchanged. | Pending/failed labels open | Brief / OQ-STATES |
| BR-17 | Compensation | Booking fails after hold or pending persist | Release, cancel pending, mark failed | Notice failure after publish: OQ-NOTIFY | Brief |
| BR-18 | Constraint | Message delivered more than once | No second confirmed appointment | — | Brief |
| BR-19 | Constraint | Request is at the entry point | No eligibility or diary decision there | — | Brief |
| BR-24 | Workflow | Earlier check failed | Later steps do not run | — | Brief order |
| BR-25 | Rule | Service length | Use configured duration | Buffer: OQ-BUFFER | Inferred A-DURATION |

- Source/Evidence: Brief, carried forward from the vision IDs.
- Assumptions: A-QUAL, A-EDGE, A-HOLD, A-DURATION, A-HOURS, A-NOTIFY.
- Open Questions: Any row that cites an OQ.

## 6. Exceptions

- Summary: Three named exceptions are in scope: conflict, expiry, and compensation. Preconditions failures are stops, not compensations.
- Details:

| ID | Exception | Detected at | Business result | Capacity afterwards | Appointment afterwards | Caller-visible result |
| --- | --- | --- | --- | --- | --- | --- |
| EX-01 | Conflict | T-07 | No new confirmation | Unchanged for the loser | None created for the loser | HTTP 409 |
| EX-02 | Expiry | Clock vs HELD | Booking failed | EXPIRED, then available | Pending appointment cancelled if it existed | Failed booking. Status code not specified (OQ-HTTP). |
| EX-03 | Compensation | After T-07 or T-08, before a durable confirm | Booking failed | RELEASED, or EXPIRED if EX-02 already happened | Pending cancelled; not confirmable | Failed booking |
| EX-04 | Unknown customer | T-04 | Stop | No change | None | Refusal. Not a 409. |
| EX-05 | Ownership mismatch | T-05 | Stop | No change | None | Refusal. Not a 409. |
| EX-06 | Service not configured | T-06 | Stop | No change | None | Refusal. Not a 409. |
| EX-07 | Duplicate delivery | T-10 or EX-03 retry | Same business outcome | No extra hold | No second appointment | Original outcome |
| EX-08 | Illegal lifecycle | After confirmation | Stop | Unchanged | Unchanged | Rejection |
| EX-09 | Notice failure after publish | T-11 | Booking remains confirmed under A-NOTIFY | Stays CONFIRMED | Stays confirmed | Notice retried. Open: OQ-NOTIFY. |

Out of scope as exceptions until decided: walk-in (OQ-WALK), no-show (OQ-NOSHOW), reschedule (OQ-RESCHED), multi-bay shortfall (OQ-BAY), cancellation window breach (OQ-CANCEL).

- Source/Evidence: Brief saga, states, 409, flow order.
- Assumptions: A-NOTIFY, A-STATES, A-HOLD.
- Open Questions: OQ-HTTP, OQ-NOTIFY, OQ-HOLD, OQ-STATES.

## 7. Gap and Improvement Backlog

- Summary: AS-IS cannot be improved from evidence because it was not captured. TO-BE gaps are decisions, not automation ideas.
- Details:

| Gap | TO-BE delta vs undocumented today | Classification |
| --- | --- | --- |
| G-01 | No documented diary to replace | Process gap. Do not invent AS-IS. |
| G-02 | Hours named but not in the step list | Decision C-02 / OQ-HOURS |
| G-03 | Three state languages | Decision C-01 / OQ-STATES |
| G-04 | Hold TTL is an example | Decision OQ-HOLD |
| G-05 | History named, events unnamed | Later slice US-06 / OQ-HIST |
| G-06 | No UI for the flow | Out of scope. The process is channel-neutral. |

Automation candidates are the whole TO-BE path; that is the product, not an RPA overlay. No RPA recommendation is made.

- Source/Evidence: Vision conflicts C-01, C-02, C-04.
- Assumptions: None additional.
- Open Questions: Section 1 list.

## Traceability Table

| ID | Source | Requirement/Rule/Decision | Artifact Link | Owner | Status | Notes |
| --- | --- | --- | --- | --- | --- | --- |
| T-01–T-06 | Brief flow | BR-01, BR-24, F-01–F-04 | US-01 | Product owner | Draft | Lookups |
| T-07 | Brief atomic reservation | BR-02–BR-05, BR-07, BR-08, BR-11 | US-02, US-03 | Product owner | Draft | Conflict EX-01 |
| T-08–T-11 | Brief persist through notify | BR-06, BR-13, BR-18, F-07, F-15 | US-02 | Product owner | Draft | |
| EX-02, EX-03 | Brief expiry and saga | BR-10, BR-17, F-08, F-10 | US-04 | Product owner | Draft | |
| Section 4.6 | Brief lifecycle | BR-16, F-09 | US-05 | Product owner | Draft | OQ-CANCEL, OQ-WHO |
| FN-12, FN-13 | Context names | F-16 | US-06 | Product owner | Later | Not this process’s happy path |

## Risk, Assumption, Issue, Dependency Log

| Type | Description | Impact | Owner | Due Date | Status |
| --- | --- | --- | --- | --- | --- |
| Issue | C-01 state vocabularies disagree | Illegal-transition tests have no approved oracle | Product owner | Before design freeze | Open |
| Issue | C-02 hours versus flow list | Process may gain or lose a gate in silence | Product owner | Before design freeze | Open |
| Assumption | A-HOLD, A-QUAL, A-EDGE, A-HOURS, A-NOTIFY, A-STATES, A-SELECT | Acceptance examples can be mistaken for decisions | Product owner | Before build | Open |
| Risk | R-02 hold ignored because happy path is fast | EXPIRED never implemented | Architect (must not drop it) | Design review | Open |
| Risk | R-03 cache used as the overlap decision | OBJ-02 fails | Architect | Design review | Open |
| Dependency | D-01 master facts exist | Flow cannot pass T-04–T-07 | Delivery | Before test | Open |
| Dependency | D-02 open questions | Several gateways have no expected result | Product owner | Before sprint commit | Open |

## Approval / Next Actions

| Action | Owner | Due Date | Expected Output |
| --- | --- | --- | --- |
| Confirm or replace working assumptions | Product owner | Before architecture sign-off | Closed OQ list or explicit deferrals that stay out of design |
| Do not treat this diagram as a service design | Solution architect | Design phase | Design that preserves outcomes and leaves section 1 questions open |
| Derive tests from EX-01, EX-02, EX-03, and the happy path | QA | After OQ-STATES and OQ-EDGE | Cases with approved expected results |

## Quality checks

| Check | Result |
| --- | --- |
| Objective and end states stated | Yes: confirmed, refused, conflict, expired, compensated failure |
| Actors, handoffs, inputs, outputs | Yes, swimlane table |
| Each decision has a condition | Shape, customer, ownership, config, atomic hold, confirm success |
| Exceptions | Conflict, expiry, compensation, plus stops and duplicates |
| AS-IS separated from TO-BE | AS-IS is explicitly unknown |
| Ambiguity left open | Time zone, who books for whom, cancellation window, partial match, multi-bay, walk-in, no-show, reschedule, hold TTL, pair selection, states, idempotent mismatch, hours, boundary instant, notice failure |
| NFR / security / data / test | JWT assumed required; 409 only for overlap; durable store is the availability authority; duplicate messages are a test; no privacy regime invented |
| Delivery risk | Designing from A-* labels as if they were signed decisions |
