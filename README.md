# Library Insights API

A small library system for a senior .NET take-home. The public API is GraphQL. It does not touch the database. A separate service owns the business rules and the data, and the API calls that service over gRPC.

## Architecture

```mermaid
flowchart LR
  Client[GraphQL client] --> Api["Library.Api /graphql"]
  Api -->|gRPC HTTP/2| Service[Library.Service]
  Service --> Domain[Library.Domain]
  Service --> Db[(SQLite or PostgreSQL)]
```

| Project | Role |
| --- | --- |
| `src/Library.Domain` | Entities, the reading-pace rule, query validation, and the warm-up helpers. No I/O. |
| `src/Library.Contracts` | The gRPC contract (`library_insights.proto`) shared by the API and the service. |
| `src/Library.Service` | gRPC host, insight queries, EF Core, migrations, and the demo seed. |
| `src/Library.Api` | Hot Chocolate GraphQL API. Validates arguments and calls the service over gRPC. |
| `tests/Library.UnitTests` | Pure functions. No database and no host. |
| `tests/Library.FunctionalTests` | Insight behavior on SQLite, including the same queries through GraphQL, HTTP, and gRPC. |
| `tests/Library.IntegrationTests` | The migration, the seed, and the queries against PostgreSQL in Testcontainers. |
| `tests/Library.SystemTests` | The demo catalog through GraphQL, gRPC, and SQLite, plus GraphQL error codes. |
| `tests/Library.Testing` | Shared scenarios for the functional and integration tests. Not a test project. |

`Library.Api` references `Library.Domain` and `Library.Contracts` only. A system test fails if that project starts referencing `Library.Service`.

## Design decisions

**Two processes, one contract.** The public API is GraphQL at `/graphql`. The API is a gRPC client. Business rules and SQL live in the service. That split is enforced by the project references rather than by convention.

**SQLite by default, PostgreSQL when you want it.** `dotnet run` uses a local `library.db` and creates the schema on startup, so there is nothing to install. Docker Compose runs PostgreSQL 16 and applies the EF Core migration. The model is the same. Loan instants are stored as UTC ticks because SQLite cannot translate `DateTimeOffset` comparisons, and both providers can filter a `bigint` in SQL.

**Reads are the product.** The schema exposes the four insight queries, not a full catalog CRUD API. Books and borrowers are small types so a result can carry the person or the title next to the count. The service is seeded with a fixed demo catalog so the examples below stay stable. Identifiers are explicit: Ada Lovelace is user 1, Dune is book 2, Frankenstein is book 7.

**What a "borrow" means.** Most-borrowed and most-active count checkouts. An open loan still counts, and borrowing the same book twice counts twice. "Also borrowed" is different: a person counts once per other book, and the book you asked about is excluded.

**Reading pace.** Completed loans only. Pages per day is the total page count divided by the sum of each loan's duration in days. Overlapping loans are not merged: each loan is treated as continuous reading of that book, even when the dates overlap. Unreturned loans are excluded, because we do not know how many pages were read, and they are reported as `openLoansExcluded`. A loan returned at or before the borrow instant, or a negative page count, is excluded as invalid. The pace is rounded to two decimal places, away from zero. With no completed loan the query still succeeds and `pagesPerDay` is null. An unknown user is a GraphQL error with code `NOT_FOUND`.

**Dates.** `from` and `to` are inclusive UTC calendar days (`Date` scalars). `to: "2024-12-31"` includes a checkout later that day. The window is the borrow instant, not the return.

**Errors.** Limits, ids, and date order are checked in the API before the gRPC call. A bad value is a GraphQL error with `extensions.code` `BAD_USER_INPUT`. The service repeats those checks. An unknown user or book is `NOT_FOUND`. The HTTP status stays 200; the error is in the GraphQL payload. `limit` defaults to 10 and must be from 1 to 100.

**Security.** The brief says the API is not public and that authentication is out of scope. The Nitro IDE stays enabled at `/graphql` so the demo is easy to click through.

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

The service listens on `http://localhost:8081` for gRPC (HTTP/2 only) and `http://localhost:8082` for a plain health check. The API listens on `http://localhost:8080` and calls `http://localhost:8081`. Open `http://localhost:8080/graphql` for the Nitro playground. `/` redirects there.

The first run creates `src/Library.Service/library.db` and seeds it. Delete that file to seed again.

## Run it with Docker Compose

Requires Docker.

```bash
docker compose up --build
```

Compose starts PostgreSQL, waits until it accepts connections, then starts the service (which migrates and seeds) and the API. The playground is at `http://localhost:8080/graphql`. The database is `library` / `library` on port 5432.

## Examples

Send queries as JSON to `POST /graphql`. These are the seeded results.

Most borrowed books:

```bash
curl -s http://localhost:8080/graphql \
  -H 'content-type: application/json' \
  -d '{"query":"query { mostBorrowedBooks(limit: 3) { book { id title author } loanCount } }"}'
```

```json
{
  "data": {
    "mostBorrowedBooks": [
      {"book": {"id": 2, "title": "Dune", "author": "Frank Herbert"}, "loanCount": 4},
      {"book": {"id": 1, "title": "The Hobbit", "author": "J.R.R. Tolkien"}, "loanCount": 3},
      {"book": {"id": 5, "title": "Neuromancer", "author": "William Gibson"}, "loanCount": 2}
    ]
  }
}
```

