# User Stories — Unified Service Scheduler

## Artifact Header

| Field | Value |
| --- | --- |
| Project/Client | Keyloop Technical Assessment — Scenario A |
| Module/Process/Domain | Booking capability and supporting lookups |
| Artifact Purpose | Provide a small set of vertical stories with Gherkin acceptance criteria, MoSCoW, MVP versus later, and decisions that stay open |
| Audience | Product owner, QA, delivery, solution architect |
| Source Inputs | Stakeholder brief, 2026-11-29. Vision and scope 0.1. Functional decomposition 0.1. TO-BE booking process 0.1. |
| Version/Date | 0.1 / 2026-11-29 |
| Author/Reviewer | Senior Business Analyst (BA Agent) / not yet reviewed |
| Status | Draft — not sprint-signed |

## 1. Story Summary

- Summary: Six stories. Five are the MVP booking slice. One later story covers history. Further work the stakeholder named (reschedule, walk-in, no-show, multi-bay, partial match, cancellation window, booking for someone else) is listed as not accepted, not as hidden acceptance criteria.
- Details:

| ID | Name | Epic | Actor | Priority | Release | Readiness |
| --- | --- | --- | --- | --- | --- | --- |
| US-01 | Verify booking prerequisites | E-01 Book a conflict-free service visit | Customer or service advisor | Must | MVP | Draft. Past time, hours, and time-zone meaning blocked. |
| US-02 | Reserve and confirm an appointment | E-01 | Customer or service advisor | Must | MVP | Draft. Depends on US-01. Selection, match, and time rules use working assumptions. |
| US-03 | Prevent overlapping bookings | E-01 | Customer or service advisor | Must | MVP | Draft. Depends on US-02. Boundary instant uses A-EDGE. |
| US-04 | Expire a hold and compensate a failed booking | E-01 | Clock and booking flow | Must | MVP | Draft. Depends on US-02. TTL uses A-HOLD. States use A-STATES. |
| US-05 | Cancel or complete an appointment | E-01 | Actor permitted by OQ-WHO | Must | MVP | Blocked for permissions and window. Transition table is specified. |
| US-06 | Read appointment and notification history | E-01 | Actor permitted by OQ-WHO | Should | Later | Blocked on OQ-HIST and OQ-WHO. |

Epic outcome: a caller either receives one confirmed visit that has a qualified technician and a suitable bay for the whole duration, or a refusal, conflict, expiry, or compensated failure that does not double-book.

- Source/Evidence: Story map in the functional decomposition. Brief flow.
- Assumptions: A-SEED, A-AUTH, and the assumptions cited on each story.
- Open Questions: Inherited. Critical path cannot be called ready while OQ-TZ, OQ-WHO, OQ-QUAL, OQ-STATES, OQ-HOURS, and OQ-CANCEL are open. Stories still give testable results for the confirmed rules.

## 2. Context and Assumptions

- Summary: There is no UI and no incumbent system. Stories are channel-neutral. “Screen” means the request and the observable outcome.
- Details: Phase 1 does not specify endpoints, payloads, or schemas beyond the business fields and the mandated conflict signal (HTTP 409) and Idempotency-Key. Stack items in the vision (CSTR-01–CSTR-13) constrain delivery; they are not story tasks.
- Source/Evidence: Vision sections 4 and 7.
- Assumptions:

| ID | Working assumption | If the stakeholder decides otherwise |
| --- | --- | --- |
| A-SEED | Customer, VIN ownership, dealership service, technician, and bay facts can be present before these stories run. Building an admin product is not part of MVP. | Add a master-data story before US-01. |
| A-AUTH | No valid JWT means rejection, no hold, no appointment. | Revise every permission scenario. |
| A-QUAL | Eligibility means every required capability is present. Extras are allowed. Partial match fails. | Replace US-02 eligibility scenarios. |
| A-BAY | One technician and one bay. | Stop and re-slice; do not extend US-02 quietly. |
| A-SELECT | Any eligible pair is a pass. Tests do not require a specific person if more than one pair qualifies. | Add an expected pair only after OQ-SELECT. |
| A-HOLD | Hold lifetime used in tests is 5 minutes. | Change the clock scenario only. |
| A-HOURS | Requested interval must lie inside published dealership hours, compared in the dealership zone. | Delete or rewrite the hours scenario. |
| A-CANCEL | No cancellation window and no fee. | Add window scenarios; do not invent the length now. |
| A-NOTIFY | Notice failure after publish leaves the visit confirmed. | Move notice failure into US-04. |
| A-STATES | Labels pending, confirmed, cancelled, completed, failed are for these criteria only. | Remap US-04 and US-05 when OQ-STATES closes. |
| A-DURATION | Duration is the configured value. No caller override. No buffer. | Change interval length in US-02 and US-03. |
| A-EDGE | End instant is exclusive. Back-to-back visits are allowed. | Flip the boundary scenario in US-03. |
| A-OWNER | Ownership is checked on the attempt. Later ownership change does not rewrite a confirmed appointment. | Add a post-confirm scenario. |
| A-MARKET | No market metric is an acceptance criterion. | None. |

