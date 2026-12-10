---
description: "Implementation tasks for Encurtador de Links"
---

# Tasks: Encurtador de Links

**Input**: Design documents from `specs/001-encurtador-links/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)

**Tests**: Test tasks are included because the constitution requires xUnit unit coverage for business rules and HTTP integration coverage for each endpoint. Each story's tests must be written and run to confirm they fail before implementing that story.

**Organization**: Tasks are grouped by user story so each feature increment can be verified independently.

## Phase 1: Setup

**Purpose**: Create the .NET solution and projects used by all stories.

- [X] T001 Create the .NET 10 solution, API, Application, Infrastructure, unit-test, and integration-test projects with project references in `LinkShortener.sln`, `Directory.Build.props`, `src/LinkShortener.Api/LinkShortener.Api.csproj`, `src/LinkShortener.Application/LinkShortener.Application.csproj`, `src/LinkShortener.Infrastructure/LinkShortener.Infrastructure.csproj`, `tests/LinkShortener.UnitTests/LinkShortener.UnitTests.csproj`, and `tests/LinkShortener.IntegrationTests/LinkShortener.IntegrationTests.csproj`.
- [X] T002 [P] Add the EF Core SQLite provider to `src/LinkShortener.Infrastructure/LinkShortener.Infrastructure.csproj` and the private EF Core Design tooling reference to the API startup project `src/LinkShortener.Api/LinkShortener.Api.csproj`, both aligned to major version 10.
- [X] T003 [P] Add `Microsoft.NET.Test.Sdk`, `xunit`, and `xunit.runner.visualstudio` package references to `tests/LinkShortener.UnitTests/LinkShortener.UnitTests.csproj`.
- [X] T004 [P] Add `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`, and `Microsoft.AspNetCore.Mvc.Testing` package references to `tests/LinkShortener.IntegrationTests/LinkShortener.IntegrationTests.csproj`.

---

## Phase 2: Foundational

**Purpose**: Establish shared domain, persistence, application, and test-host foundations required by every story.

**Checkpoint**: Complete this phase before beginning user-story work.

- [X] T005 Create the `ShortLink` entity in `src/LinkShortener.Application/Links/ShortLink.cs`. Implement `ShortLink.Id` per [data-model.md](data-model.md#entity-shortlink), `ShortLink.Code` per [data-model.md](data-model.md#entity-shortlink), `ShortLink.NormalizedCode` per [data-model.md](data-model.md#entity-shortlink), `ShortLink.DestinationUrl` per [data-model.md](data-model.md#entity-shortlink), `ShortLink.ExpiresAtUtc` per [data-model.md](data-model.md#entity-shortlink), and `ShortLink.AccessCount` per [data-model.md](data-model.md#entity-shortlink).
- [X] T006 [P] Define persistence operations for code lookup, availability checks, creation, conditional access increment, and statistics in `src/LinkShortener.Application/Links/ILinkRepository.cs`.
- [X] T007 [P] Configure the EF Core model in `src/LinkShortener.Infrastructure/Persistence/LinksDbContext.cs`: map `ShortLink.Id` per [data-model.md](data-model.md#entity-shortlink), `ShortLink.Code` per [data-model.md](data-model.md#entity-shortlink), `ShortLink.NormalizedCode` per [data-model.md](data-model.md#entity-shortlink), `ShortLink.DestinationUrl` per [data-model.md](data-model.md#entity-shortlink), `ShortLink.ExpiresAtUtc` per [data-model.md](data-model.md#entity-shortlink), and `ShortLink.AccessCount` per [data-model.md](data-model.md#entity-shortlink); create the unique index on `NormalizedCode`.
- [X] T008 Implement the foundational `LinkRepository` operations in `src/LinkShortener.Infrastructure/Persistence/LinkRepository.cs` for `ILinkRepository` (lookup, availability, creation, and statistics), including provider-specific unique-constraint translation inside Infrastructure; leave the conditional access increment for User Story 2 tests and implementation.
- [X] T009 Register the SQLite `LinksDbContext` and `LinkRepository` behind `Database:Provider` and `ConnectionStrings:Links` in `src/LinkShortener.Infrastructure/Persistence/DependencyInjection.cs`; fail explicitly for an unsupported provider instead of silently selecting a fallback.
- [X] T010 Define the application operation records and service surface in `src/LinkShortener.Application/Links/LinkOperations.cs` and `src/LinkShortener.Application/Links/LinkService.cs` for create, redirect, and statistics outcomes; add `ILinkCodeGenerator.Generate()` to `src/LinkShortener.Application/Links/ILinkCodeGenerator.cs`. Keep service methods as compiling unimplemented stubs so story tests can be authored against stable signatures.
- [X] T011 Configure the API composition root in `src/LinkShortener.Api/Program.cs` to register Infrastructure services and `TimeProvider.System`, load provider/connection configuration, apply migrations at startup, and expose `Program` for `WebApplicationFactory` tests. Register `LinkService` and its code generator with the creation endpoint in T019 once the generator implementation exists.
- [X] T012 Generate and apply the initial SQLite EF Core migration under `src/LinkShortener.Infrastructure/Persistence/Migrations/Sqlite/`, mapping `ShortLink.Id`, `ShortLink.Code`, `ShortLink.NormalizedCode`, `ShortLink.DestinationUrl`, `ShortLink.ExpiresAtUtc`, and `ShortLink.AccessCount` to their canonical definitions in [data-model.md](data-model.md#entity-shortlink), using the configured startup project `src/LinkShortener.Api/Program.cs`.
- [X] T013 Create `LinkShortenerApiFactory` in `tests/LinkShortener.IntegrationTests/LinkShortenerApiFactory.cs` to host the real Minimal API with an isolated SQLite file, apply migrations at startup, configure the public base URL, and reuse the database path for restart-persistence tests.

---

## Phase 3: User Story 1 - Criar link curto (Priority: P1)

**Goal**: Accept a valid destination and optional custom code/expiration, persist the link, and return a shareable short URL.

**Independent Test**: POST a valid destination and verify HTTP 201 with a 7-character generated code; verify custom-code creation and that invalid URL/code/expiration and duplicate custom code return HTTP 400 ProblemDetails in Portuguese.

### Tests for User Story 1

- [X] T014 [P] [US1] Add xUnit tests in `tests/LinkShortener.UnitTests/Links/CreateLinkTests.cs` for valid creation, custom codes, URL/code/expiration validation (including URL lengths 2048 and 2049), duplicate custom-code rejection, and generated-code collision retry using fake repository and generator dependencies; add direct `LinkCodeGenerator` unit tests in `tests/LinkShortener.UnitTests/Links/LinkCodeGeneratorTests.cs` for 7-character output from the exact allowed alphabet; run tests against stubs and confirm they fail.
- [X] T015 [P] [US1] Add HTTP integration tests in `tests/LinkShortener.IntegrationTests/Links/CreateLinkEndpointTests.cs` asserting generated codes match the exact seven-character allowed alphabet, custom codes return successfully, invalid URL/code/expiration return HTTP 400, and concurrent creation requests for the same custom code produce exactly one success and one HTTP 400; run them against the unmapped endpoint and confirm they fail.

### Implementation for User Story 1

- [X] T016 [P] [US1] Implement the cryptographically secure `LinkCodeGenerator` in `src/LinkShortener.Application/Links/LinkCodeGenerator.cs`, generating `ShortLink.Code` according to [data-model.md](data-model.md#entity-shortlink) and the configured allowed alphabet.
- [X] T017 [P] [US1] Implement `LinkService.CreateAsync` in `src/LinkShortener.Application/Links/LinkService.cs`, validating and creating links according to `ShortLink.Code` ([data-model.md](data-model.md#entity-shortlink)), `ShortLink.NormalizedCode` ([data-model.md](data-model.md#entity-shortlink)), `ShortLink.DestinationUrl` ([data-model.md](data-model.md#entity-shortlink)), `ShortLink.ExpiresAtUtc` ([data-model.md](data-model.md#entity-shortlink)), and the initial `ShortLink.AccessCount` ([data-model.md](data-model.md#entity-shortlink)); check availability before insert, handle database uniqueness races, and retry generated-code collisions with an explicit failure if retries are exhausted.
- [X] T018 [P] [US1] Define `CreateLinkRequest` and `CreateLinkResponse` in `src/LinkShortener.Api/Contracts/Links/CreateLinkRequest.cs` and `src/LinkShortener.Api/Contracts/Links/CreateLinkResponse.cs` to match the creation schema in `specs/001-encurtador-links/contracts/openapi.yaml`.
- [X] T019 [US1] Register `ILinkCodeGenerator` with `LinkCodeGenerator` and map `POST /api/links` in `src/LinkShortener.Api/Program.cs` and `src/LinkShortener.Api/Endpoints/LinksEndpoints.cs`; map successful creation to HTTP 201 and validation/duplicate-code outcomes to HTTP 400 ProblemDetails with Portuguese messages.
- [X] T020 [US1] Run the creation unit and integration suites in `tests/LinkShortener.UnitTests/Links/CreateLinkTests.cs` and `tests/LinkShortener.IntegrationTests/Links/CreateLinkEndpointTests.cs`; fix failures and confirm the independent test criteria for User Story 1.

**Checkpoint**: Link creation works independently, including persistent storage and all creation validation.

---

## Phase 4: User Story 2 - Acessar o destino por link curto (Priority: P1)

**Goal**: Redirect active links, increment their counts exactly once, and refuse expired or unknown links without counting them.

**Independent Test**: Seed a link in SQLite, request its short route, and verify 302 plus the destination and an increment of one; verify expired links return 410 without changing the count, unknown links return 404, and persisted links survive a service restart.

### Tests for User Story 2

- [X] T021 [P] [US2] Add xUnit tests in `tests/LinkShortener.UnitTests/Links/RedirectLinkTests.cs` for active, expired, and missing links; assert the service requests the repository's conditional increment only for an active link and does not redirect when the update affects zero rows; run against the service stub and confirm failure.
- [X] T022 [P] [US2] Add HTTP integration tests in `tests/LinkShortener.IntegrationTests/Links/RedirectLinkEndpointTests.cs` for 302/Location/Cache-Control behavior, unknown and expired codes, no count on expiry, exactly 100 successful concurrent accesses with no lost increments, and count/destination survival after restarting the API with the same SQLite file; run before route and conditional repository update implementation and confirm failure.

### Implementation for User Story 2

- [X] T023 [US2] Implement `LinkService.RedirectAsync` in `src/LinkShortener.Application/Links/LinkService.cs` and the repository's conditional increment in `src/LinkShortener.Infrastructure/Persistence/LinkRepository.cs`, using `ShortLink.NormalizedCode` ([data-model.md](data-model.md#entity-shortlink)), immutable `ShortLink.DestinationUrl` ([data-model.md](data-model.md#entity-shortlink)), active `ShortLink.ExpiresAtUtc` ([data-model.md](data-model.md#entity-shortlink)), and atomic `ShortLink.AccessCount` ([data-model.md](data-model.md#entity-shortlink)); recheck expiration in the database update before returning a redirect outcome.
- [X] T024 [US2] Add `GET /{code}` to `src/LinkShortener.Api/Endpoints/LinksEndpoints.cs`; return HTTP 302 with `Location` and `Cache-Control: no-store` for a successful atomic increment, 410 ProblemDetails for an expired link, and 404 ProblemDetails for an unknown code.
- [X] T025 [US2] Run the redirect unit and integration suites in `tests/LinkShortener.UnitTests/Links/RedirectLinkTests.cs` and `tests/LinkShortener.IntegrationTests/Links/RedirectLinkEndpointTests.cs`; fix failures and confirm the independent test criteria for User Story 2.

**Checkpoint**: Shared links redirect correctly and persist the access count without counting expired attempts.

---

## Phase 5: User Story 3 - Consultar acessos (Priority: P2)

**Goal**: Let anyone who knows a short code read its accumulated count, including after expiration.

**Independent Test**: Seed a link with a known count, call the public statistics route without credentials, and verify the exact count; verify expired links retain readable counts and unknown codes return 404.

### Tests for User Story 3

- [X] T026 [P] [US3] Add xUnit tests in `tests/LinkShortener.UnitTests/Links/GetLinkStatsTests.cs` for existing, expired, and unknown links; assert that reads return the stored count without invoking an increment or requiring a management key, and confirm the service stub fails.
- [X] T027 [P] [US3] Add HTTP integration tests in `tests/LinkShortener.IntegrationTests/Links/GetLinkStatsEndpointTests.cs` for public access without credentials, exact count, expired-link count retention, and 404 for an unknown code; run before route implementation and confirm failure.

### Implementation for User Story 3

- [X] T028 [US3] Implement `LinkService.GetStatsAsync` in `src/LinkShortener.Application/Links/LinkService.cs`, looking up `ShortLink.NormalizedCode` ([data-model.md](data-model.md#entity-shortlink)) and returning `ShortLink.AccessCount` ([data-model.md](data-model.md#entity-shortlink)) without changing it or rejecting an existing link solely because it expired.
- [X] T029 [US3] Add `LinkStatsResponse` in `src/LinkShortener.Api/Contracts/Links/LinkStatsResponse.cs` and `GET /api/links/{code}/stats` to `src/LinkShortener.Api/Endpoints/LinksEndpoints.cs`, returning the public count without authentication or a management key and mapping an unknown code to HTTP 404 ProblemDetails.
- [X] T030 [US3] Run the statistics unit and integration suites in `tests/LinkShortener.UnitTests/Links/GetLinkStatsTests.cs` and `tests/LinkShortener.IntegrationTests/Links/GetLinkStatsEndpointTests.cs`; fix failures and confirm the independent test criteria for User Story 3.

**Checkpoint**: The creator and anyone who knows the code can read the stored count without changing it.

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Keep design artifacts accurate and validate the complete feature.

- [X] T031 [P] Reconcile the implemented request/response fields and status codes with `specs/001-encurtador-links/contracts/openapi.yaml`.
- [X] T032 [P] Verify and update commands, configuration keys, and expected responses in `specs/001-encurtador-links/quickstart.md` against the implemented application.
- [X] T033 Run `dotnet test LinkShortener.sln` and execute every scenario in `specs/001-encurtador-links/quickstart.md`; resolve failures before declaring the feature complete.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No prerequisites. T002, T003, and T004 can run in parallel after T001.
- **Foundational (Phase 2)**: Depends on Setup. T006 and T007 can run in parallel after T005; the repository, provider registration, migration, API host, and test factory follow their listed prerequisites. This phase blocks all user stories.
- **User Stories (Phases 3–5)**: Each depends on the Foundational phase. Tests are written first and confirmed failing before that story's implementation.
- **Polish (Phase 6)**: Depends on all three user stories.

### User Story Dependencies

- **US1 (P1)**: Starts after Foundation; creates the stored links needed by normal user workflows.
- **US2 (P1)**: Starts after Foundation and is scheduled after US1 because both extend `LinkService.cs` and `LinksEndpoints.cs`; it can still be tested independently using a seeded SQLite link.
- **US3 (P2)**: Starts after Foundation and is scheduled after US2 to avoid concurrent edits to those same service/endpoint files; it can be tested independently using a seeded link and count.
- These are implementation-order dependencies caused by shared files and priority, not a requirement that US3's read operation depend on a prior redirect.

### Within Each User Story

- Write and run the story's xUnit tests before implementing the behavior; service method signatures are scaffolded in Foundation so unit tests can compile and fail on behavior.
- Keep each story's tests, service behavior, endpoint mapping, and verification within that story's phase.
- The SQLite entity and repository are shared Foundation work; do not duplicate them in story phases.

### Parallel Opportunities

- T002/T003/T004 modify separate project files after T001.
- T006 and T007 modify separate application and infrastructure files after T005.
- Each story's unit and integration test files are independent and can be authored in parallel.
- T016, T017, and T018 touch separate files after US1 tests are established.
- T031 and T032 update separate documentation artifacts.

## Parallel Examples

### User Story 1

```text
Run in parallel after Foundation:
T014 CreateLinkTests.cs (unit tests)
T015 CreateLinkEndpointTests.cs (HTTP integration tests)

After both tests fail as expected, implementation tasks T016, T017, and T018 can run in parallel.
```

### User Story 2

```text
Run in parallel after US1 is complete:
T021 RedirectLinkTests.cs (unit tests)
T022 RedirectLinkEndpointTests.cs (HTTP integration tests)

Then implement LinkService.RedirectAsync and the GET /{code} route.
```

### User Story 3

```text
Run in parallel after US2 is complete:
T026 GetLinkStatsTests.cs (unit tests)
T027 GetLinkStatsEndpointTests.cs (HTTP integration tests)

Then implement LinkService.GetStatsAsync and GET /api/links/{code}/stats.
```

## Implementation Strategy

### MVP First

Deliver **US1 + US2** as the smallest useful MVP: users can create a shareable code and that code actually redirects while counting valid accesses. US1 alone would return a link that cannot yet be used. Deliver US3 next to expose the accumulated count publicly.

### Incremental Delivery

1. Complete Setup and Foundation.
2. Complete US1 and verify create/validation behavior.
3. Complete US2 and verify redirect, expiration, atomic counting, and restart persistence; this completes the useful P1 MVP.
4. Complete US3 and verify public count reads.
5. Reconcile contract/quickstart docs and run the complete suite.
