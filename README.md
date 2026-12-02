# AgriConnect

AgriConnect connects farmers, input suppliers, agriculture officers, and system administrators in Sri Lanka using a **standalone microservices architecture**. Each of the four services lives in its own independent folder (`AdminService/`, `FarmerService/`, `SupplierService/`, `OfficerService/`) with its own `Backend/`, `Frontend/`, database, login, and role-scoped registration.

[How to run each service](#how-to-run-each-service) · [Service map & data transfer](#service-map--data-transfer) · [Core features by role](#core-features-by-role) · [Database setup](#database-setup) · [EF Core migrations](#ef-core-migrations) · [GitHub team collaboration workflow](#github-team-collaboration-workflow) · [Common issues after downloading & running all 4 services](#common-issues-after-downloading--running-all-4-services) · [Additional platform notes](#additional-platform-notes) · [New PC checklist](#new-pc-checklist) · [Contributors](#contributors)

---

## Contributors

| Developer | GitHub | Service Ownership |
| :--- | :--- | :--- |
| Kasun | [@kasunchamod076-dev](https://github.com/kasunchamod076-dev) | `SupplierService` + Frontend |
| Rizone | [@RizoneMeshak](https://github.com/RizoneMeshak) | `FarmerService` + Frontend |
| Niron | [@NironNithushan](https://github.com/NironNithushan) | `AdminService` & `OfficerService` + Frontend |