- Open Questions: OQ-TZ, OQ-WHO, OQ-CANCEL, OQ-QUAL, OQ-BAY, OQ-WALK, OQ-NOSHOW, OQ-RESCHED, OQ-HOLD, OQ-SELECT, OQ-STATES, OQ-IDEM, OQ-PAST, OQ-BUFFER, OQ-HOURS, OQ-EDGE, OQ-NOTIFY, OQ-HIST, OQ-HTTP. The architect must not close these in design.

## 3. Preconditions

- Summary: Shared preconditions for the MVP stories.
- Details:
  - Caller presents a JWT that identifies one of CUSTOMER, SERVICE_ADVISOR, or ADMIN, except in the unauthenticated scenario.
  - Under A-SEED, the facts named in a scenario already exist.
  - PostgreSQL is the availability authority. A scenario that mentions the cache sets the cache to the opposite of the durable record on purpose.
  - Reservation states in force: HELD, CONFIRMED, RELEASED, EXPIRED.
  - The entry point does not apply eligibility rules.
- Source/Evidence: Brief.
- Assumptions: A-SEED, A-AUTH.
- Open Questions: OQ-WHO means scenarios say “an authenticated caller” and do not claim a customer may book for another customer.

## 4. Workflow

- Summary: US-01 is steps T-03–T-06. US-02 is the happy path T-01–T-12. US-03 is EX-01. US-04 is EX-02 and EX-03. US-05 is section 4.6 of the process. US-06 is outside the commit path.
- Details: Failure at an early step does not hold a resource (BR-24). Technician and bay are reserved together or not at all (BR-08).
- Source/Evidence: `working-artifacts/diagrams/unified-service-scheduler/to-be-booking-process.md`
- Assumptions: A-STATES for the word “pending”.
- Open Questions: OQ-HOURS may insert a gate at T-06.

## 5. Screen Definition

- Summary: No screen, mockup, or channel was requested. The contract below is the business request, not an API design.
- Details:

| Field | Meaning | Mandatory on create | Default | Allowed values | Validation | Editable later | Visible |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Customer | Person the visit is for | Yes | None | A known customer | Unknown customer stops the flow before any hold | Not in these stories | In the appointment |
| Vehicle | VIN owned by that customer | Yes | None | A known VIN | Ownership must match the customer | Not in these stories | In the appointment |
| Dealership | Workshop that will do the work | Yes | None | A known dealership | Resources must belong to it | No | In the appointment |
| Service type | Work configured at that dealership | Yes | None | A configured type | Must yield a duration and requirements | No | In the appointment |
| Requested date/time | When the visit should start | Yes | None | Interpretation is OQ-TZ | Past time is OQ-PAST. Hours are A-HOURS / OQ-HOURS. | No reschedule story | Stored in UTC; zone retained |
| Idempotency-Key | Identity of this create attempt | Yes | None | Caller-supplied | Same key and same request → one appointment | No | Not a business field on the visit |
| Technician | Chosen by the product | No — not on the request | Eligible pair under A-SELECT | One technician | Qualified, scheduled, same dealership, free for the whole duration | No | On the confirmed appointment |
| Bay | Chosen by the product | No — not on the request | Eligible pair under A-SELECT | One bay | Suitable, same dealership, free for the whole duration | No | On the confirmed appointment |

Confirmed appointment shows customer, vehicle, technician, bay, and service type. Conflict is HTTP 409. Other refusal codes are OQ-HTTP and must not be 409.

- Source/Evidence: Brief request shape and appointment link.
- Assumptions: A-SELECT, A-BAY, A-DURATION.
- Open Questions: OQ-TZ, OQ-PAST, OQ-HTTP, OQ-WHO.

## 6. Acceptance Criteria

- Summary: Gherkin below is the acceptance criteria. Positive, negative, boundary, permission, and state cases are included. Where a rule is undecided, the scenario asserts that the product must not invent one.
- Details: Story bodies in this document.
- Source/Evidence: Brief, process exceptions EX-01–EX-09.
- Assumptions: Per story.
- Open Questions: Per story.

## 7. NFR and Dependencies

- Summary: Non-functional outcomes that a tester can observe without a design.
- Details:

| ID | Statement | Applies to |
| --- | --- | --- |
| NFR-01 | Two overlapping attempts, including simultaneous ones, produce at most one confirmed appointment for that resource use | US-03 |
| NFR-02 | A repeated create with the same Idempotency-Key and the same request does not create a second appointment | US-02 |
| NFR-03 | A duplicated confirmation or compensation message does not create a second confirmed appointment or a new hold for that attempt | US-04 |
| NFR-04 | If the cache says a resource is free and the durable store says it is not, the booking does not confirm | US-03 |
| NFR-05 | A booking attempt ends in exactly one of: confirmed, refused before hold, conflict, expired, or failed after compensation | US-01–US-04 |
| NFR-06 | Overlap conflict is HTTP 409. Non-conflicts are not 409. | US-01, US-03 |

