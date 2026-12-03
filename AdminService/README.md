# AgriConnect - AdminService

Standalone microservice package for **Administrator** (`AdminService`).

## Run locally

1. Ensure **.NET 9 SDK (`9.0.200+`)** is installed (`dotnet --version`).
2. Update `Backend/appsettings.json` SQL Server connection string if needed, or run directly:
   ```sh
   cd Backend
   dotnet restore AdminService.slnx
   dotnet run
   ```
   To run with a local SQLite database instead of SQL Server:
   ```powershell
   $env:DatabaseProvider = "Sqlite"
   dotnet run
   ```
3. Open **http://localhost:5038** in your browser.
   - API Documentation (Scalar): **http://localhost:5038/scalar/v1**
   - Only **Administrator** accounts can be registered and signed into this service.
