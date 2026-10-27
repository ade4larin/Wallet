# Copilot Instructions: Simulated Wallet

A simulated P2P wallet (mini OPay) in C#. No real money. Read `docs/RULES.md` and `docs/SCHEMA.md` first; they override everything else.

## Stack
ASP.NET Core Web API, EF Core, PostgreSQL (Npgsql), JWT auth, xUnit.

## Structure
This is ONE project. Do not create extra projects or layers.

```
Wallet/
├── Controllers/   thin: HTTP in, HTTP out
├── Services/      all business and money logic
├── Entities/      User, Account, Transaction, LedgerEntry, PasswordResetToken
├── Data/          WalletDbContext, migrations
├── Dtos/          request/response records
└── Exceptions/    typed domain exceptions
```

## Hard rules
- Follow `docs/SCHEMA.md` exactly for entities and columns. Don't add columns without asking.
- Money is `long` kobo. Never `double`, `float` or `decimal`.
- Transfer amounts are in kobo, between 5,000 (₦50) and 100,000,000 (₦1,000,000) inclusive.
- Keep limits and fixed values as named constants (`MinTransferKobo = 5_000`, `MaxTransferKobo = 100_000_000`, max PIN attempts, lockout minutes, token expiry), never as repeated literals.
- Only service methods change `Account.Balance`, and only inside a DB transaction.
- Never update or delete `LedgerEntry` rows.
- Transfer flow: begin transaction -> idempotency check -> resolve accounts -> lock rows with `FOR UPDATE` ordered by id -> check funds -> write transaction + entries + balances -> commit.
- Transfers require an `Idempotency-Key` header, backed by a unique index.
- Get the user id from JWT claims, never from the request body.
- The PIN locks for 30 minutes after 5 failed attempts. The error states the remaining time. A successful PIN resets the counter.
- Password reset uses a one-time token that expires in 15 minutes, stored hashed, usable once. Don't send real emails; log the token to the console in development.
- Validate all request DTOs on the server with DataAnnotations. Registration needs a valid unique email, a unique username (3-20 chars) and a password of at least 8 chars. The PIN is exactly 4 digits. Account numbers are exactly 10 digits. Return 400 with clear messages for invalid input, never a 500.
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
- If a request conflicts with `docs/RULES.md` or `docs/SCHEMA.md`, say so instead of complying.
- After non-trivial code, add a 2-3 line plain-English summary of what it does.