Dependencies: US-01 before US-02. US-02 before US-03, US-04, and US-05. US-06 after a confirmed or failed attempt exists. D-02 (open decisions) blocks signing US-05 and any scenario tagged Open.

- Source/Evidence: Brief constraints on 409, idempotency, PostgreSQL, at-least-once, saga.
- Assumptions: A-NOTIFY, A-EDGE.
- Open Questions: OQ-HTTP, OQ-IDEM.

## 8. Open Questions

- Summary: The architect must not silently decide the following. They are repeated here so story acceptance cannot be “completed” by a design note.
- Details:

| ID | Question | Story affected |
| --- | --- | --- |
| OQ-TZ | Local wall time or UTC input; DST gap and overlap; hours compared in which zone | US-01, US-02 |
| OQ-WHO | Who may book, cancel, or complete for whom and at which dealership | US-01–US-06 |
| OQ-CANCEL | Cancellation window, fee, or notice | US-05 |
| OQ-QUAL | Full match, superset, or partial qualification/capability match | US-02 |
| OQ-BAY | Multi-bay jobs | Out of scope. Not US-02. |
| OQ-WALK | Walk-ins | Out of scope |
| OQ-NOSHOW | No-show state | Out of scope |
| OQ-RESCHED | Reschedule versus cancel plus new booking | Out of scope |
| OQ-HOLD | Is 5 minutes required or an example | US-04 |
| OQ-SELECT | Which eligible pair is chosen | US-02 |
| OQ-STATES | Appointment states versus reservation states versus pending/failed | US-04, US-05 |
| OQ-IDEM | Same key, different body; replay of a conflict | US-02 |
| OQ-PAST | Requested time in the past | US-01 |
| OQ-BUFFER | Buffers added to duration | US-02, US-03 |
| OQ-HOURS | Whether hours are a gate; breaks; error versus conflict | US-01 |
| OQ-EDGE | Whether the end instant is exclusive | US-03 |
| OQ-NOTIFY | Notice failure after publish | US-02, US-04 |
| OQ-HIST | What history contains and how long it is kept | US-06 |
| OQ-HTTP | Status codes other than 409 | US-01, US-04, US-05 |

- Source/Evidence: Vision section 9.
- Assumptions: Working assumptions are not answers.
- Open Questions: This section.

---

## Epic E-01 — Book a conflict-free service visit

As a dealership, we want a visit confirmed only when a qualified technician and a suitable bay are held for the entire service, so that the diary does not promise work the workshop cannot do.

## US-01 — Verify booking prerequisites

**Story.** As a customer or service advisor, I want the scheduler to check the customer, the vehicle ownership, and the dealership service before anything is reserved, so that an invalid request never holds a technician or a bay.

**Priority.** Must. **Release.** MVP. **Traces.** F-01, F-02, F-03, F-04, F-17, FN-01–FN-04, BR-01, BR-24, T-03–T-06.

**Value.** The caller learns the request is not bookable, and capacity is unchanged.

**Assumptions.** A-SEED, A-AUTH, A-DURATION, A-HOURS (hours scenario only), A-OWNER.

**Preconditions.** Facts in each scenario exist. No reservation is held for this attempt at the start.

**Workflow.** Stop at the first failed check. Do not call resource reservation.

**Out of scope.** Choosing a technician or bay. HTTP codes other than “not 409”. Master-data maintenance UI. Booking on behalf of another person (OQ-WHO).

**Edge cases covered.** Missing field, unknown customer, VIN not owned, service not offered, hours under A-HOURS, unauthenticated caller, undecided past time and time-zone rule.

### Acceptance criteria

