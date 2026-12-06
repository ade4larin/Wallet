# Wallet Backend

Wallet is a simulated peer-to-peer wallet API built with ASP.NET Core. It provides account registration and login, wallet funding, PIN-protected transfers, password reset, account lookup, and paginated transaction history.

This project does not move real money. Monetary values are represented as `long` kobo: 100 kobo equals 1 naira.

## Technology

- ASP.NET Core Web API targeting .NET 10
- Entity Framework Core 10
- PostgreSQL with Npgsql
- BCrypt password and PIN hashing
- JWT authentication stored in an HttpOnly cookie

## Prerequisites

- .NET 10 SDK
- PostgreSQL
- EF Core CLI tools (for migrations), if not already installed:

  ```powershell
  dotnet tool install --global dotnet-ef
  ```

## Configuration

The backend requires these settings:

| Setting | Environment variable | Required | Description |
|---|---|---:|---|
| `ConnectionStrings:Default` | `ConnectionStrings__Default` | Yes | PostgreSQL connection string for the application database |
| `Jwt:Key` | `Jwt__Key` | Yes | JWT signing key; must be at least 32 characters |
| `Cors:AllowedOrigin` | `Cors__AllowedOrigin` | Yes | Frontend origin allowed to make credentialed requests |
| `ASPNETCORE_ENVIRONMENT` | `ASPNETCORE_ENVIRONMENT` | No | Set to `Development` for local development and OpenAPI/reset-token logging |

For local development, keep `Jwt:Key` out of source control and use .NET user secrets:

```powershell
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=wallet;Username=postgres;Password=YOUR_PASSWORD"
dotnet user-secrets set "Jwt:Key" "replace-with-a-random-secret-at-least-32-characters"
dotnet user-secrets set "Cors:AllowedOrigin" "http://localhost:3000"
```

You can also provide the same values as environment variables:

```powershell
$env:ConnectionStrings__Default = "Host=localhost;Port=5432;Database=wallet;Username=postgres;Password=YOUR_PASSWORD"
$env:Jwt__Key = "replace-with-a-random-secret-at-least-32-characters"
$env:Cors__AllowedOrigin = "http://localhost:3000"
$env:ASPNETCORE_ENVIRONMENT = "Development"
```

For production, configure the three required settings through your hosting platform's secrets/environment configuration. Development configuration in `appsettings.Development.json` provides `http://localhost:3000` as the CORS origin.

## Install and run

1. Create an empty PostgreSQL database:

   ```sql
   CREATE DATABASE wallet;
   ```

2. Restore dependencies:

   ```powershell
   dotnet restore
   ```

3. Apply migrations:

   ```powershell
   dotnet ef database update
   ```

4. Run the API:

   ```powershell
   dotnet run
   ```

The launch profiles expose the API at `http://localhost:5185` and, for the HTTPS profile, `https://localhost:7220`.

```powershell
dotnet run --launch-profile http
dotnet run --launch-profile https
```

Startup seeds the system float account (`0000000000`) with 100 trillion naira in kobo (`100_000_000_000_000`). In Development, OpenAPI is served at `/openapi/v1.json`.

## Swagger and OpenAPI

In the Development environment, Swagger UI is available at:

- `http://localhost:5185/swagger`
- `https://localhost:7220/swagger`

The generated Swagger JSON is available at `/swagger/v1/swagger.json`. The native ASP.NET Core OpenAPI document is also available at `/openapi/v1.json`.

## Authentication

- `POST /auth/register`, `/auth/login`, `/auth/logout`, `/auth/forgot-password`, and `/auth/reset-password` are public.
- All account, transaction, transfer, and funding endpoints require authentication.
- Login sets a signed JWT in an HttpOnly, Secure, Strict-SameSite cookie named `access_token`.
- Send requests with credentials enabled; do not send the JWT in the `Authorization` header.
- The cookie expires after 60 minutes.

## API endpoints

Base URL: `http://localhost:5185`

All request and response content types are JSON unless stated otherwise.

### Register

- **Method:** `POST`
- **URL:** `/auth/register`
- **Authentication:** Not required
- **Request body:**

  ```json
  {
    "username": "ada",
    "email": "ada@example.com",
    "password": "password123",
    "pin": "1234"
  }
  ```

- **Success response:** `200 OK`

  ```json
  {
    "username": "ada",
    "email": "ada@example.com",
    "accountNumber": "4829107356"
  }
  ```

Email and username must be unique. Validation errors return `400`; duplicate email or username returns `409`.

### Login

- **Method:** `POST`
- **URL:** `/auth/login`
- **Authentication:** Not required
- **Request body:**

  ```json
  {
    "email": "ada@example.com",
    "password": "password123"
  }
  ```

- **Success response:** `200 OK`

  ```json
  {
    "expiresAtUtc": "2026-12-06T10:05:21+00:00"
  }
  ```

The response also sets the HttpOnly access-token cookie. Invalid credentials return `401`.

### Logout

- **Method:** `POST`
- **URL:** `/auth/logout`
- **Authentication:** Not required
- **Request body:** None
- **Success response:** `204 No Content`

