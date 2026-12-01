# AgriConnect - GitHub Team Collaboration, Branching & Merge Guide

This guide documents the exact **file upload order**, **6-branch workflow** (`4 service branches -> developer -> main`), **Git commit/push commands**, **merge procedures**, and **branch/merge conflict fixes** for all 4 developers.

---

## 1. Branch Architecture Overview

![AgriConnect 6-Branch Upload & Merge Order](docs/images/branch-workflow.jpg)

```mermaid
flowchart LR
    A["service/admin-service<br/>(AdminService/)"] --> D["developer<br/>(Integration & Full E2E Testing)"]
    B["service/farmer-service<br/>(FarmerService/)"] --> D
    C["service/supplier-service<br/>(SupplierService/)"] --> D
    E["service/officer-service<br/>(OfficerService/)"] --> D
    D -->|"Final PR after E2E test passes"| M["main<br/>(Protected Final Release)"]
```

| Branch Name | Purpose | Who Pushes Here |
| :--- | :--- | :--- |
| `main` | Protected final release / submission branch | Only merged from `developer` via Pull Request after full 4-service testing |
| `developer` | Shared integration branch where all 4 services are combined and tested | Receives Pull Requests / merges from the 4 `service/*` branches |
| `service/admin-service` | Admin microservice (`AdminService/` only) | AdminService Developer |
| `service/farmer-service` | Farmer microservice (`FarmerService/` only) | FarmerService Developer |
| `service/supplier-service` | Supplier microservice (`SupplierService/` only) | SupplierService Developer |
| `service/officer-service` | Officer microservice (`OfficerService/` only) | OfficerService Developer |

> [!IMPORTANT]
> Never commit or push service uploads directly to `main`. Always follow: **Service Branch -> `developer` -> `main`**.

---

## 2. Exact File Upload Order & Structure

### Step 0: Repository Root Foundation (Uploaded First on `main`)
One team member (Repo Creator / Team Lead) uploads ONLY the root foundation files first:

1. `.gitignore` (blocks `bin/`, `obj/`, `.runtime/`, `*.db`, `*.log`, `appsettings.Development.json`, `appsettings.*.local.json`)
2. `.gitattributes` (enforces consistent Windows/Linux line endings via `* text=auto`)
3. `README.md` (project & run guide)
4. `GITHUB_WORKFLOW.md` and `docs/images/` (this team collaboration guide & visual diagrams)

### Step 1-4: Per-Service Folders (Uploaded on Separate Service Branches)
Each developer uploads **only** their own standalone service folder containing:

```text
<ServiceName>/
|-- .gitignore
|-- README.md
|-- Backend/
|   |-- <ServiceName>.csproj
|   |-- <ServiceName>.slnx
|   |-- Program.cs
|   |-- appsettings.json
|   |-- Directory.Build.props
|   |-- global.json
|   |-- .config/dotnet-tools.json
|   |-- Properties/launchSettings.json
|   |-- Controllers/
|   |-- Data/
|   |-- DTOs/
|   |-- IServices/
|   |-- Migrations/
|   |-- Models/
|   |-- Services/
|   `-- Shared/
|       |-- AgriConnect.Contracts/
|       `-- Hosting/
`-- Frontend/
    |-- Assets/
    |-- CSS/
    |-- HTML/
    |-- JavaScript/
    `-- (index.html - FarmerService only)
```

- **Never commit:** `bin/`, `obj/`, `.runtime/`, `*.db`, `*.user`, `.vs/`, or `appsettings.Development.json`.

---

## 3. Step-by-Step Git & GitHub Workflow

### Phase A - Repo Creator: Initialize Clean `main` and `developer`

> [!WARNING]
> If your local folder still points to an older repository history (such as `AgriConnect-test` with old monolith files), clone the new empty GitHub repo into a fresh folder and copy in only `.gitignore`, `.gitattributes`, `README.md`, `GITHUB_WORKFLOW.md`, `docs/`, and the 4 service folders cleanly.