```gherkin
Feature: Booking prerequisites

  Scenario: A complete request for a known owned vehicle and configured service passes the checks
    Given an authenticated caller
    And customer "C1" exists
    And vehicle "VIN1" is owned by "C1"
    And dealership "D1" offers service type "Oil" with a configured duration and required capabilities
    When the caller requests a booking for "C1", "VIN1", "D1", "Oil", and a requested date/time
    Then the checks finish without holding a technician or a bay
    And the configured duration and required capabilities are the ones available to reservation

  Scenario: A missing business field never holds capacity
    Given an authenticated caller
    When the request omits any of customer, vehicle, dealership, service type, or requested date/time
    Then the booking is refused
    And no reservation is HELD
    And no appointment is persisted
    And the response is not HTTP 409

  Scenario: An unknown customer never holds capacity
    Given an authenticated caller
    And no customer "C-missing" exists
    When the caller requests a booking for "C-missing" and an otherwise complete request
    Then the booking is refused before ownership, service, and resource checks change anything
    And no reservation is HELD
    And the response is not HTTP 409

  Scenario: A vehicle owned by someone else never holds capacity
    Given an authenticated caller
    And customer "C1" exists
    And vehicle "VIN1" is owned by customer "C2"
    When the caller requests a booking for "C1" and "VIN1"
    Then the booking is refused
    And no reservation is HELD
    And no appointment is persisted
    And the response is not HTTP 409

  Scenario: A service the dealership does not offer never holds capacity
    Given an authenticated caller
    And customer "C1" owns vehicle "VIN1"
    And dealership "D1" has no configuration for service type "Gearbox"
    When the caller requests "Gearbox" at "D1"
    Then the booking is refused
    And no reservation is HELD
    And the response is not HTTP 409

  Scenario: The caller cannot supply a different duration
    Given service "Oil" at "D1" is configured for 60 minutes
    When a bookable request names "Oil"
    Then the duration used for any later reservation is 60 minutes
    And a caller-supplied length is not an input on this request

  Scenario: Outside published hours is refused only while assumption A-HOURS stands
    Given A-HOURS is still the working assumption and OQ-HOURS is not decided
    And dealership "D1" is closed for the requested interval in its own time zone
    And the customer, ownership, and service type would otherwise pass
    When the caller submits the request
    Then the booking is refused
    And no reservation is HELD
    And this scenario is withdrawn if the stakeholder decides hours are not a gate

  Scenario: A request without a valid JWT does nothing
    Given the caller has no valid JWT
    When a booking request is submitted
    Then the request is rejected
    And no reservation is HELD
    And no appointment is persisted

  Scenario: Past times and time-zone meaning are not invented
    Given OQ-PAST and OQ-TZ are open
    When a requested date/time is in the past, or falls in a DST gap or overlap
    Then the architect's private rule is not acceptance
    And the scenario stays untestable until the stakeholder decides

  Scenario: Booking for another person is not given a role matrix
    Given OQ-WHO is open
    When the authenticated customer is not the customer named on the request
    Then no story treats a guessed permission as approved
    And this case is not a reason to skip customer and ownership checks once a permitted caller is defined
```

**NFR.** NFR-05, NFR-06.

**INVEST.** Independent of reservation. Negotiable on hours and time zone. Valuable as a refusal. Estimable for the confirmed checks. Small enough for one sprint if OQ-PAST stays excluded. Testable for the decided checks. The time-zone and “who for whom” scenarios are deliberately not testable yet.

## US-02 — Reserve and confirm an appointment

**Story.** As a customer or service advisor, I want a passing request to reserve one qualified technician and one suitable bay for the whole service and then confirm the visit, so that I have a single appointment the workshop can perform.

**Priority.** Must. **Release.** MVP. **Traces.** F-05, F-07, F-08, F-11, F-14, F-15, FN-05, FN-08, T-07–T-12, BR-02–BR-06, BR-08, BR-13.

**Value.** One confirmed appointment naming customer, vehicle, technician, bay, and service type.

**Assumptions.** A-QUAL, A-BAY, A-SELECT, A-DURATION, A-NOTIFY, A-STATES, US-01 checks already pass.

**Preconditions.** US-01 would pass. At least one technician and one bay at that dealership are eligible and free for the whole interval. The pair is not overlapping an existing HELD or CONFIRMED use.

**Workflow.** Atomic hold → persist pending appointment → confirm reservation → publish confirmation → record mock email.

**Out of scope.** Overlap races (US-03). Expiry and crash compensation (US-04). Cancel and complete (US-05). Multi-bay (OQ-BAY). Partial qualification as an accepted match (OQ-QUAL). Ranking technicians (OQ-SELECT). Reschedule (OQ-RESCHED).

**Edge cases covered.** Both resources required; wrong dealership; missing capability; full duration; idempotent replay; UTC storage; notice failure after publish; undecided key/body mismatch.

### Acceptance criteria

