# Library Insights API

A small library system for a senior .NET take-home. An ASP.NET Core HTTP API answers questions about borrowing. It does not touch the database. A separate service owns the business rules and the data, and the API calls that service over gRPC.

## Architecture

```mermaid
flowchart LR
  Client[HTTP client] --> Api[Library.Api]
  Api -->|gRPC HTTP/2| Service[Library.Service]
  Service --> Domain[Library.Domain]
  Service --> Db[(SQLite or PostgreSQL)]
```

| Project | Role |
| --- | --- |
| `src/Library.Domain` | Entities, the reading-pace rule, query validation, and the warm-up helpers. No I/O. |
| `src/Library.Contracts` | The gRPC contract (`library_insights.proto`) shared by the API and the service. |
| `src/Library.Service` | gRPC host, insight queries, EF Core, migrations, and the demo seed. |
| `src/Library.Api` | HTTP API, request validation, Problem Details, and the OpenAPI document. |
| `tests/Library.UnitTests` | Pure functions. No database and no host. |
| `tests/Library.FunctionalTests` | Each insight against a real SQLite database. |
| `tests/Library.IntegrationTests` | The same queries, the migration, and the seed against PostgreSQL in Testcontainers. |
| `tests/Library.SystemTests` | HTTP to gRPC to SQLite, including Problem Details. |
| `tests/Library.Testing` | Shared scenarios for the functional and integration tests. Not a test project. |

`Library.Api` references `Library.Domain` and `Library.Contracts` only. A system test fails if that project starts referencing `Library.Service`.

## Design decisions

**Two processes, one contract.** The API is a gRPC client. Business rules and SQL live in the service. That is the layering the assignment asks for, and it is enforced by the project references rather than by convention.

**SQLite by default, PostgreSQL when you want it.** `dotnet run` uses a local `library.db` and creates the schema on startup, so there is nothing to install. Docker Compose runs PostgreSQL 16 and applies the EF Core migration. The model is the same. Loan instants are stored as UTC ticks because SQLite cannot translate `DateTimeOffset` comparisons, and both providers can filter a `bigint` in SQL.

**Reads are the product.** The assignment asks for insight endpoints, not a full catalog CRUD API. The service is seeded with a fixed demo catalog so the examples below stay stable. Identifiers are explicit: Ada Lovelace is user 1, Dune is book 2, Frankenstein is book 7.

**What a "borrow" means.** Most-borrowed and most-active count checkouts. An open loan still counts, and borrowing the same book twice counts twice. "Also borrowed" is different: a person counts once per other book, and the book you asked about is excluded.

**Reading pace.** Completed loans only. Pages per day is the total page count divided by the sum of each loan's duration in days. Overlapping loans are not merged: each loan is treated as continuous reading of that book, even when the dates overlap. Unreturned loans are excluded, because we do not know how many pages were read, and they are reported as `openLoansExcluded`. A loan returned at or before the borrow instant, or a negative page count, is excluded as invalid. The pace is rounded to two decimal places, away from zero. With no completed loan the endpoint still returns 200 and `pagesPerDay` is null. An unknown user is 404.

**Dates.** `from` and `to` are inclusive UTC calendar days. `to=2024-12-31` includes a checkout later that day. The window is the borrow instant, not the return.

**Errors.** The API validates limits, ids, and dates before the call and returns `application/problem+json`. The service repeats those checks and maps them to gRPC status codes. Not Found becomes 404. Anything else unexpected from the service becomes 502.

**Security.** The brief says the API is not public and that authentication is out of scope. Swagger stays enabled so the demo is easy to click through.

## Warm-up helpers

These live in `Library.Domain.Warmup` and are covered by unit tests.

- `BookIdRules.IsPowerOfTwo` is true only for a positive power of two. Zero and negatives, including `int.MinValue`, are not.
- `BookTitleRules.Reverse` reverses Unicode text elements, so a combining mark stays with its base character and an emoji is not split into surrogates. `"Moby Dick"` becomes `"kciD yboM"`.
- `BookTitleRules.Repeat` repeats a title. A negative count throws. Zero, or an empty title, returns an empty string. `("Read", 3)` is `"ReadReadRead"`.
- `OddBookIds` lists and prints the odd integers from 0 through 100, which are 1, 3, ..., 99.

## Run it locally

Requires the .NET 10 SDK.

```bash
dotnet run --project src/Library.Service
dotnet run --project src/Library.Api
```

The service listens on `http://localhost:8081` for gRPC (HTTP/2 only) and `http://localhost:8082` for a plain health check. The API listens on `http://localhost:8080` and calls `http://localhost:8081`. Open `http://localhost:8080/swagger`.

