# AgriConnect

AgriConnect connects farmers, input suppliers, agriculture officers, and system administrators in Sri Lanka using a **standalone microservices architecture**. Each of the four services lives in its own independent folder (`AdminService/`, `FarmerService/`, `SupplierService/`, `OfficerService/`) with its own `Backend/`, `Frontend/`, database, login, and role-scoped registration.

[How to run each service](#how-to-run-each-service) · [Service map & data transfer](#service-map--data-transfer) · [Core features by role](#core-features-by-role) · [Database setup](#database-setup) · [EF Core migrations](#ef-core-migrations) · [GitHub team collaboration workflow](#github-team-collaboration-workflow) · [Common issues after downloading & running all 4 services](#common-issues-after-downloading--running-all-4-services) · [Additional platform notes](#additional-platform-notes) · [New PC checklist](#new-pc-checklist) · [Contributors](#contributors)

---

## How to run each service

> [!IMPORTANT]
> **There is no combined root launcher.** To display and use a service's interface, you **must `cd` into that specific service's `Backend` folder and run `dotnet run`**. Only that service's UI and login screen will be served on its port.

### Prerequisites
- Install the **[Microsoft .NET 9 SDK (`9.0.200+`)](https://dotnet.microsoft.com/en-us/download/dotnet/9.0)** (`dotnet --version`).
- Microsoft SQL Server (default `localhost` configuration in each service's `Backend/appsettings.json`), **or** set `$env:DatabaseProvider = "Sqlite"` to run locally without SQL Server.
- No hardcoded demo data or pre-seeded demo accounts are included-databases start clean, and you create accounts directly from each service's **Create an account** dialog.

### Start a single service (Standalone Mode)

Open a terminal, `cd` into the desired service's `Backend` folder, and run `dotnet run`:

- **AdminService** (Administrator login, user management, reports & password recovery):
  ```sh
  cd AdminService/Backend
  dotnet restore AdminService.slnx
  dotnet run
  ```
  Open **[http://localhost:5038](http://localhost:5038/)** (API docs: [http://localhost:5038/scalar/v1](http://localhost:5038/scalar/v1))

- **FarmerService** (Farmer login, supply requests, harvests, orders & public crop marketplace):
  ```sh
  cd FarmerService/Backend
  dotnet restore FarmerService.slnx
  dotnet run
  ```
  Open **[http://localhost:5128](http://localhost:5128/)** (Marketplace: [http://localhost:5128/marketplace.html](http://localhost:5128/marketplace.html) · API docs: [http://localhost:5128/scalar/v1](http://localhost:5128/scalar/v1))

- **SupplierService** (Supplier login, inventory, regional quotations & delivery tracking):
  ```sh
  cd SupplierService/Backend
  dotnet restore SupplierService.slnx
  dotnet run
  ```
  Open **[http://localhost:5022](http://localhost:5022/)** (API docs: [http://localhost:5022/scalar/v1](http://localhost:5022/scalar/v1))

- **OfficerService** (Officer login, request review/verification, compliance & district advice):
  ```sh
  cd OfficerService/Backend
  dotnet restore OfficerService.slnx
  dotnet run
  ```
  Open **[http://localhost:5029](http://localhost:5029/)** (API docs: [http://localhost:5029/scalar/v1](http://localhost:5029/scalar/v1))

### Run all 4 services together (Full Cross-Service Data Transfer)

To run the complete cross-service workflow (e.g. Farmer request -> Supplier quotation -> Officer approval -> Farmer order confirmation -> Supplier delivery -> Admin monitoring), open **4 separate terminals**, `cd` into each `Backend` folder above, and run `dotnet run` in each terminal. All four services automatically communicate over HTTP using shared `JwtSettings`, `PeerKey`, and CORS configuration.

---

## Service map & data transfer

| Service Folder | Port | Allowed Account Role | Database | Key Cross-Service Data Flow |
| :--- | :---: | :--- | :--- | :--- |
| `AdminService/` | `5038` | `Administrator` | `AgriConnect_AdminDb` | Owns central users/sessions (`AdminDb`); aggregates live reports, requests, quotes & deliveries from all peer services |
| `FarmerService/` | `5128` | `Farmer` | `AgriConnect_FarmerDb` | Resolves assigned district officer via `AdminService`; sends order allocations to `SupplierService`; reads approvals from `OfficerService` |
| `SupplierService/` | `5022` | `Supplier` | `AgriConnect_SupplierDb` | Reads open district supply requests from `FarmerService`; reads verification status from `OfficerService`; handles order delivery allocations |
| `OfficerService/` | `5029` | `AgricultureOfficer` | `AgriConnect_OfficerDb` | Reads assigned requests from `FarmerService` and supplier quotes from `SupplierService` for compliance review and approval |

Each folder is **100% self-contained** (`Backend/`, `Backend/Shared/`, `Frontend/`, `.slnx`, `.config/dotnet-tools.json`) and can be copied or shared independently with the developer working on that service.

---

## Core features by role

- **AdminService (`http://localhost:5038`)**: Administrator registration & sign-in, user lifecycle management (activate/disable accounts with instant session revocation), password recovery code issuance (rate-limited), cross-service analytics & audit logs.
- **FarmerService (`http://localhost:5128`)**: Farmer registration & sign-in, public crop marketplace (`/marketplace.html`), harvest listing management with images, district-targeted supply requests, officer-approved offer comparison, order confirmation, and delivery tracking.
- **SupplierService (`http://localhost:5022`)**: Supplier registration & sign-in, inventory & stock management, regional supply request inbox, formal quotation submission, and order fulfillment (`Pending` -> `Dispatched` -> `InTransit` -> `Delivered`).
- **OfficerService (`http://localhost:5029`)**: Agriculture Officer registration & sign-in, assigned supply request review, quotation compliance verification (`Compliant` / `Non-compliant`), approval/rejection decisions with remarks, and district agricultural recommendations.

---

## Database setup

### Default: Microsoft SQL Server
Each service's `Backend/appsettings.json` supplies a SQL Server connection string, and the service automatically applies EF Core migrations on startup. Check that the `Server=` value names a SQL Server instance available on your PC. Set `ConnectionStrings__DefaultConnection` in the terminal to override it without editing the shared config.

To use a **named instance** (e.g. `.\SQLEXPRESS`), set `ConnectionStrings__DefaultConnection` in that terminal before running `dotnet run`:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=.\SQLEXPRESS;Database=AgriConnect_FarmerDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True"
dotnet run
```

> [!NOTE]
> Each service validates that its SQL Server database name ends with `_AdminDb`, `_FarmerDb`, `_SupplierDb`, or `_OfficerDb`.

### Alternative: Local SQLite (No SQL Server required)
In the service's `Backend` terminal, set `DatabaseProvider` to `Sqlite` before running:

```powershell
$env:DatabaseProvider = "Sqlite"
dotnet run
```

---

## EF Core migrations

Inside any `<Service>/Backend` folder:

```sh
dotnet tool restore
dotnet ef migrations add <MigrationName>
dotnet ef database update
```

---

## GitHub team collaboration workflow

When 4 team members upload their individual service folders to the same GitHub repository and later download the full repository to run together:

1. **Repository root files to keep committed**:
   - All 4 service folders (`AdminService/`, `FarmerService/`, `SupplierService/`, `OfficerService/`)
   - Root `.gitignore` and `.gitattributes` (and each service's `.gitignore`) so build artifacts (`bin/`, `obj/`), local runtime files (`.runtime/`), local SQLite databases (`*.db`), and personal overrides (`appsettings.Development.json`) are never pushed.
   - This `README.md`.
2. **Edit only your own service folder**: Each developer should stage and push changes only inside their assigned folder (e.g., `git add FarmerService/`), always running `git pull --rebase origin main` before pushing.
3. **Never push machine-specific database settings**: Do not overwrite `Backend/appsettings.json` with your personal SQL Server instance name or Windows username. Use `$env:ConnectionStrings__DefaultConnection` or `$env:DatabaseProvider = "Sqlite"` locally instead.
4. **Keep cross-service configuration consistent**: All 4 `Backend/appsettings.json` files must keep matching `JwtSettings` (`SecretKey`, `Issuer`, `Audience`), `PeerKey`, service ports (`5038`, `5128`, `5022`, `5029`), and `AllowedOrigins`. If any teammate changes a shared key or port, all 4 services must use the same value.
5. **Keep `Backend/Shared/` synchronized**: `Shared/AgriConnect.Contracts/` and `Shared/Hosting/` are intentionally bundled inside every service so each folder builds standalone. Avoid editing shared DTOs unless all 4 services receive the same contract update.

---

## Common issues after downloading & running all 4 services

If you clone/download the repository after all 4 members have pushed their folders, watch out for these runtime issues and their fixes:

1. **Account works in one service but login fails in another (`AdminDb` vs `LocalAccounts`)**
   - **Cause:** If you register an account while `AdminService` (`5038`) is **offline**, that service saves the user in its own local `LocalAccounts` fallback table rather than the central `AdminDb`.
   - **Fix:** Start **`AdminService` (`5038`) first** (or start all 4 services together) before registering accounts intended for end-to-end cross-service workflows.
2. **`401 Unauthorized` or `403 Service authentication required` during cross-service calls**
   - **Cause:** One developer changed `JwtSettings:SecretKey`, `Issuer`, `Audience`, or `PeerKey` in their service's `Backend/appsettings.json` without matching the other 3 services.
   - **Fix:** Verify all 4 `Backend/appsettings.json` files share identical `JwtSettings` and `PeerKey` values, restart the services, then sign out and sign back in to obtain fresh tokens.
3. **SQL Server login failure or instance not found on a teammate's PC**
   - **Cause:** The configured server/instance name may belong to another PC, SQL Server may be stopped, or the selected authentication method may not be enabled on this instance.
   - **Fix:** Point `$env:ConnectionStrings__DefaultConnection` at your local SQL Server instance and keep the database name specific to the service (for FarmerService, it must end in `_FarmerDb`). Or set `$env:DatabaseProvider = "Sqlite"` before running `dotnet run` to use local SQLite without SQL Server.
4. **`409 Conflict` when a Farmer submits a Supply Request (`No active Agriculture Officer found for district`)**
   - **Cause:** When `AdminService` is running, `FarmerService` requires at least one registered active `AgricultureOfficer` in the Farmer's selected district so the request can be assigned automatically.
   - **Fix:** Open `OfficerService` (`http://localhost:5029`), create an Officer account for that district, and then submit the Farmer's supply request.
5. **`DirectoryNotFoundException` for `Backend/wwwroot` when forcing `ASPNETCORE_ENVIRONMENT=Development`**
   - **Cause:** Each service copies `Frontend/` into its build output (`wwwroot/` and `PageSource/`) and intentionally runs without a `Backend/wwwroot` folder. Forcing `ASPNETCORE_ENVIRONMENT=Development` triggers ASP.NET static web asset manifest lookup for `Backend/wwwroot`.
   - **Fix:** Run `dotnet run` directly without setting `ASPNETCORE_ENVIRONMENT=Development`. Scalar OpenAPI docs (`/scalar/v1`) are already enabled in `appsettings.json` via `"EnableOpenApi": true`.
6. **Port already in use (`5038`, `5128`, `5022`, `5029`)**
   - **Cause:** A previous `dotnet` background process is still bound to one of the service ports.
   - **Fix (PowerShell):** Check active listeners and stop stale processes:
     ```powershell
     Get-NetTCPConnection -LocalPort 5038,5128,5022,5029 -ErrorAction SilentlyContinue | Select-Object LocalPort, OwningProcess
     Stop-Process -Id <PID> -Force
     ```
7. **Restore or build errors after downloading ZIP / cloning**
   - **Cause:** Cached `bin/` or `obj/` folders copied from another machine with different NuGet cache paths.
   - **Fix:** Delete `bin/` and `obj/` inside each `<Service>/Backend/`, run `dotnet restore <Service>.slnx`, then `dotnet run`.

8. **`dotnet tool restore` says `.config/dotnet-tools.json` came from another computer and might be blocked**
   - **Cause:** Windows marks files downloaded from the internet with a security marker. The tool manifest is located at `<Service>/Backend/.config/dotnet-tools.json` (for example, `SupplierService/Backend/.config/dotnet-tools.json`).
   - **Fix (PowerShell):** If the repository is from a source you trust, open a PowerShell terminal in the service `Backend` folder and run:
     ```powershell
     Unblock-File -LiteralPath ".config\dotnet-tools.json"
     dotnet tool restore
     ```
   - This removes the downloaded-file marker from that manifest; it does not change the JSON contents. Do not unblock files from sources you do not trust.

9. **VS Code build fails with `MSB4062` and `System.Runtime, Version=10.0.0.0` in `Microsoft.NET.ProjectData.Tasks`**
   - **Cause:** Some C# Dev Kit versions add a project-data MSBuild task to the integrated terminal. That task may not load with the SDK selected by this repository `global.json`. See the [C# Dev Kit issue](https://github.com/microsoft/vscode-dotnettools/issues/3965).
   - **Fix (PowerShell, current terminal):** Disable the optional project-data build task and run the service:
     ```powershell
     $env:EnableProjectDataOnBuild = "false"
     dotnet run
     ```
     For a build only, use `dotnet build -p:EnableProjectDataOnBuild=false`.
10. **Startup migration fails with `There is already an object named 'Farmers' in the database` (SQL Server error 2714)**
    - **Cause:** The database already has the `Farmers` table, while EF Core does not see the corresponding migration in `__EFMigrationsHistory`. The connection may point to an existing database with a mismatched schema or migration history.
    - **Fix:** First verify `ConnectionStrings__DefaultConnection` points to the intended service database. If the database has data to keep, do not drop it; back it up and reconcile its schema and migration history before running migrations.
    - **Disposable local database only:** The following SQL permanently deletes all data in the named database. Run it in a SQL Server query window connected to `master` only when you are certain the Farmer database can be reset:
      ```sql
      ALTER DATABASE [AgriConnect_FarmerDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
      DROP DATABASE [AgriConnect_FarmerDb];
      ```
      Then run `dotnet run` from `FarmerService/Backend`; startup applies the migrations and recreates the database. For another service, replace the database name with that service database. Never drop all service databases to fix one service.

---

## Additional platform notes

- **Multiple roles open at once:** Because each service runs on its own origin port (`5038`, `5128`, `5022`, `5029`), browser `localStorage` sessions stay isolated per port. You can log in as Admin, Farmer, Supplier, and Officer simultaneously in 4 separate browser tabs.
- **Password recovery workflow:** Every login dialog includes a **Forgot Password** flow backed by `AdminService` (`Admin -> Password Recovery`), where Administrators can issue rate-limited recovery codes for users without external email setup.
- **Static assets & images:** All role UI pages and user-uploaded images reside inside each service's own `Frontend/` directory; no shared root `Frontend/` folder is needed.

---

## New PC checklist

1. **Delete `bin/` and `obj/`** inside `<Service>/Backend/` if copying the folder from another computer, then run `dotnet restore <Service>.slnx`.
2. **Verify .NET 9 SDK (`9.0.200+`)** is installed (`dotnet --list-sdks`).
3. **Ensure ports `5038`, `5128`, `5022`, `5029` are free** before starting the services.
4. **Always open the service via `http://localhost:<PORT>`** in the browser (never open `.html` files via `file://`).
5. **Run from `Backend/`**: Always `cd` into `<Service>/Backend` before executing `dotnet run`.

---

## Contributors

| Developer | GitHub | Service Ownership |
| :--- | :--- | :--- |
| Kasun | [@kasunchamod076-dev](https://github.com/kasunchamod076-dev) | `SupplierService` + Frontend |
| Rizone | [@RizoneMeshak](https://github.com/RizoneMeshak) | `FarmerService` + Frontend |
| Niron | [@NironNithushan](https://github.com/NironNithushan) | `AdminService` & `OfficerService` + Frontend |