```gherkin
Feature: Confirm a performable appointment

  Scenario: A free eligible technician and bay are confirmed together
    Given the prerequisite checks have passed for customer "C1", vehicle "VIN1", dealership "D1", and service "Oil"
    And "Oil" lasts 60 minutes and requires capability "Lube"
    And technician "T1" at "D1" has every required capability, is scheduled for the whole interval, and is free
    And bay "B1" at "D1" has every required capability and is free for the whole interval
    And the caller supplies Idempotency-Key "K1"
    When the caller confirms the booking
    Then one appointment is persisted
    And the appointment links "C1", "VIN1", "T1", "B1", and "Oil"
    And the reservation is CONFIRMED
    And a confirmation is published
    And a mock email is recorded for that confirmation
    And the stored start instant is UTC
    And the dealership time zone is retained with the appointment

  Scenario: The hold is not a separate availability read followed by a later book
    Given the prerequisite checks have passed
    And a technician and a bay are free in the durable store
    When the booking is confirmed
    Then the reservation of both resources is one atomic outcome
    And there is no accepted path that books from a previously returned availability snapshot

  Scenario: The technician is free but not qualified
    Given bay "B1" is suitable and free
    And technician "T1" is free for the interval but lacks a required capability
    And A-QUAL is the working rule
    When the caller requests the booking
    Then no reservation is left HELD
    And no appointment is confirmed

  Scenario: The bay is free but not suitable
    Given technician "T1" is qualified and free
    And bay "B1" lacks a required capability
    When the caller requests the booking
    Then no reservation is left HELD
    And no appointment is confirmed

  Scenario: An eligible resource at another dealership is ignored
    Given the only qualified free technician is at dealership "D2"
    And the request is for dealership "D1"
    When the caller requests the booking
    Then the booking is not confirmed
    And no resource at "D2" is HELD for this request

  Scenario: The resource must cover the entire duration
    Given the service lasts 60 minutes from the requested start
    And the only qualified technician is free for the first 30 minutes only
    When the caller requests the booking
    Then the booking is not confirmed
    And no reservation is left HELD

  Scenario: Extra capabilities still pass under A-QUAL
    Given the technician and the bay each have every required capability plus an unused extra capability
    And both are free for the entire duration at the requested dealership
    When the caller requests the booking
    Then the booking may be confirmed
    And this scenario is invalid if OQ-QUAL forbids a superset

  Scenario: Partial match is not accepted while A-QUAL stands
    Given the technician has only some of the required capabilities
    When the caller requests the booking
    Then the booking is not confirmed
    And a partial match must not be introduced in design while OQ-QUAL is open

  Scenario: Any eligible pair is acceptable
    Given two technician and bay pairs both satisfy A-QUAL and are free
    When the caller requests the booking
    Then the confirmed appointment uses one of those pairs
    And the test does not require a named pair while OQ-SELECT is open

  Scenario: Replaying the same key and the same request returns the original appointment
    Given a booking with Idempotency-Key "K1" was confirmed
    When the same caller repeats the same request with "K1"
    Then the same appointment is returned
    And there is still one appointment
    And there is still one CONFIRMED reservation for that visit

  Scenario: The same key with a different request is undecided
    Given OQ-IDEM is open
    And Idempotency-Key "K1" was already used
    When the same key is sent with a different customer, vehicle, dealership, service, or time
    Then the expected result is not defined here
    And design must not pick a silent winner

  Scenario: Mock email failure after publish does not drop the visit under A-NOTIFY
    Given the reservation is CONFIRMED and the confirmation was published
    And the mock email attempt fails
    When the failure is handled
    Then the appointment stays confirmed
    And the notice is retried
    And the reservation is not RELEASED because of that notice failure
    And this scenario changes if OQ-NOTIFY says otherwise

  Scenario: How the requested clock time is converted stays open
    Given OQ-TZ is open
    When an appointment is stored
    Then UTC storage and retention of the dealership zone are required
    And the rule that turns the requested date/time into that UTC instant is not an architect choice
```

**NFR.** NFR-02, NFR-05.

**INVEST.** Depends on US-01, so not fully independent; it is still one vertical outcome. Negotiable on pair selection and notice failure. Valuable alone as the confirmed visit. Estimable if A-QUAL and A-SELECT stay explicit. Testable on the happy path. Slightly large but splitting the hold from the confirm would hide the user outcome; keep one story.

## US-03 — Prevent overlapping bookings

**Story.** As a service advisor, I want an overlapping request, including one that arrives at the same time, to be refused, so that two customers are never promised the same technician or the same bay.

**Priority.** Must. **Release.** MVP. **Traces.** F-06, F-12, FN-06, EX-01, BR-07, BR-11, NFR-01, NFR-04.

**Value.** At most one confirmed appointment uses a resource at a given overlapping time.

**Assumptions.** A-EDGE, A-DURATION. US-02 happy path exists.

**Preconditions.** A confirmed or HELD use already covers part of the interval, or two requests are submitted together.

**Out of scope.** Changing the existing appointment. Reschedule. Using HTTP 409 for validation errors.

**Edge cases covered.** Partial overlap, either resource busy, simultaneous requests, stale cache, back-to-back boundary, loser holds nothing.

### Acceptance criteria

