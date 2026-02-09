# ProMan — Project Management System

An ASP.NET 8 Web API built with Clean Architecture principles.

## Architecture

```
ProMan.API          → Presentation layer (Controllers, Middleware)
ProMan.Application  → Business logic (CQRS with MediatR, Validation)
ProMan.Infrastructure → Data access (EF Core, External services)
ProMan.Domain       → Core entities, interfaces, enums
```

## Prerequisites

- .NET 8 SDK
- SQL Server (or SQL Server LocalDB)

## Getting Started

```bash
# Restore packages
dotnet restore

# Build
dotnet build

# Run API
dotnet run --project src/ProMan.API

# Run tests
dotnet test
```

## Password Reset Email

Local development uses the in-memory `Development` email provider from `appsettings.Development.json`.
Password reset emails are captured in the API logs instead of being sent to a real inbox.

To send real emails, configure SMTP outside source control and switch the provider back to `SMTP`:

```bash
dotnet user-secrets set "EmailSettings:Provider" "SMTP" --project src/ProMan.API
dotnet user-secrets set "EmailSettings:FromAddress" "your-sender@gmail.com" --project src/ProMan.API
dotnet user-secrets set "EmailSettings:SmtpHost" "smtp.gmail.com" --project src/ProMan.API
dotnet user-secrets set "EmailSettings:SmtpPort" "587" --project src/ProMan.API
dotnet user-secrets set "EmailSettings:SmtpUseSsl" "true" --project src/ProMan.API
dotnet user-secrets set "EmailSettings:SmtpUsername" "your-sender@gmail.com" --project src/ProMan.API
dotnet user-secrets set "EmailSettings:SmtpPassword" "<gmail-app-password>" --project src/ProMan.API
dotnet user-secrets set "EmailSettings:PasswordResetBaseUrl" "http://localhost:5173/reset-password" --project src/ProMan.API
```

## API Documentation

Swagger UI is available at `/swagger` when running in Development mode.

Health check endpoint: `GET /health`

<!-- TODO: Add architecture diagram -->
<!-- TODO: Add setup instructions -->