### Forgot password

- **Method:** `POST`
- **URL:** `/auth/forgot-password`
- **Authentication:** Not required
- **Request body:**

  ```json
  {
    "email": "ada@example.com"
  }
  ```

- **Success response:** `200 OK`

  ```json
  {
    "message": "If an account exists for that email, password reset instructions will be provided."
  }
  ```

The response is the same whether or not the email exists. In Development, the raw token is written to the server log.

### Reset password

- **Method:** `POST`
- **URL:** `/auth/reset-password`
- **Authentication:** Not required
- **Request body:**

  ```json
  {
    "token": "ONE_TIME_RESET_TOKEN",
    "newPassword": "newPassword123"
  }
  ```

- **Success response:** `200 OK`

  Empty response body.

The token expires after 10 minutes and can be used once. Invalid or expired tokens return `400`.

### Get my account

- **Method:** `GET`
- **URL:** `/accounts/me`
- **Authentication:** Required
- **Request body:** None
- **Success response:** `200 OK`

  ```json
  {
    "username": "ada",
    "accountNumber": "4829107356",
    "balance": 250000
  }
  ```

The balance is in kobo. `404` is returned if the account cannot be found.

### Look up an account

- **Method:** `GET`
- **URL:** `/accounts/lookup/{accountNumber}`
- **Authentication:** Required
- **Request body:** None
- **Example URL:** `/accounts/lookup/4829107356`
- **Success response:** `200 OK`

  ```json
  {
    "accountNumber": "4829107356",
    "accountName": "ada"
  }
  ```

The account number must contain exactly 10 digits. Invalid format returns `400`; unknown account returns `404`.

### Get transaction history

- **Method:** `GET`
- **URL:** `/transactions?page={page}&pageSize={pageSize}`
- **Authentication:** Required
- **Request body:** None
- **Example URL:** `/transactions?page=1&pageSize=20`
- **Success response:** `200 OK`

  ```json
  {
    "items": [
      {
        "reference": "TRF-0b2f8f10f35a4c4f9d4d7ea3cfc9b41a",
        "type": "Transfer",
        "direction": "Debit",
        "amount": 50000,
        "balanceAfter": 200000,
        "narration": "Lunch",
        "status": "Success",
        "counterpartyName": "tunde",
        "counterpartyAccountNumber": "7391028465",
        "createdAt": "2026-12-06T09:05:21+00:00"
      }
    ],
    "page": 1,
    "pageSize": 20,
    "totalCount": 1
  }
  ```

`page` defaults to `1` and must be at least `1`. `pageSize` defaults to `20` and is capped at `50`.

### Fund a wallet

- **Method:** `POST`
- **URL:** `/wallet/fund`
- **Authentication:** Required
- **Header:** `Idempotency-Key: <unique-key>`
- **Request body:**

  ```json
  {
    "amount": 100000
  }
  ```

- **Success response:** `200 OK`

  ```json
  {
    "reference": "FUND-42e7c1a2f64b4e5a8e8ceac12c9f31b7",
    "amount": 100000,
    "newBalance": 350000,
    "createdAt": "2026-12-06T09:05:21+00:00"
  }
  ```

The idempotency key is required and must be at most 100 characters. Funding amounts must be between 5,000 and 100,000,000 kobo. Reusing the same key with the same user and amount returns the original result; reuse with different data returns `409`.

### Transfer funds

- **Method:** `POST`
- **URL:** `/transfers`
- **Authentication:** Required
- **Header:** `Idempotency-Key: <unique-key>`
- **Request body:**

  ```json
  {
    "accountNumber": "7391028465",
    "amount": 50000,
    "pin": "1234",
    "narration": "Lunch"
  }
  ```

- **Success response:** `200 OK`

  ```json
  {
    "reference": "TRF-0b2f8f10f35a4c4f9d4d7ea3cfc9b41a",
    "amount": 50000,
    "recipientName": "tunde",
    "recipientAccountNumber": "7391028465",
    "newBalance": 200000,
    "createdAt": "2026-12-06T09:05:21+00:00"
  }
  ```

The idempotency key is required and must be at most 100 characters. Account numbers must contain exactly 10 digits, the PIN must contain exactly 4 digits, and narration is limited to 100 characters. Transfer amounts must be between 5,000 and 100,000,000 kobo. Reusing the same key with the same transfer data returns the original result.

## Error responses

Domain and validation failures use HTTP status codes with a JSON `ProblemDetails` body:

```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-",
  "title": "Insufficient funds",
  "status": 422,
  "detail": "Insufficient funds",
  "instance": "/transfers"
}
```

Common statuses:

| Status | Meaning |
|---:|---|
| `400` | Invalid request or reset token |
| `401` | Invalid login credentials or unauthenticated request |
| `403` | Invalid transaction PIN |
| `404` | Account not found |
| `409` | Duplicate email/username or idempotency key conflict |
| `422` | Sender has insufficient funds |
| `423` | Transaction PIN is temporarily locked |
| `503` | System float cannot cover a funding request |