```gherkin
Feature: No overlapping bookings

  Scenario: A partial overlap on the technician is a conflict
    Given technician "T1" is already HELD or CONFIRMED for 09:00–10:00 UTC
    And the new request needs "T1" for 09:30–10:30 UTC
    And a suitable bay is free
    When the caller submits the new booking
    Then the new booking is not confirmed
    And the response is HTTP 409
    And the existing use of "T1" is unchanged
    And the new attempt leaves no HELD resource

  Scenario: A partial overlap on the bay is a conflict
    Given bay "B1" is already HELD or CONFIRMED during the requested interval
    And a qualified technician is free
    When the caller submits the booking
    Then the response is HTTP 409
    And no new appointment is confirmed
    And no new HELD resource remains

  Scenario: Two simultaneous requests produce one confirmation
    Given one qualified technician and one suitable bay are free for the interval
    When two booking requests that need that same pair are submitted at the same time with different Idempotency-Keys
    Then exactly one request is confirmed
    And the other response is HTTP 409
    And only one appointment exists for that resource use

  Scenario: A stale cache cannot authorise an overlap
    Given the durable store shows technician "T1" CONFIRMED for the interval
    And the cache says "T1" is free
    When a new booking needs "T1" for that interval
    Then the booking is not confirmed
    And the response is HTTP 409

  Scenario: Back-to-back visits are allowed only under A-EDGE
    Given a confirmed visit ends at 10:00 UTC
    And the new request starts at 10:00 UTC
    And A-EDGE is the working assumption
    When the caller submits the new booking
    Then the new booking is not treated as an overlap
    And this scenario is reversed if OQ-EDGE says the end instant is inclusive

  Scenario: The loser of a race does not need compensation
    Given a request lost with HTTP 409 before it held either resource
    Then there is no reservation to release for that loser
    And there is no pending appointment for that loser
```

**NFR.** NFR-01, NFR-04, NFR-06.

**INVEST.** Independent enough to test against a pre-seeded hold. Valuable as the diary guarantee. Estimable. Testable, except the inclusive/exclusive switch stays tagged. Small.

## US-04 — Expire a hold and compensate a failed booking

**Story.** As a service advisor, I want an unfinished booking to free the technician and the bay and to cancel any pending appointment, so that a crash or an abandoned hold does not block the workshop.

**Priority.** Must. **Release.** MVP. **Traces.** F-08, F-10, FN-07, FN-09, EX-02, EX-03, EX-07, BR-09, BR-10, BR-17, BR-18.

**Value.** After failure or expiry the resource can be booked again and there is no confirmable pending visit.

**Assumptions.** A-HOLD (5 minutes), A-STATES, A-NOTIFY (notice failure is not this story).

**Preconditions.** A reservation reached HELD, or a pending appointment was stored, and confirmation did not finish.

**Out of scope.** Compensation of a visit that is already confirmed, except that a duplicate message must not create another one. No-show (OQ-NOSHOW).

**Edge cases covered.** Expiry, failure after hold, failure after persist, duplicate compensation, confirm after expiry, all three compensation outcomes.

### Acceptance criteria

```gherkin
Feature: Expiry and compensation

  Scenario: A hold that is not confirmed expires
    Given a reservation is HELD
    And A-HOLD uses a 5 minute lifetime because OQ-HOLD is open
    And the reservation is not confirmed within that lifetime
    When the lifetime elapses
    Then the reservation is EXPIRED
    And the technician and the bay can be reserved by a new request
    And any pending appointment for that hold is cancelled
    And the booking is marked failed

  Scenario: The 5 minute figure is an example
    Given OQ-HOLD is open
    Then a different configured lifetime is not a defect until the stakeholder sets the value
    And expiry itself is still required

  Scenario: Failure after the hold releases capacity and records failure
    Given both resources are HELD
    And confirmation has not finished
    When the booking fails
    Then the reservation is RELEASED
    And the booking is marked failed
    And no confirmed appointment remains for that attempt

  Scenario: Failure after the appointment is persisted cancels that pending appointment
    Given a pending appointment is stored against a HELD reservation
    And the reservation is not yet CONFIRMED
    When the booking fails
    Then the reservation is RELEASED
    And the pending appointment is cancelled
    And the booking is marked failed
    And the cancelled appointment cannot be confirmed afterwards

  Scenario: Confirming an expired hold is rejected
    Given the reservation is EXPIRED
    When a confirm is attempted for that same hold
    Then the confirm is rejected
    And the reservation stays EXPIRED

  Scenario: A duplicated failure message does not hold the resource again
    Given compensation has already released the reservation and marked the booking failed
    When the same failure or compensation message is delivered again
    Then the booking stays failed
    And the resources are not HELD again for that attempt
    And no second appointment is created

  Scenario: A duplicated confirmation does not create a second visit
    Given the appointment is already confirmed
    When the confirmation message is delivered again
    Then there is still one confirmed appointment
    And the reservation stays CONFIRMED

  Scenario Outline: Compensation always covers the three outcomes when each artifact exists
    Given the in-flight booking has <artifact>
    When compensation runs because the visit is not confirmed
    Then <expected> is true
    Examples:
      | artifact            | expected                                      |
      | a HELD reservation  | the reservation is RELEASED or EXPIRED        |
      | a pending appointment | that appointment is cancelled              |
      | a booking attempt   | the booking is marked failed                  |
```