Borrowers with the most checkouts in 2024. Ada is ahead. Alan and Grace tie on two, so the name breaks the tie. Omitting `limit` uses 10.

```bash
curl -s http://localhost:8080/graphql \
  -H 'content-type: application/json' \
  -d '{"query":"query { mostActiveUsers(from: \"2024-01-01\", to: \"2024-12-31\") { user { id name } loanCount } }"}'
```

```json
{
  "data": {
    "mostActiveUsers": [
      {"user": {"id": 1, "name": "Ada Lovelace"}, "loanCount": 3},
      {"user": {"id": 2, "name": "Alan Turing"}, "loanCount": 2},
      {"user": {"id": 3, "name": "Grace Hopper"}, "loanCount": 2},
      {"user": {"id": 5, "name": "Barbara Liskov"}, "loanCount": 1},
      {"user": {"id": 4, "name": "Katherine Johnson"}, "loanCount": 1}
    ]
  }
}
```

Ada's pace. She finished three books (1,269 pages over 40 days) and still has The Left Hand of Darkness out, so that loan is excluded.

```bash
curl -s http://localhost:8080/graphql \
  -H 'content-type: application/json' \
  -d '{"query":"query { readingPace(userId: 1) { user { name } pagesPerDay totalPagesRead totalReadingDays completedLoans openLoansExcluded invalidLoansExcluded } }"}'
```

```json
{
  "data": {
    "readingPace": {
      "user": {"name": "Ada Lovelace"},
      "pagesPerDay": 31.73,
      "totalPagesRead": 1269,
      "totalReadingDays": 40,
      "completedLoans": 3,
      "openLoansExcluded": 1,
      "invalidLoansExcluded": 0
    }
  }
}
```

The response also includes `assumption`, so a caller can see the rule without this README.

Other books borrowed by people who borrowed Dune:

```bash
curl -s http://localhost:8080/graphql \
  -H 'content-type: application/json' \
  -d '{"query":"query { alsoBorrowed(bookId: 2, limit: 5) { book { id title author } sharedBorrowerCount } }"}'
```

```json
{
  "data": {
    "alsoBorrowed": [
      {"book": {"id": 1, "title": "The Hobbit", "author": "J.R.R. Tolkien"}, "sharedBorrowerCount": 3},
      {"book": {"id": 5, "title": "Neuromancer", "author": "William Gibson"}, "sharedBorrowerCount": 2},
      {"book": {"id": 4, "title": "Kindred", "author": "Octavia E. Butler"}, "sharedBorrowerCount": 1},
      {"book": {"id": 3, "title": "Pride and Prejudice", "author": "Jane Austen"}, "sharedBorrowerCount": 1},
      {"book": {"id": 6, "title": "The Left Hand of Darkness", "author": "Ursula K. Le Guin"}, "sharedBorrowerCount": 1}
    ]
  }
}
```

Barbara Liskov only borrowed Frankenstein, so that list is empty:

```bash
curl -s http://localhost:8080/graphql \
  -H 'content-type: application/json' \
  -d '{"query":"query { alsoBorrowed(bookId: 7) { book { title } sharedBorrowerCount } }"}'
```

```json
{"data": {"alsoBorrowed": []}}
```

Unknown user. The HTTP response is still 200. The error carries `extensions.code`.

```bash
curl -s http://localhost:8080/graphql \
  -H 'content-type: application/json' \
  -d '{"query":"query { readingPace(userId: 999) { pagesPerDay } }"}'
```

```json
{
  "errors": [
    {
      "message": "User 999 was not found.",
      "extensions": {"code": "NOT_FOUND"}
    }
  ],
  "data": null
}
```

A limit outside 1..100, a reversed window, or a non-positive id uses `BAD_USER_INPUT`.

The same queries can be pasted into the Nitro IDE at `http://localhost:8080/graphql`.

## Tests

```bash
dotnet test
```

That runs every project. Docker must be available for the PostgreSQL tests. The other projects do not need it.

| Category | Project | What it proves |
| --- | --- | --- |
| Unit | `tests/Library.UnitTests` | Warm-up helpers, pace rounding, and query validation. |
| Functional | `tests/Library.FunctionalTests` | Ranking, the inclusive day window, open and invalid loans, and distinct co-borrowers. Four of the tests send those queries through GraphQL, HTTP, gRPC, and SQLite. |
| Integration | `tests/Library.IntegrationTests` | Migration, seed idempotency, foreign keys, and the same queries on PostgreSQL via Testcontainers. |
| System | `tests/Library.SystemTests` | The demo catalog through GraphQL, gRPC, and SQLite, plus `NOT_FOUND`, `BAD_USER_INPUT`, and the Nitro IDE. |

Run one category:

```bash
dotnet test tests/Library.UnitTests
dotnet test tests/Library.FunctionalTests
dotnet test tests/Library.IntegrationTests
dotnet test tests/Library.SystemTests
```

GitHub Actions (`.github/workflows/ci.yml`) restores, builds, and runs `dotnet test` on `ubuntu-latest` with the .NET 10 SDK. The runner's Docker daemon is what Testcontainers uses.
