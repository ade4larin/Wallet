# Wallet Rules

Non-negotiable. If code breaks one, the code is wrong.

## Money
1. Money is `long` in kobo (₦1,500.50 = `150050`). Never `double`, `float` or `decimal`.
2. Amounts are whole kobo. Transfers must be between 5,000 (₦50) and 100,000,000 (₦1,000,000) inclusive.

## Ledger
3. Every money movement is ONE transaction with ledger entries whose debits and credits sum to zero.
4. Ledger entries are never updated or deleted. Corrections are new transactions (e.g. reversals).
5. `Account.Balance` is a cache. Ledger entries are the source of truth: transaction history and the reconciliation check are computed from them.
6. Funding moves money from a `SYSTEM_FLOAT` account to the user. The system float starts at ₦1 trillion (`100_000_000_000_000` kobo). Money is never created from nothing.

## Safety
7. Balances change only inside a DB transaction.
8. Lock both accounts with `SELECT ... FOR UPDATE`, in ascending id order.
9. Check the balance AFTER locking, inside the transaction.
10. Every transfer and every funding request needs an idempotency key (unique DB index). Same key returns the original result.
11. No account can ever go below zero, including `SYSTEM_FLOAT` (service check + DB `CHECK`). Funding fails with a clear error if the float cannot cover it..
12. No self-transfers.

## Security
13. Transaction PIN is separate from the password. Both are hashed. Every transfer requires the PIN in the request body.
14. The PIN locks for 30 minutes after 5 failed attempts. The error message states the remaining time. A successful PIN entry resets the counter. A failed attempt is saved even though the transfer is rejected, so it is recorded in its own database transaction, separate from the money transaction.
15. Password reset uses a one-time token that expires after 10 minutes. Tokens are stored hashed (SHA-256) and can be used once; using one marks the user's other unused tokens as used. `forgot-password` returns the same response whether or not the email exists. No real emails are sent; in development the token is logged to the console.
16. Current user id comes from the JWT, never from the request body.
17. Login verifies the password with BCrypt and sets a signed JWT in an HttpOnly cookie. The token is never returned in the response body and never stored in JavaScript. `POST /auth/logout` clears the cookie. Register, login, logout, forgot-password and reset-password are the only public endpoints; everything else requires `[Authorize]`.
18. The token contains the user id as the `sub` claim and expires after 60 minutes. The cookie expires at the same time. The expiry is a named constant.
21. The cookie is HttpOnly, Secure, SameSite=Strict, Path=/. The token is read only from the cookie, never from the Authorization header. CORS allows only the configured frontend origin, with credentials. Money-moving endpoints require the `Idempotency-Key` header, which also blocks cross-site form posts. No refresh tokens for now.

## Code structure
22. Controllers are thin: validate input, call a service, return the response.
23. All money logic lives in `Services/`. Nothing else touches balances.
24. Business failures are typed exceptions (e.g. `InsufficientFundsException`), mapped to HTTP codes in one place.
25. Limits and fixed values (transfer min/max, lockout attempts, lockout minutes, token expiry) are named constants, never repeated literals.

## Input validation
26. Validate every request on the server, whatever the frontend does. Use DataAnnotations on request DTOs (`[Required]`, `[EmailAddress]`, `[StringLength]`, `[RegularExpression]`).
27. Registration: email must be valid and unique, username 3-20 characters and unique, password at least 8 characters.
28. Transaction PIN must be exactly 4 digits.
29. Account numbers must be exactly 10 digits. Transfer and funding amounts must be within the limits of rule 2.
30. Invalid input returns 400 with clear error messages. Never trust the request, and never return a 500 for bad input.

## Tests that must pass
- 100 concurrent transfers from one account never overdraw it.
- Same idempotency key sent 10 times creates 1 transaction.
- Simultaneous A->B and B->A do not deadlock.
- Total money in the system is unchanged after any sequence of operations.