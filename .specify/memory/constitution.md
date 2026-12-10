<!--
Sync Impact Report:
- Version change: unversioned → 1.0.0
- Modified principles: none (initial project constitution)
- Added sections: Core Principles (10 principles); Additional Constraints;
  Development Workflow; Governance
- Removed sections: none
- Follow-up TODOs: RATIFICATION_DATE is unknown and must be recorded
-->

# Encurtador Constitution

## Core Principles

### I. Application Service Boundary

HTTP endpoints MUST NOT access the database directly. Every data access initiated by an endpoint
MUST pass through an application service that defines the use-case operation.

### II. HTTP and Domain Separation

Business rules MUST live outside HTTP endpoints and HTTP handlers. Endpoint and handler code MUST
only parse requests, invoke application services, and translate results into HTTP responses.

### III. EF Core Persistence

Persistence MUST use Entity Framework Core. EF Core provider selection MUST be configurable, and
domain and application code MUST NOT contain provider-specific or ad hoc SQL. Database access MUST
remain behind application-defined repository or persistence abstractions.

### IV. Unit Testing of Business Rules

Every business rule MUST have unit tests written with xUnit. Unit tests MUST cover the rule's
representative valid and invalid outcomes so the rule can be verified independently of HTTP.

### V. Integration Testing of Happy Paths

Every HTTP endpoint MUST have at least one integration test that proves its happy path through the
running Minimal API pipeline. The test MUST verify a successful response and externally observable
result.

### VI. Validation Error Contract

Every validation error MUST return HTTP 400 Bad Request with a `ProblemDetails` response body.
Validation MUST use this contract consistently across every endpoint and application boundary.

### VII. Dependency Justification

A new dependency MUST NOT enter the solution unless its purpose, alternatives considered, and
project impact are documented in the implementation plan. The default MUST be an existing project
dependency or standard library before a new package is justified.

### VIII. Language and Naming

Class names and file names MUST be in English. User-facing and API error messages MUST be in
Portuguese, including Portuguese validation and domain error descriptions.

### IX. Commit Attribution

Every commit MUST use `tipo(escopo): descrição`, followed by or containing the requirement
identifier. The type, scope, description, and requirement identifier MUST be present and readable.

### X. Constitution Authority

The constitution MUST prevail over plans and implementation choices. If a plan contradicts the
constitution, the plan MUST be changed; the constitution MUST only be changed through this
document's Governance process.

## Additional Constraints

The project MUST use .NET 10 and C# Minimal APIs. Provider-specific infrastructure and EF Core
configuration MUST remain replaceable. SQL MUST NOT be scattered across endpoints, handlers,
domain types, or application services.

## Development Workflow

Plans MUST document any new dependency before implementation. Specifications and plans MUST be
reviewed against all principles before tasks are created. Implementation MUST preserve the
application-service boundary, HTTP/domain separation, validation contract, testing gates, and
naming rules.

All commits MUST include the requirement identifier and follow the required commit format.
Pull requests and reviews MUST verify compliance with this constitution and identify any
constitution conflict as a plan defect.

## Governance

This constitution supersedes conflicting repository conventions and implementation plans. Amendments
require documentation of the change, rationale, version increment, and migration impact when
applicable.

- MAJOR: Remove or redefine an existing principle or governance rule incompatibly.
- MINOR: Add a principle or section, or materially expand existing guidance.
- PATCH: Clarify wording or correct typos without changing governance meaning.

Constitution compliance MUST be reviewed for every specification, plan, implementation, pull
request, and commit. The last validated plan controls implementation only while it remains
consistent with this constitution.

**Version**: 1.0.0 | **Ratified**: TODO(RATIFICATION_DATE): record original adoption date
| **Last Amended**: 2026-12-08
