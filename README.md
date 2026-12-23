# StockFlow
**Simplify Inventory. Accelerate Business.**

A portfolio application for a small distributor. Separate spreadsheets can leave sales staff looking at stock that has already shipped. StockFlow records the current quantity, order state and stock ledger together. A buyer can approve an order without counting goods before they arrive.

## What works locally
- Role-based catalog, contact and user screens, search, stock adjustments, movement history and audit events.
- Purchase approval and receipt, sales confirmation, completion and cancellation, optimistic concurrency and INR totals.
- Database-backed dashboard, charts, filtered reports, CSV, print styles, light and dark themes and a read-only visitor session.

See [verification and limitations](PROGRESS.md) before presenting the project.

## Architecture
```mermaid
flowchart LR
 Browser[React and RTK Query] -->|JSON over HTTP| API[ASP.NET Core controllers]
 API --> Application[DTOs and workflows]
 API --> Infrastructure[EF Core and Identity]
 Infrastructure --> Application
 Application --> Domain[Orders and stock rules]
 Infrastructure --> DB[(SQL Server or local SQLite)]
```

```mermaid
erDiagram
 Account ||--o{ UserRole : has
 Role ||--o{ UserRole : grants
 Account ||--o{ Session : refreshes
 Category ||--o{ Product : groups
 Supplier ||--o{ Product : supplies
 Supplier o|--o{ Order : purchase
 Customer o|--o{ Order : sale
 Order ||--|{ Line : contains
 Product ||--o{ Line : identifies
 Product ||--o{ Movement : changes
 Audit {
 string Actor
 string Entity
 string Reference
 string Action
 }
```

| Directory | Responsibility |
|---|---|
| StockFlow.API | HTTP, JWT, Swagger, controller queries, migrations |
| StockFlow.Application | Contracts, FluentValidation and stock workflow |
| StockFlow.Domain | Entities and invariants |
| StockFlow.Infrastructure | Identity, EF model and sample data |
| StockFlow.UnitTests and StockFlow.IntegrationTests | Rules and relational tests |
| web/src | React shell, shared record screens, dashboard, Redux and API |
| docs | Design, setup and portfolio material |

Built with .NET SDK 10.0.405, EF Core 10.0.16, Swashbuckle 10.3.1, Node 24, React 19, TypeScript 5.9, Vite 7, MUI 7, RTK Query, React Hook Form, Yup, Recharts and Day.js. See project files and npm lockfile for dependency details.

## Windows quick start
Open StockFlow.slnx in Visual Studio with .NET 10 support or open the repository in VS Code. The API reads only StockFlow.API/appsettings.json from its working directory. Restart after editing. For a fresh checkout, copy appsettings.example.json to appsettings.json in StockFlow.API and paste the output of `node -e "console.log(require('crypto').randomBytes(64).toString('base64'))"` into JwtKey. Set DemoPassword for local writable accounts. Keep this file private. Run the following in PowerShell from the project root. The first line uses the workspace SDK if present. A fresh checkout needs a .NET 10 SDK and Node 24.

```powershell
if (Test-Path .sdk/dotnet.exe) { $env:DOTNET_ROOT="$PWD\.sdk"; $env:Path="$PWD\.sdk;$env:Path" }
dotnet run --project StockFlow.API
```

In another terminal run `cd web`, `npm.cmd ci` and `npm.cmd run dev`. Open [StockFlow](http://localhost:5173), [API health](http://localhost:5077/health) and [Swagger](http://localhost:5077/swagger). Vite proxies API requests. SQLite uses EnsureCreated for a quick development database. The password is applied when accounts are first created. See [demo guide](docs/DEMO-GUIDE.md).

For SQL Server set Local to false in appsettings.json, set ConnectionStrings.Stock to your development connection and Migrate to true. See [deployment](docs/DEPLOYMENT.md).

## Docker
Stop native servers sharing ports. Copy .env.example to .env and set SA_PASSWORD for the SQL container. Compose mounts the API JSON read-only. In appsettings.json set Local to false, Migrate to true, Urls to http://0.0.0.0:8080, Origin to http://localhost:8080 and ConnectionStrings.Stock to `Server=sql;Database=StockFlow;User Id=sa;Password=<same SQL password>;TrustServerCertificate=True`. Restore the local values before switching back. Run `docker compose up --build`. Open http://localhost:8080 and allow time for SQL Server to start. SQL data persists in the stock volume. This development configuration requires acceptance of the SQL Server developer license.

## Verification
Run `dotnet test -c Release`. From web run `npm test`, `npx eslint src`, and `npm run build`. Persistence tests use SQLite by default. Set TEST_SQL to a disposable SQL Server instance connection with database creation rights to run migrations against uniquely named test databases. Tests drop only their generated databases.

With both servers running and DemoPassword exported, run `node smoke.mjs` from the root and `node browser.mjs` inside web with Edge installed. Both add development records. Browser checks update the screenshots.

## Screenshots
![Desktop dashboard](docs/dashboard.png)
<img src="docs/mobile.png" width="290" alt="Product table on mobile">

## Security and next steps
Keep .env and appsettings.json private. Use HTTPS and a dedicated isolated demo database. Never expose Development or share its password publicly. Review [API examples](docs/API.md), [architecture](docs/ARCHITECTURE.md), [database](docs/DATABASE.md), [interview questions](docs/INTERVIEW-GUIDE.md), [roadmap](docs/DEVELOPMENT-ROADMAP.md) and [portfolio copy](docs/PORTFOLIO.md). Next improvements include larger catalogs, stricter reporting and production account onboarding.

## License
No distribution license has been selected. All rights reserved pending the owner's choice.
