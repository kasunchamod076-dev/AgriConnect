# Contributing to AgriConnect

AgriConnect uses a standalone microservices layout with four independent service folders (`AdminService/`, `FarmerService/`, `SupplierService/`, `OfficerService/`). Follow these project guidelines when contributing changes.

## Branching Workflow

- `main`: Final release branch (merge via Pull Request from `development`).
- `development`: Shared integration branch combining all services.
- Service feature branches:
  - `feature/admin` (`AdminService/`)
  - `feature/farmers` (`FarmerService/`)
  - `feature/suppliers` (`SupplierService/`)
  - `feature/officer` (`OfficerService/`)

Create or work on your assigned service branch from `development`, then open a Pull Request into `development` once verified.

## Repository Rules

1. **Edit only your assigned service folder:** Stage and push changes only inside your service directory (for example, `SupplierService/`).
2. **Do not commit build or local runtime files:** Never commit `bin/`, `obj/`, `.runtime/`, `*.db`, `*.log`, `.vs/`, or `appsettings.Development.json`.
3. **Keep `Backend/appsettings.json` machine-neutral:** Do not overwrite `appsettings.json` with personal SQL Server instance names or local credentials. Use environment variables locally instead:
   - `$env:DatabaseProvider = "Sqlite"`
   - `$env:ConnectionStrings__DefaultConnection = "..."`
4. **Keep cross-service configuration consistent:** All services must retain matching `JwtSettings` (`SecretKey`, `Issuer`, `Audience`), `PeerKey`, and ports (`5038`, `5128`, `5022`, `5029`).
5. **Keep `Backend/Shared/` synchronized:** `Shared/AgriConnect.Contracts/` and `Shared/Hosting/` are bundled per service so each builds standalone. Do not modify shared contracts unless all four services receive the same update.

## Build Verification Before Pushing

Run inside your service's `Backend/` directory before committing or opening a Pull Request:

```sh
dotnet restore <ServiceName>.slnx
dotnet build <ServiceName>.slnx --no-restore
```

Confirm the build finishes with `0 Warning(s)` and `0 Error(s)`.
