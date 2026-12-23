# StockFlow progress

## Verified locally
- .NET 10 solution built. Four xUnit domain tests and two SQLite relational tests passed. EF generated the initial SQL Server migration and an idempotent script. Development Swagger JSON returned HTTP 200.
- React TypeScript production build, ESLint and five Vitest checks passed. Vite reports an initial chunk over 500 kB.
- API smoke checked anonymous denial, staff denial, admin login, pagination, product create, duplicate, edit and deactivation, purchase transitions, duplicate receipt, sales confirmation, oversell rejection, duplicate confirmation, cancellation and dashboard response.
- Headless Edge exercised viewer entry, hidden create action, reload at 390 px, manager login, purchase draft through receipt and sales draft through cancellation. Screenshots are real local captures. Tests add data after the initial seed.
- Refresh token rotation, rejection of the previous cookie and logout revocation passed through HTTP. The frontend, Swagger UI and health endpoint returned 200.
- Docker Compose configuration parsed. No container deployment or remote CI run has been verified.

## Exact next step
When mcr.microsoft.com is reachable, run `docker pull mcr.microsoft.com/mssql/server:2022-latest`. Three attempts ended with registry EOF and the host connection reset. No image was cached. Stop local servers using port 5077, configure .env per README, run `docker compose up --build`, inspect SQL migration history and repeat smoke.mjs with DemoPassword exported. Run the TEST_SQL integration suite on an isolated SQL Server instance. Resolve any provider-specific issues before claiming SQL Server support is verified.

## Remaining work
- Validate Docker images, GitHub Actions, SQL Server rollback and hosted HTTPS. No remote repository, video, developer biography, license grant or hosting URL was supplied.
- Complete private production onboarding, profile editing, dedicated authentication error screens, per-client abuse controls, logout failure handling and refresh replay/family tests. The bell currently links to low stock. Role descriptions are static. Demo access must use isolated data.
- Improve the shared record UI with paged lookups beyond 200 options, field-specific server errors, broader form tests and separately maintained feature modules. The user list is unpaged. Full details come from list projections. Review print layouts, especially invoices and long reports. Filtered CSV is more complete than current-page printing.
- Expand reports into dedicated detailed exports. Some summary sections show recent or top records only. Date filters affect orders, category filters select whole matching orders, inventory is current and movements are recent across categories. Test multi-line category attribution, historical dates and larger datasets. Move orchestration and projections out of controllers where appropriate.
- Add richer audit descriptions and coverage, OpenAPI examples and response schemas, a dedicated permissions editor if required, full product detail metadata, true cross-module search and notification menus. Test tablet widths, user changes, adjustments, token expiry, print and CSV flows. Further optimize bundle size.