**NFR.** NFR-03, NFR-05.

**INVEST.** Valuable as the failure outcome. Depends on the hold from US-02. Testable with a forced failure and a clock. State names are the known readiness risk (OQ-STATES).

## US-05 — Cancel or complete an appointment

**Story.** As a permitted user, I want to cancel or complete a confirmed appointment and to be stopped if the transition is illegal, so that the visit history matches the workshop.

**Priority.** Must for the transition rules. **Release.** MVP for those rules. **Readiness.** Blocked for who may act and for any cancellation window.

**Traces.** F-09, FN-10, FN-11, BR-16, process section 4.6.

**Value.** Confirmed visits can be closed or cancelled. Corrupt transitions do not stick.

**Assumptions.** A-CANCEL (no window). A-STATES. The actor in the successful scenarios is “a caller OQ-WHO will permit”. That phrase is not a role matrix.

**Preconditions.** An appointment exists in a known state.

**Out of scope.** Fees, partial refunds, reschedule, no-show, walk-in, cancellation window length, role matrix.

**Edge cases covered.** Cancel confirmed, complete confirmed, illegal sources, repeat complete, capacity released on cancel, undecided window, undecided actor.

### Acceptance criteria

```gherkin
Feature: Appointment lifecycle

  Scenario: A permitted caller cancels a confirmed appointment
    Given an appointment is confirmed
    And A-CANCEL applies because OQ-CANCEL is open
    And the caller is treated as permitted only for this state test
    When the caller cancels the appointment
    Then the appointment becomes cancelled
    And the technician and bay are no longer reserved for that visit
    And no cancellation window is applied

  Scenario: A permitted caller completes a confirmed appointment
    Given an appointment is confirmed
    When a permitted caller completes it
    Then the appointment becomes completed

  Scenario Outline: Illegal transitions do not change the appointment
    Given the appointment is <from>
    When a caller attempts <action>
    Then the attempt is rejected
    And the appointment remains <from>
    Examples:
      | from      | action   |
      | cancelled | complete |
      | cancelled | confirm  |
      | completed | cancel   |
      | completed | complete |
      | failed    | confirm  |
      | failed    | complete |
      | pending   | complete |

  Scenario: A cancellation window is not invented
    Given OQ-CANCEL is open
    When a confirmed appointment is cancelled immediately or long after confirmation
    Then both are accepted under A-CANCEL
    And design must not add a 24 hour or other window that the stakeholder did not set

  Scenario: Who may cancel or complete is not invented
    Given OQ-WHO is open
    When a CUSTOMER, SERVICE_ADVISOR, or ADMIN attempts cancel or complete
    Then a guessed allow-list is not acceptance
    And the state table above is tested with an explicitly permitted test actor once the stakeholder decides
```

**NFR.** None beyond a rejected transition leaving the previous state.

**INVEST.** The state table is testable and small. The story is not ready to sign until OQ-WHO and OQ-CANCEL are closed or explicitly deferred with A-CANCEL and a test actor written into the decision log. Do not split cancel from complete; they are one lifecycle.

## US-06 — Read appointment and notification history

**Story.** As a service advisor, I want to read what happened to a booking and to its mock notice, so that I can explain a confirmed, refused, or failed visit later.

**Priority.** Should. **Release.** Later. Not MVP.

**Traces.** F-16, FN-12, FN-13, CAP-04.

**Value.** Operational explanation after the attempt. Not required to prove the first confirmed booking.

**Assumptions.** A-HIST: an ordered record of outcomes, not a report or dashboard.

**Out of scope.** Analytics, retention period (OQ-HIST), real email content beyond the mock record, management reports.

### Acceptance criteria

```gherkin
Feature: Histories

  Scenario: Appointment history shows the outcomes that already happened
    Given a booking has reached confirmed, conflict, expired, or failed
    And OQ-HIST remains open on retention and the exact event names
    When a permitted caller reads appointment history
    Then the read returns those outcomes in order
    And it does not change the appointment or the reservation

  Scenario: Notification history shows the mock email attempts
    Given a confirmation was published and a mock email was attempted
    When a permitted caller reads notification history
    Then the attempt and its success or failure are visible
    And no live email provider is required

  Scenario: History contents beyond outcomes are not invented
    Given OQ-HIST is open
    Then retention, actor display, and extra audit fields are not acceptance criteria
```

**INVEST.** Independently readable once an attempt exists. Not MVP. Testable at outcome level only.

---

## MVP versus later

