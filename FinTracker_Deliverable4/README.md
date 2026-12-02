# FinTracker – Deliverable 4

Deliverable 4 extends the supplied Deliverable 3 ASP.NET Core MVC project. The existing Bootstrap UI, page layouts, authentication pages, dashboard cards, transaction forms, Dapper-based finance data access, and Identity/EF Core setup are retained. New services are added around the existing screens.

## Technology

- ASP.NET Core MVC – .NET 10
- SQL Server / Azure SQL
- ASP.NET Core Identity + EF Core (Identity tables)
- Dapper (finance transaction CRUD)
- Generic Repository Pattern: `IRepository<T>` and `Repository<T>`
- Dependency Injection
- MVC View Components
- ASP.NET Core Session
- SignalR real-time notifications
- In-memory caching (`IMemoryCache`)
- Bootstrap 5.3

## New Deliverable 4 features

### 1. Generic Repository

- `Repositories/IRepository.cs` defines generic owner-scoped CRUD methods.
- `Repositories/Repository.cs` provides the reusable Dapper implementation.
- `ITransactionRepository` extends `IRepository<FinanceTransaction>`.
- `TransactionRepository` supplies the fixed `FinanceTransactions` table name and adds cache behavior.

The repository methods require an `ownerId`. SQL statements always include `UserId = @OwnerId` for reads, updates, and deletes. This preserves the existing rule that one user cannot access another user's transactions. Table names are supplied by the concrete repository, never by browser input.

### 2. View Components

- `FinancialSummaryViewComponent` builds the existing dashboard totals and recent-transaction model.
- Its view is at `Views/Shared/Components/FinancialSummary/Default.cshtml` and preserves the existing dashboard card/table markup.
- `NotificationBellViewComponent` supplies the small live-alert indicator in the authenticated navigation bar.

### 3. Sessions

Session services and middleware are configured in `Program.cs`. The application stores the signed-in user's ID in session and records the last dashboard visit. Logout clears the session. Session is not used as a replacement for Identity authentication or authorization.

### 4. SignalR notifications

- `Hubs/NotificationHub.cs` is an authenticated hub at `/notificationHub`.
- Each connected user is placed in a SignalR group based on their Identity user ID.
- `Services/SignalRNotificationService.cs` sends messages only to that user's group.
- Adding, editing, or deleting a transaction sends a live notification to the signed-in user's connected browser session(s).
- The existing layout loads the SignalR browser client and displays a temporary Bootstrap-style alert when a message arrives.

The hub requires authentication and does not expose a client-callable method for joining arbitrary user groups.

### 5. In-memory cache

`AddMemoryCache()` is registered in `Program.cs`. `TransactionRepository` caches each user's transaction list under a user-specific key for up to two minutes. Add, update, and delete operations invalidate that user's cache. This is a per-process cache: it is suitable for local development and a single app instance, but it is not shared across multiple Azure instances.

### 6. Azure deployment

The application can be deployed to Azure App Service with Azure SQL Database. Connection strings and secrets must be supplied through App Service Configuration / environment variables, not committed to source control. The app uses the standard ASP.NET Core configuration key `ConnectionStrings__DefaultConnection`.

For a single App Service instance, enable WebSockets in App Service Configuration for SignalR connections. If scaling the app to multiple instances, use Azure SignalR Service for managed connection scale-out and replace the in-process memory cache with a distributed cache such as Azure Cache for Redis. The current `IMemoryCache` is intentionally in-process and is not a cross-instance cache.

## Project structure additions

```text
FinTracker/
├── Hubs/
│   └── NotificationHub.cs
├── Services/
│   ├── INotificationService.cs
│   └── SignalRNotificationService.cs
├── Repositories/
│   ├── IRepository.cs
│   ├── Repository.cs
│   ├── ITransactionRepository.cs
│   └── TransactionRepository.cs
├── ViewComponents/
│   ├── FinancialSummaryViewComponent.cs
│   └── NotificationBellViewComponent.cs
├── Views/Shared/Components/
│   ├── FinancialSummary/Default.cshtml
│   └── NotificationBell/Default.cshtml
└── appsettings.Production.json
```

## Run locally on Windows

### 1. Prerequisites

- .NET 10 SDK
- SQL Server LocalDB (or SQL Server)
- Visual Studio 2026 or VS Code
- Optional: SSMS

### 2. Open and restore

Extract the ZIP, open the `FinTracker` folder, and open `FinTracker.csproj`.

Open a terminal in the folder containing `FinTracker.csproj`:

```powershell
dotnet restore
```

### 3. Configure SQL Server

The default development connection string is in `appsettings.json`:

```text
Server=(localdb)\MSSQLLocalDB;Database=FinTrackerDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True
```

Change it if your SQL Server instance is different.

### 4. Create Identity tables

The project contains the existing Identity migration. Run:

```powershell
dotnet ef database update
```

If the EF command is unavailable:

```powershell
dotnet tool install --global dotnet-ef
```

Restart the terminal if necessary and retry `dotnet ef database update`.

### 5. Create the finance table

In SSMS, connect to `(localdb)\MSSQLLocalDB`, select `FinTrackerDb`, open `Database/FinanceTables.sql`, and execute it once. Do not run it again if `FinanceTransactions` already exists.

### 6. Optional administrator account

In PowerShell, from the project folder, set your own credentials:

```powershell
$env:AdminUser__Email = "admin@fintracker.local"
$env:AdminUser__Password = "ChooseYourOwnStrongPassword123"
```

The password is not stored in the project. The Users page remains restricted to the seeded administrator.

### 7. Run

```powershell
dotnet run
```

Open the local HTTPS URL shown in the terminal. Register or log in, add a transaction, and keep the app open in a browser tab to see the SignalR notification when a transaction is created, edited, or deleted.

## Azure App Service deployment outline

1. Create an Azure SQL Database and configure its firewall to allow the App Service connection.
2. Create an Azure App Service using a .NET 10 runtime (or deploy as a framework-dependent/self-contained application supported by your App Service configuration).
3. Publish the project from Visual Studio or with `dotnet publish -c Release`.
4. In App Service → Settings → Environment variables, add `ConnectionStrings__DefaultConnection` with the Azure SQL connection string. Also add `AdminUser__Email` and `AdminUser__Password` if you need the optional administrator.
5. Set `ASPNETCORE_ENVIRONMENT` to `Production`.
6. Apply the existing Identity migration and run `Database/FinanceTables.sql` against Azure SQL before using the application.
7. Enable WebSockets in App Service Configuration and restart the app.
8. Configure HTTPS and verify registration, transaction isolation, and notifications.

Do not put production database passwords or administrator credentials in `appsettings.json` or source control. For a multi-instance production deployment, configure Azure SignalR Service and a distributed cache; `IMemoryCache` is local to each app instance.

## Verification checklist

- Existing login, registration, dashboard, transactions, edit, and delete pages still use the original visual design.
- Each signed-in user sees only their own finance transactions.
- Generic repository methods use the authenticated user's ID as owner scope.
- Dashboard totals and recent transactions are served through the FinancialSummary View Component.
- Transaction lists are cached per user and invalidated after writes.
- Session is initialized for signed-in users and cleared at logout.
- SignalR sends transaction notifications only to the matching user's group.
- Azure deployment settings are supplied through environment variables / App Service Configuration.
