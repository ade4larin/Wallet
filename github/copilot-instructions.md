# Copilot Instructions: Simulated Wallet

A simulated P2P wallet (mini OPay) in C#. No real money. Read `docs/RULES.md` first; those rules override everything else.

## Stack
ASP.NET Core Web API, EF Core, PostgreSQL (Npgsql), JWT auth, xUnit.

## Structure
This is ONE project. Do not create extra projects or layers.

```
Wallet/
├── Controllers/   thin: HTTP in, HTTP out
├── Services/      all business and money logic
├── Entities/      Account, Transaction, LedgerEntry, User
├── Data/          WalletDbContext, migrations
├── Dtos/          request/response records
└── Exceptions/    typed domain exceptions
```

## Hard rules
- Money is `long` kobo. Never `double`, `float` or `decimal`.
- Only service methods change `Account.Balance`, and only inside a DB transaction.
- Never update or delete `LedgerEntry` rows.
- Transfer flow: begin transaction -> idempotency check -> resolve accounts -> lock rows with `FOR UPDATE` ordered by id -> check funds -> write transaction + entries + balances -> commit.
- Transfers require an `Idempotency-Key` header, backed by a unique index.
- Get the user id from JWT claims, never from the request body.
- Throw typed exceptions for business failures.

## Style
- Controllers contain no business logic and no `DbContext` access.
- Use `async`/`await` with `CancellationToken`.
- Use DTO records; never expose entities directly.
- Use constructor injection.
- Comment WHY on locking, ordering and idempotency code.
- Keep methods small and simple. The owner must be able to explain every line.

## Workflow
- One small feature at a time. Don't scaffold things I didn't ask for.
- Add tests with each money-related change.
- If a request conflicts with `docs/RULES.md`, say so instead of complying.
- After non-trivial code, add a 2-3 line plain-English summary of what it does.
