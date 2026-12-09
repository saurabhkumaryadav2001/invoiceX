# InvoiceX

InvoiceX is a multi-tenant Invoice Generation API built with ASP.NET Core. Companies integrate using an API key, create invoices, and download generated PDF documents.

## Current implementation

- ASP.NET Core Web API on .NET 10
- SQL Server persistence with Entity Framework Core
- Tenant provisioning through a protected admin endpoint
- Per-tenant API keys (randomly generated, HMAC-SHA256 hashed at rest)
- Invoice create, list, detail, and PDF endpoints
- Health endpoints
- Docker support and GitHub Actions build workflow

> This repository is a starter implementation, not a claim of production certification. Complete the deployment, security review, automated integration testing, monitoring, backups, and compliance review before offering it as a paid service.

## API routes

| Method | Route | Purpose |
|---|---|---|
| POST | /api/v1/admin/tenants | Provision a tenant (X-Admin-Key) |
| POST | /api/v1/invoices | Create an invoice (X-API-Key) |
| GET | /api/v1/invoices | List tenant invoices |
| GET | /api/v1/invoices/{id} | Get invoice details |
| GET | /api/v1/invoices/{id}/pdf | Download invoice PDF |
| GET | /health/live | Liveness probe |
| GET | /health/ready | Readiness probe |

## Run locally

Requirements: .NET 10 SDK and SQL Server (local, container, or managed).

1. Copy `.env.example` values into your environment or configure .NET user-secrets.
2. Set `ConnectionStrings__Default`, `Security__ApiKeyPepper`, and `Bootstrap__AdminKey`.
3. From the repository root:

```bash
dotnet restore
dotnet build --configuration Release
dotnet run --project src/InvoiceX.Api
```

The API applies EF Core migrations on startup. For production, prefer a controlled deployment migration step rather than automatic schema changes at application startup.

## Create a tenant

Send an admin request:

```http
POST /api/v1/admin/tenants
Content-Type: application/json
X-Admin-Key: YOUR_BOOTSTRAP_ADMIN_KEY

{
  "companyName": "Contoso Pvt Ltd"
}
```

The response contains the tenant ID and the API key. Save the API key immediately: it is returned only once.

## Create an invoice

```http
POST /api/v1/invoices
Content-Type: application/json
X-API-Key: TENANT_API_KEY

{
  "customerName": "Acme India Pvt Ltd",
  "customerEmail": "accounts@example.com",
  "currency": "INR",
  "issueDate": "2026-12-09",
  "dueDate": "2026-12-24",
  "items": [
    { "description": "Software development", "quantity": 2, "unitPrice": 15000, "taxRate": 18 }
  ]
}
```

Then download `GET /api/v1/invoices/{id}/pdf`.

## Configuration

| Variable | Purpose |
|---|---|
| ConnectionStrings__Default | SQL Server connection string |
| Security__ApiKeyPepper | Secret pepper used to hash API keys |
| Bootstrap__AdminKey | Secret used by tenant provisioning endpoint |
| ASPNETCORE_URLS | Optional listen URL |

Use a secret manager in hosted environments. Never commit real credentials.

## Commercial-readiness checklist

Before onboarding paying customers, add API key rotation/revocation, idempotency keys, rate limits and quotas, usage metering/billing, audit logs, robust invoice numbering/concurrency controls, tax and GST validation for target markets, integration/security tests, structured observability, managed database backups and restore drills, HTTPS ingress/WAF, and a documented incident process. Verify the PDF library's current licensing terms for your use case.
