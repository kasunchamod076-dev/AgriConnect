# AgriConnect - OfficerService

Standalone microservice package for **AgricultureOfficer** (`OfficerService`).

## Run locally

1. Ensure **.NET 9 SDK (`9.0.200+`)** is installed (`dotnet --version`).
2. Update `Backend/appsettings.json` SQL Server connection string if needed, or run directly:
   ```sh
   cd Backend
   dotnet restore OfficerService.slnx
   dotnet run
   ```
   To run with a local SQLite database instead of SQL Server:
   ```powershell
   $env:DatabaseProvider = "Sqlite"
   dotnet run
   ```
3. Open **http://localhost:5029** in your browser.
   - API Documentation (Scalar): **http://localhost:5029/scalar/v1**
   - Only **AgricultureOfficer** accounts can be registered and signed into this service.