```powershell
# 1. Clone the new GitHub repository into a clean folder
git clone https://github.com/<your-org-or-user>/<your-repo>.git
cd <your-repo>

# 2. Ensure you are on main
git checkout -b main

# 3. Copy root files (.gitignore, .gitattributes, README.md, GITHUB_WORKFLOW.md, docs/) and commit them first
git add .gitignore .gitattributes README.md GITHUB_WORKFLOW.md docs/
git commit -m "chore: initialize root config and documentation"
git push -u origin main

# 4. Create the 'developer' integration branch from main
git checkout -b developer
git push -u origin developer
```

*(Recommended on GitHub.com: **Settings -> Branches -> Add branch protection rule** for `main` -> enable **Require a pull request before merging**.)*

---

### Phase B - All 4 Developers: Branch from `developer` & Upload Own Service

Each member clones the repo, checks out `developer`, creates their service branch, copies ONLY their own `<Service>/` folder into the repo root, verifies `git status`, and pushes.

#### 1. Developer 1 - `AdminService` (`service/admin-service`)
```powershell
git clone https://github.com/<your-org-or-user>/<your-repo>.git
cd <your-repo>
git checkout developer
git pull origin developer
git checkout -b service/admin-service

# Copy AdminService/ folder into the repo root
git status
git add AdminService/
git commit -m "feat(admin): add standalone AdminService backend, frontend, and migrations"
git push -u origin service/admin-service
```

#### 2. Developer 2 - `FarmerService` (`service/farmer-service`)
```powershell
git clone https://github.com/<your-org-or-user>/<your-repo>.git
cd <your-repo>
git checkout developer
git pull origin developer
git checkout -b service/farmer-service

# Copy FarmerService/ folder into the repo root
git status
git add FarmerService/
git commit -m "feat(farmer): add standalone FarmerService with marketplace, crops, requests, and orders"
git push -u origin service/farmer-service
```

#### 3. Developer 3 - `SupplierService` (`service/supplier-service`)
```powershell
git clone https://github.com/<your-org-or-user>/<your-repo>.git
cd <your-repo>
git checkout developer
git pull origin developer
git checkout -b service/supplier-service

# Copy SupplierService/ folder into the repo root
git status
git add SupplierService/
git commit -m "feat(supplier): add standalone SupplierService with inventory, quotations, and deliveries"
git push -u origin service/supplier-service
```

#### 4. Developer 4 - `OfficerService` (`service/officer-service`)
```powershell
git clone https://github.com/<your-org-or-user>/<your-repo>.git
cd <your-repo>
git checkout developer
git pull origin developer
git checkout -b service/officer-service

# Copy OfficerService/ folder into the repo root
git status
git add OfficerService/
git commit -m "feat(officer): add standalone OfficerService with verifications, compliance, and district advice"
git push -u origin service/officer-service
```

---

### Phase C - Merging the 4 Service Branches into `developer`

Merge order: **AdminService -> FarmerService -> SupplierService -> OfficerService**.
*(Because each branch touches only its own folder, merging all 4 into `developer` produces 0 folder conflicts.)*

#### Option 1: GitHub Pull Requests (Recommended)
1. On GitHub, open **Pull Requests -> New pull request**.
2. Set **base: `developer`** <- **compare: `service/admin-service`** (repeat for `service/farmer-service`, `service/supplier-service`, `service/officer-service`).
3. Verify **Files changed** includes only that service's folder (`AdminService/`, etc.).
4. Click **Create pull request** -> **Merge pull request** -> **Confirm merge**.

#### Option 2: Git CLI
```powershell
git checkout developer
git pull origin developer

git merge --no-ff origin/service/admin-service -m "merge: integrate AdminService into developer"
git merge --no-ff origin/service/farmer-service -m "merge: integrate FarmerService into developer"
git merge --no-ff origin/service/supplier-service -m "merge: integrate SupplierService into developer"
git merge --no-ff origin/service/officer-service -m "merge: integrate OfficerService into developer"

git push origin developer
```

---

### Phase D - Verify All 4 Services Together on `developer`

Before merging `developer` into `main`, pull `developer` on a test PC and verify build + full workflow:

