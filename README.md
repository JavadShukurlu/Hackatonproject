# BackHackaton — .NET 9 Clean Architecture Backend

A fully-featured backend covering Authentication & Security, Universal Infrastructure, and Realtime Systems.

## Architecture

```
BackHackaton/
├── src/
│   ├── BackHackaton.Domain/          # Entities, Enums, Domain events
│   ├── BackHackaton.Application/     # CQRS (MediatR), Interfaces, Validators
│   ├── BackHackaton.Infrastructure/  # EF Core, Services, SignalR Hubs
│   └── BackHackaton.API/             # Controllers, Middleware, Program.cs
```

## Features

### Authentication & Security
| Feature | Location |
|---|---|
| JWT Access Token | `JwtService`, `DependencyInjection.cs` |
| Register / Login | `RegisterCommand`, `LoginCommand` |
| Refresh Token | `RefreshTokenCommand` |
| Password Hash | ASP.NET Identity (bcrypt) |
| Exception Middleware | `ExceptionHandlingMiddleware` |
| Request Logging | `RequestLoggingMiddleware` |
| Role Permissions | Policies: `AdminOnly`, `ModeratorOrAbove` |
| 2FA (TOTP) | `TwoFactorService` (Otp.NET), `TwoFactorCommands` |
| Session Management | `UserSession` entity + `LogoutCommand` |
| Email Verification | `EmailVerification` entity + `VerifyEmailCommand` |

### Universal Infrastructure
| Feature | Location |
|---|---|
| Generic Repository | `GenericRepository<T>` |
| CRUD Base | `IRepository<T>` + `IUnitOfWork` |
| Pagination | `PagedResult<T>`, `GetPagedAsync` |
| Search / Filter | `GetUsersQuery`, `GetMessagesQuery` |
| Logging | Serilog → Console + rolling file |
| File Upload | `FileService`, `FilesController` |
| Cache (Redis/Memory) | `CacheService` |
| Notification Backend | `NotificationService` |
| Email Service | `EmailService` (MailKit/SMTP) |
| Database | EF Core 8 + SQL Server + Identity |

### Realtime & Project Logic
| Feature | Location |
|---|---|
| SignalR Realtime | `ChatHub`, `NotificationHub` |
| Live Chat | `ChatController`, `SendMessageCommand` |
| Chatbot | `ChatController.ChatBot()` |
| Analytics | `GetAnalyticsQuery` |
| Statistics | `GetDashboardStatsQuery` |
| Activity System | `ActivityLog` entity + auto-logging |
| Business Logic | MediatR pipeline behaviors |
| Dashboard APIs | `DashboardController` |

## Quick Start

### 1. Configure `appsettings.json`
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.;Database=BackHackatonDb;Trusted_Connection=True;..."
},
"JwtSettings": {
  "SecretKey": "YOUR-32+-CHAR-SECRET-KEY-HERE"
}
```

### 2. Run migrations
```bash
dotnet ef database update --project src/BackHackaton.Infrastructure --startup-project src/BackHackaton.API
```

### 3. Run the API
```bash
dotnet run --project src/BackHackaton.API
```
Swagger UI: http://localhost:5000

## SignalR Endpoints
| Hub | URL | Auth |
|---|---|---|
| Chat | `/hubs/chat` | JWT Bearer |
| Notifications | `/hubs/notifications` | JWT Bearer |

> Pass the JWT via query string: `?access_token=<token>`

## API Endpoints Summary
```
POST   /api/auth/register
POST   /api/auth/login
POST   /api/auth/refresh-token
POST   /api/auth/logout
POST   /api/auth/forgot-password
POST   /api/auth/reset-password
GET    /api/auth/verify-email?token=
POST   /api/auth/2fa/enable
POST   /api/auth/2fa/verify-setup
POST   /api/auth/2fa/disable

GET    /api/users/me
PUT    /api/users/me
GET    /api/users          [Admin]
GET    /api/users/{id}     [Admin]
PATCH  /api/users/{id}/role [Admin]

GET    /api/chat/rooms
POST   /api/chat/rooms
GET    /api/chat/rooms/{id}/messages
POST   /api/chat/rooms/{id}/messages
POST   /api/chat/bot

GET    /api/dashboard/stats     [Admin]
GET    /api/dashboard/analytics [Admin]
GET    /api/dashboard/activity  [Admin]

POST   /api/files/upload
GET    /api/files/{id}/download
GET    /api/files/my
DELETE /api/files/{id}

GET    /api/notifications
PATCH  /api/notifications/{id}/read
POST   /api/notifications/read-all
GET    /api/notifications/unread-count
POST   /api/notifications/broadcast [Admin]

GET    /health
```