The first run creates `src/Library.Service/library.db` and seeds it. Delete that file to seed again.

## Run it with Docker Compose

Requires Docker.

```bash
docker compose up --build
```

Compose starts PostgreSQL, waits until it accepts connections, then starts the service (which migrates and seeds) and the API. The API is on `http://localhost:8080`. The database is `library` / `library` on port 5432.

## Examples

Most borrowed books:

```bash
curl -s 'http://localhost:8080/api/books/most-borrowed?limit=3'
```

```json
[
  {"bookId":2,"title":"Dune","author":"Frank Herbert","loanCount":4},
  {"bookId":1,"title":"The Hobbit","author":"J.R.R. Tolkien","loanCount":3},
  {"bookId":5,"title":"Neuromancer","author":"William Gibson","loanCount":2}
]
```

Borrowers with the most checkouts in 2024. Ada is ahead. Alan and Grace tie on two, so the name breaks the tie.

```bash
curl -s 'http://localhost:8080/api/users/most-active?from=2024-01-01&to=2024-12-31'
```

```json
[
  {"userId":1,"name":"Ada Lovelace","loanCount":3},
  {"userId":2,"name":"Alan Turing","loanCount":2},
  {"userId":3,"name":"Grace Hopper","loanCount":2},
  {"userId":5,"name":"Barbara Liskov","loanCount":1},
  {"userId":4,"name":"Katherine Johnson","loanCount":1}
]
```

Ada's pace. She finished three books (1,269 pages over 40 days) and still has The Left Hand of Darkness out, so that loan is excluded.

```bash
curl -s 'http://localhost:8080/api/users/1/reading-pace'
```

```json
{
  "userId": 1,
  "name": "Ada Lovelace",
  "pagesPerDay": 31.73,
  "totalPagesRead": 1269,
  "totalReadingDays": 40,
  "completedLoans": 3,
  "openLoansExcluded": 1,
  "invalidLoansExcluded": 0
}
```

The response also includes the `assumption` text, so a caller can see the rule without this README.

Other books borrowed by people who borrowed Dune:

```bash
curl -s 'http://localhost:8080/api/books/2/also-borrowed?limit=5'
```

```json
[
  {"bookId":1,"title":"The Hobbit","author":"J.R.R. Tolkien","sharedBorrowerCount":3},
  {"bookId":5,"title":"Neuromancer","author":"William Gibson","sharedBorrowerCount":2},
  {"bookId":4,"title":"Kindred","author":"Octavia E. Butler","sharedBorrowerCount":1},
  {"bookId":3,"title":"Pride and Prejudice","author":"Jane Austen","sharedBorrowerCount":1},
  {"bookId":6,"title":"The Left Hand of Darkness","author":"Ursula K. Le Guin","sharedBorrowerCount":1}
]
```

Barbara Liskov only borrowed Frankenstein, so that list is empty:

```bash
curl -s 'http://localhost:8080/api/books/7/also-borrowed'
```

```json
[]
```

Unknown user:

```bash
curl -s -i 'http://localhost:8080/api/users/999/reading-pace'
```

`404` with `application/problem+json` and detail `User 999 was not found.` A limit outside 1..100, a reversed date window, or a missing date is `400` with the same content type.

`limit` defaults to 10 and cannot exceed 100.

## Tests

```bash
dotnet test
```

That runs every project. Docker must be available for the PostgreSQL tests. The other projects do not need it.

| Category | Project | What it proves |
| --- | --- | --- |
| Unit | `tests/Library.UnitTests` | Warm-up helpers, pace rounding, and query validation. |
| Functional | `tests/Library.FunctionalTests` | Ranking, the inclusive day window, open and invalid loans, and distinct co-borrowers, on SQLite. |
| Integration | `tests/Library.IntegrationTests` | Migration, seed idempotency, foreign keys, and the same queries on PostgreSQL via Testcontainers. |
| System | `tests/Library.SystemTests` | The demo catalog through HTTP, gRPC, and SQLite, plus Problem Details and the OpenAPI document. |

Run one category:

```bash
dotnet test tests/Library.UnitTests
dotnet test tests/Library.FunctionalTests
dotnet test tests/Library.IntegrationTests
dotnet test tests/Library.SystemTests
```

GitHub Actions (`.github/workflows/ci.yml`) restores, builds, and runs `dotnet test` on `ubuntu-latest` with the .NET 10 SDK. The runner's Docker daemon is what Testcontainers uses.
