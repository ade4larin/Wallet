# Database Schema

Copilot must follow this exactly. Do not add or rename columns without asking. All money columns are `long` kobo.

```
users:                  id, username (unique), email (unique), password_hash, pin_hash,
                       failed_pin_attempts (default 0), pin_locked_until (nullable),
                       created_at

accounts:               id, user_id, account_number (10 digits, unique), balance (kobo),
                       type (User | System), created_at
                       CHECK (balance >= 0) for User accounts

transactions:           id, reference (unique), idempotency_key (unique),
                       type (Transfer | Funding | Reversal),
                       status (Pending | Success | Failed),
                       amount (kobo), narration, created_at

ledger_entries:         id, transaction_id, account_id, direction (Debit | Credit),
                       amount (kobo), balance_after (kobo), created_at

password_reset_tokens:  id, user_id, token_hash, expires_at, used_at (nullable), created_at
```

## Notes
- `accounts.balance` is a cache. `ledger_entries` is the source of truth.
- Ledger entries are never updated or deleted.
- Store enums as strings.
- Index `ledger_entries` on `account_id` and `transaction_id`.
- `password_reset_tokens.token_hash` has a unique index.
- The `SYSTEM_FLOAT` account (`account_number` `0000000000`) starts with ₦1 trillion (`100_000_000_000_000` kobo).