```powershell
git checkout developer
git pull origin developer

# 1. Restore and build all 4 solutions (must pass with 0 Warnings, 0 Errors)
foreach ($s in @('AdminService','FarmerService','SupplierService','OfficerService')) {
  dotnet restore "$s/Backend/$s.slnx"
  dotnet build "$s/Backend/$s.slnx" --no-restore
}
```

Open 4 terminals (`cd <Service>/Backend && dotnet run`) and test end-to-end:
1. Register Administrator (`5038`), Officer (`5029`), Supplier (`5022`), Farmer (`5128`).
2. Confirm cross-service login isolation (each role signs in only on its own service).
3. Publish Harvest -> check Marketplace (`5128/marketplace.html`), Admin `Harvest` tab, and Officer `District harvests` tab.
4. Submit Supply Request -> Supplier Inventory & Quotation -> Officer Approval -> Farmer Confirm Order -> Supplier Delivery (`Delivered`) -> Admin `Transactions` & `Monitoring`.

---

### Phase E - Final Merge: `developer` -> `main`

Only after Phase D passes completely:

#### Option 1: GitHub Pull Request (Recommended)
1. Open **Pull Requests -> New pull request**.
2. Set **base: `main`** <- **compare: `developer`**.
3. Title: `release: merge verified AgriConnect services from developer into main`.
4. Click **Create pull request** -> **Merge pull request**.

#### Option 2: Git CLI
```powershell
git checkout main
git pull origin main
git merge --no-ff developer -m "release: merge verified AgriConnect microservices from developer"
git push origin main

# Optional release tag
git tag -a v1.0.0 -m "AgriConnect standalone microservices release"
git push origin v1.0.0
```

---

## 4. Visual Guide: Using GitHub Desktop App

If you prefer **GitHub Desktop** instead of terminal commands, follow these exact steps:

![GitHub Desktop - Step-by-Step Team Upload Guide](docs/images/github-desktop-guide.jpg)

### Step A - Clone & Switch to `developer`
1. Open **GitHub Desktop** -> **File -> Clone Repository...** -> select `<your-repo>` and clone into a clean local folder.
2. In the top bar, click **Current Branch** and select **`developer`** (click **Fetch origin** / **Pull origin** so you have the latest files).
   - *(If the Repo Creator is initializing `developer` in GitHub Desktop for the first time: stay on `main` -> click **Current Branch** -> **New Branch** (`Ctrl+Shift+N`) -> name it `developer` -> **Publish branch**.)*

### Step B - Create Your Service Branch (`service/*`)
1. With **Current Branch: `developer`** selected, open the **Current Branch** dropdown and click **New Branch** (or press `Ctrl+Shift+N` / **Branch -> New Branch...**).
2. Enter your exact branch name:
   - `service/admin-service` (Admin developer)
   - `service/farmer-service` (Farmer developer)
   - `service/supplier-service` (Supplier developer)
   - `service/officer-service` (Officer developer)
3. Ensure **Based on `developer`** is selected -> click **Create branch**.

### Step C - Copy Your Folder, Stage ONLY Your Service & Push
1. Copy **only** your `<Service>/` folder (e.g. `FarmerService/`) into the cloned repository root folder.
2. Return to **GitHub Desktop** -> look at the left **Changes** tab:
   - Verify **ONLY** files inside `<YourService>/` are checked (if any unrelated folder or `bin/`/`obj/` file shows up, uncheck it or verify `.gitignore`).
3. At the bottom-left, type a clear Summary (e.g., `feat(farmer): add standalone FarmerService`).
4. Click **Commit to `service/farmer-service`**.
5. Click **Publish branch** (or **Push origin**) in the top bar.

### Step D - Pull Request & Merge (`service/*` -> `developer` -> `main`)
1. In GitHub Desktop, click **Preview Pull Request** (or **Branch -> Create Pull Request**, `Ctrl+R`) -> review your changes, then click **Create pull request** to open GitHub.com in your browser.
2. On GitHub.com, verify the direction arrow reads:
   - **base: `developer`** `<-` **compare: `service/<your-service>`**
