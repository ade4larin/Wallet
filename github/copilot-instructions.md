# Copilot Instructions: Simulated Wallet

A simulated P2P wallet (mini OPay) in C#. No real money. Read `docs/RULES.md` and `docs/SCHEMA.md` first; they override everything else.

## Stack
ASP.NET Core Web API, EF Core, PostgreSQL (Npgsql), JWT auth (token stored in an HttpOnly cookie), xUnit.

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
└── Extensions/    small helpers (e.g. reading the user id from the JWT)
└── Middleware/    exception handler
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
- Every transfer requires the 4-digit PIN. Verify it BEFORE the money transaction, in its own short database transaction that locks the user row, so failed attempts are saved even when the transfer is rejected. After 5 failed attempts, lock for 30 minutes (store `PinLockedUntil`), and while locked reject without checking the PIN. A correct PIN resets the counter. Keep MaxPinAttempts and PinLockoutMinutes as constants in `WalletLimits`.
- Password reset uses a one-time token that expires in 10 minutes, stored hashed, usable once. Don't send real emails; log the token to the console in development.
- Validate all request DTOs on the server with DataAnnotations. Registration needs a valid unique email, a unique username (3-20 chars) and a password of at least 8 chars. The PIN is exactly 4 digits. Account numbers are exactly 10 digits. Return 400 with clear messages for invalid input, never a 500.
- Throw typed exceptions for business failures.
- Login verifies the password with BCrypt and sets a signed JWT in an HttpOnly cookie. Never return the token in the response body. `POST /auth/logout` clears the cookie. Register, login and logout are the only public endpoints; everything else requires `[Authorize]`.
- The token carries the user id as the `sub` claim and expires after 60 minutes (named constant). Read the user id from `sub` only.
- The JWT signing key (at least 32 characters) comes from user secrets (`Jwt:Key`), never from appsettings or git. Fail at startup if it is missing or too short.
- Login failures return the same 401 message whether the email or the password was wrong.
- The cookie is HttpOnly, Secure, SameSite=Strict, Path=/, and expires with the token. Read the token only from the cookie, never from the Authorization header. CORS allows only the origin in `Cors:AllowedOrigin`, with credentials. No refresh tokens for now.
- Funding amounts are between 5,000 (₦50) and 100,000,000 (₦1,000,000) kobo inclusive, per request. Keep all limits in one static class `Services/WalletLimits.cs` as named constants.
- Funding requires an `Idempotency-Key` header. If the key already exists for the same user and amount, return the original result. If it exists for a different user or amount, return 409.
- No account may go below zero, including `SYSTEM_FLOAT`, which starts at ₦1 trillion (`100_000_000_000_000` kobo). Funding fails if the float cannot cover it.
- Every controller except AuthController must have `[Authorize]` on the class. An endpoint without it is public.
- Transaction history is read only from the caller's own ledger entries (newest first, AsNoTracking, database-side paging, page size capped by a named constant). For a transfer, show the other party's username and account number only, never email or balance.
- `forgot-password` always returns the same response whether or not the email exists. Reset tokens are stored as SHA-256 hashes, expire in 10 minutes, and are single-use. Log the raw token only in Development. Register, login, logout, forgot-password and reset-password are the only public endpoints.
- A reconciliation check verifies debits equal credits per transaction, every balance equals its ledger-derived value, and the total money equals the ₦1 trillion seeded starting float. It only reads and reports.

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
- Integration tests use the dedicated `wallet_test` database, never `wallet`. Each concurrent task uses its own DbContext. Never change production code just to make a test pass; report the failure.