| Item | MoSCoW | Release | Stories |
| --- | --- | --- | --- |
| Prerequisite lookups and refusal before hold | Must | MVP | US-01 |
| Atomic confirm of one technician and one bay | Must | MVP | US-02 |
| Overlap including races, 409, durable authority | Must | MVP | US-03 |
| Expiry and compensation, at-least-once | Must | MVP | US-04 |
| Cancel, complete, illegal transitions | Must | MVP, permissions blocked | US-05 |
| Appointment and notification history | Should | Later | US-06 |
| Reschedule | Won't until OQ-RESCHED | Not scheduled | None. Do not implement as cancel plus create inside US-05. |
| Walk-in | Won't until OQ-WALK | Not scheduled | None |
| No-show | Won't until OQ-NOSHOW | Not scheduled | None |
| Multi-bay job | Won't until OQ-BAY | Not scheduled | None |
| Partial qualification as a success | Could only after OQ-QUAL | Not scheduled | Contradicts A-QUAL. No story. |
| Cancellation window | Could only after OQ-CANCEL | Not scheduled | None |
| Real email, payments, parts, UI, reports | Won't | Out of scope | None |

## Definition of Ready for this backlog

A story may enter a sprint only when its scenarios tagged to an open question are either decided or explicitly excluded by the product owner. US-02’s happy path can be developed against A-QUAL and A-SELECT only if those assumptions stay labelled unconfirmed. US-05 must not enter a sprint on the strength of a developer-written role matrix.

## Traceability Table

| ID | Source | Requirement/Rule/Decision | Artifact Link | Owner | Status | Notes |
| --- | --- | --- | --- | --- | --- | --- |
| US-01 | Brief flow T-03–T-06 | F-01–F-04, F-17, BR-01, BR-24 | CAP-01 | Product owner | Draft | Lookups |
| US-02 | Brief flow T-07–T-12 | F-05, F-07, F-11, F-14, F-15 | CAP-02, CAP-03 | Product owner | Draft | Happy path |
| US-03 | Brief overlap and 409 | F-06, F-12, BR-07, BR-11 | EX-01 | Product owner | Draft | |
| US-04 | Brief expiry and saga | F-08, F-10, BR-10, BR-17, BR-18 | EX-02, EX-03 | Product owner | Draft | |
| US-05 | Brief lifecycle | F-09, BR-16 | Process 4.6 | Product owner | Blocked | OQ-WHO, OQ-CANCEL |
| US-06 | Context “history” | F-16 | CAP-04 | Product owner | Later | OQ-HIST |
| — | Decision list | OQ-BAY, OQ-WALK, OQ-NOSHOW, OQ-RESCHED | Vision section 9 | Product owner | Open | No story |

No MVP function from the decomposition is left without a story. FN-12 and FN-13 are intentionally later.

## Risk, Assumption, Issue, Dependency Log

| Type | Description | Impact | Owner | Due Date | Status |
| --- | --- | --- | --- | --- | --- |
| Issue | C-01 pending/failed versus confirm/cancel/complete | US-04 and US-05 labels may change | Product owner | Before design freeze | Open |
| Issue | C-02 hours gate | US-01 hours scenario may be removed | Product owner | Before design freeze | Open |
| Issue | C-03 partial match versus “satisfy” | US-02 eligibility may change | Product owner | Before design freeze | Open |
| Assumption | A-QUAL, A-EDGE, A-HOLD, A-CANCEL, A-NOTIFY, A-SELECT, A-HOURS, A-STATES | Testers may treat them as signed | Product owner | Before sprint | Open |
| Risk | OQ-WHO closed in code by a convenient matrix | Wrong people book or cancel | Architect must not decide | Design review | Open |
| Risk | OQ-RESCHED implemented as a helpful extra | Double hold during a move | Delivery | Backlog control | Open |
| Dependency | US-01 → US-02 → US-03/04/05 | Critical path | Delivery | Sprint plan | Open |
| Dependency | A-SEED data | All MVP stories | Delivery | Before test | Open |

## Approval / Next Actions

| Action | Owner | Due Date | Expected Output |
| --- | --- | --- | --- |
| Answer critical open questions or defer them in writing | Product owner | Before architecture sign-off | Updated OQ status. Deferred items stay out of scope. |
| Keep Won't items out of the solution | Solution architect | Design | No reschedule, walk-in, no-show, or multi-bay behavior |
| Turn unblocked Gherkin into tests | QA | After decisions | Traceable cases for US-01–US-04 |

## Quality checks

| Check | Result |
| --- | --- |
| IDs, actor, value, priority, status | Present on every story |
| Assumptions and preconditions | Present |
| UI | No screens specified; request field table instead |
| Acceptance includes failure, boundary, permission, state | Yes. Undecided cases assert that no rule is invented. |
| Out of scope | On each story and in the MVP table |
| INVEST | Noted per story. US-05 is not sprint-ready. |
| Edge cases from the brief | Conflict, expiry, compensation, partial match, multi-bay, walk-in, no-show, reschedule, time zone, who books for whom, cancellation window |
| Vague words | “Qualified” and “suitable” point at OQ-QUAL. “Fast” and “secure” are not used as acceptance. |
| Market numbers | None |