3. Click **Create pull request** -> confirm zero conflicts -> **Merge pull request**.
4. **Updating your branch later in GitHub Desktop:** Switch to **`developer`** -> **Pull origin** -> switch back to **`service/<your-service>`** -> **Branch -> Merge into current branch...** -> choose `developer`.
5. **Final release to `main`:** After all 4 services pass E2E testing on `developer`, open a Pull Request with **base: `main`** `<-` **compare: `developer`** and merge.

> [!TIP]
> **If GitHub Desktop warns of a Merge Conflict:** Click **Open in Visual Studio Code** directly from the conflict dialog, resolve the `<<<<<<<` / `>>>>>>>` blocks using VS Code's inline buttons, save the file, then return to GitHub Desktop and click **Continue merge**.

---

## 5. Visual Guide: Using VS Code & GitLens

If you work inside **VS Code** with the **GitLens** extension installed:

![VS Code & GitLens - Branch, Commit & Merge Conflict Guide](docs/images/vscode-gitlens-guide.jpg)

### Step A - Create Your Service Branch from `developer` (GitLens Branches Panel)
1. Open the cloned repository folder in **VS Code**.
2. Click the **Source Control** icon (`Ctrl+Shift+G`) or the **GitLens** sidebar icon.
3. Expand **`GITLENS: BRANCHES`** -> ensure you have fetched remote branches (**Refresh / Fetch** icon).
4. Right-click **`developer`** (or `origin/developer`) -> select **Create Branch...** -> enter `service/<your-service>` and switch to it (green checkmark indicates active branch).

### Step B - Stage ONLY Your Service & Commit (Source Control)
1. Copy/edit files **only** inside your assigned `<Service>/` folder.
2. Open **Source Control** -> under **Changes**, hover over **only** your `<YourService>/` folder (or individual files inside it) and click **`+` (Stage Changes)**.
   - Leave any unrelated service files unstaged (or discard accidental edits).
3. Enter your commit message at the top (e.g., `feat(supplier): add SupplierService`), then click **Commit** -> **Sync Changes** (or **Publish Branch**).

### Step C - Merge `service/*` into `developer` & Final `developer` -> `main` (GitLens Branches / Commit Graph)
1. In the **`GITLENS: BRANCHES`** panel (works for free on both public and private repos; visual **Commit Graph** works for free on public repos and requires GitLens Pro on private repos), double-click **`developer`** to check it out, then click **Pull** to get the latest team commits.
2. Right-click `service/<your-service>` (or `origin/service/<your-service>`) -> click **Merge Branch into Current Branch** (repeat in order: Admin -> Farmer -> Supplier -> Officer), then click **Sync Changes / Push**.
   - *(Alternatively in built-in VS Code without GitLens Pro: press `Ctrl+Shift+P` -> run **`Git: Merge Branch`** and pick the branch to merge into `developer`.)*
3. Test all 4 services together on `developer`.
4. Check out **`main`**, right-click **`developer`** -> **Merge Branch into Current Branch** (or open a Pull Request `developer -> main` on GitHub) -> **Push**.

### Step D - Resolve Merge Conflicts in VS Code (with GitLens)
1. If a merge conflict occurs (e.g., in `appsettings.json` or `README.md`), VS Code highlights the file under **Merge Changes**.
2. Open the conflicted file -> either click **Resolve in Merge Editor** (bottom-right 3-way view in newer VS Code) or use the inline CodeLens actions above each conflict block:
   - **`Accept Current Change`** (keep the destination branch version, e.g., `developer`)
   - **`Accept Incoming Change`** (take the incoming branch version)
   - **`Accept Both Changes`** (combine both changes when editing `README.md`)
   - **`Compare Changes`** (side-by-side diff view)
3. **Important rule for `appsettings.json`:** Always keep the shared `JwtSettings` (`SecretKey`, `Issuer`, `Audience`) and `PeerKey` identical across all 4 services, and never commit personal local SQL Server passwords.
4. Save (`Ctrl+S`), click **`+` (Stage Changes)** on the resolved file, and click **Commit** to finish the merge.

---

## 6. Ongoing Updates After Initial Setup

```powershell
# 1. Pull latest integration branch
git checkout developer
git pull origin developer

# 2. Update your service branch before editing or pushing
git checkout service/farmer-service
git merge developer

# 3. Stage ONLY your own service folder
git add FarmerService/
git commit -m "fix(farmer): short description of change"
git push origin service/farmer-service

# 4. Open Pull Request: service/farmer-service -> developer
```

---

## 7. Common Branching, Merge & Post-Download Issues (With Fixes)

| # | Issue | Cause | Fix |
| :---: | :--- | :--- | :--- |
| 1 | **`! [rejected] ... (non-fast-forward)` on `git push`** | Remote branch has newer commits from another teammate | `git pull --rebase origin <branch-name>` then `git push origin <branch-name>` |
| 2 | **Merge conflict in `Backend/appsettings.json`** | Someone edited `appsettings.json` for local SQL Server or changed `JwtSettings`/`PeerKey` | Restore shared `appsettings.json` (`git checkout -- <Service>/Backend/appsettings.json`). Use `$env:ConnectionStrings__DefaultConnection` or `$env:DatabaseProvider = "Sqlite"` locally instead of editing `appsettings.json`. Keep `JwtSettings` and `PeerKey` identical across all 4 services. |
| 3 | **Merge conflict in `README.md` or `.gitignore`** | Two branches edited root files simultaneously | Keep root files edited only on `developer` or a single maintenance PR; if conflicted, inspect `<<<<<<<`, combine cleanly, remove markers, and run `git add <file> && git commit`. |
| 4 | **`bin/`, `obj/`, `.runtime/`, or `*.db` pushed to GitHub** | `.gitignore` missing before `git add`, or forced add | Run `git rm -r --cached */Backend/bin */Backend/obj */Backend/.runtime *.db`, verify `.gitignore`, commit and push. |
| 5 | **Committed directly on `main` or `developer` instead of `service/*`** | Forgot to switch to service branch before committing | Before pushing:<br>`git branch service/<name>`<br>`git reset --hard origin/<current-branch>`<br>`git checkout service/<name>`<br>`git push -u origin service/<name>` |
| 6 | **`fatal: refusing to merge unrelated histories`** | Developer ran `git init` separately instead of cloning `origin` first | Always clone the shared GitHub repo first (`git clone`). Never push an independent `git init` history. |
| 7 | **Wrong nested folder path (`FarmerService/FarmerService/...`)** | Extracted ZIP inside an existing named folder | Ensure `<RepoRoot>/<Service>/Backend/<Service>.slnx` and `<RepoRoot>/<Service>/Frontend/` sit directly inside `<RepoRoot>/<Service>/`. |
| 8 | **`DirectoryNotFoundException` for `Backend/wwwroot`** | Running with `ASPNETCORE_ENVIRONMENT=Development` triggers static asset manifest lookup | Run `dotnet run` inside `<Service>/Backend/` without setting `ASPNETCORE_ENVIRONMENT=Development`. OpenAPI Scalar (`/scalar/v1`) is already enabled via `"EnableOpenApi": true`. |
| 9 | **`Email or password is incorrect, or this account is inactive`** | Account registered when `AdminService` (`5038`) was offline (saved in `LocalAccounts`), or signed into the wrong service port | Use each role's own port (`Admin: 5038`, `Farmer: 5128`, `Supplier: 5022`, `Officer: 5029`). For cross-service accounts, register while `AdminService` is running. |
| 10 | **CRLF vs LF line-ending diff noise** | Different Windows/macOS/Linux Git autocrlf configs | Handled automatically by root `.gitattributes` (`* text=auto`). |

---

## 8. Commit Message Convention

- `chore: initialize root config and documentation`
- `feat(admin): add AdminService standalone package`
- `feat(farmer): add FarmerService standalone package`
- `feat(supplier): add SupplierService standalone package`
- `feat(officer): add OfficerService standalone package`
- `fix(supplier): prevent deleting quoted inventory items`
- `merge: integrate service/farmer-service into developer`
- `release: merge developer into main`
