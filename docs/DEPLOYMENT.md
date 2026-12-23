# Deployment runbook

## Windows SQL Server
In StockFlow.API/appsettings.json set Environment to Development, Local to false and Migrate to true. Configure ConnectionStrings.Stock for your SQL Server instance. The example uses integrated authentication on localhost. Run the API from the README. Verify /health, migration history and seed counts. Upgrade existing installations from a tested backup.

## Hosted demo
1. Use an isolated SQL Server or Azure SQL database. Confirm hosting cost before provisioning. Restrict network access, enable encrypted connections, backups and least privilege.
2. Build the API from the repository root with `docker build -f StockFlow.API/Dockerfile -t stockflow-api .`. Run on a Docker host or Azure App Service with port 8080, HTTPS termination and a trusted proxy configuration. Ensure ASP.NET receives the original HTTPS scheme.
3. Mount a separate read-only appsettings.json at /app/appsettings.json. Published output deliberately excludes local settings. Set Environment to Production, Local to false, ConnectionStrings.Stock, JwtKey, Urls, Origin and PublicDemo to true for the isolated viewer demo. Generate JwtKey using `node -e "console.log(require('crypto').randomBytes(64).toString('base64'))"`. Restrict file access to the runtime identity. Never set DemoPassword or Local on public infrastructure.
4. Run a single instance with Migrate=true for initial demo setup, then disable Migrate. For subsequent upgrades review `dotnet ef migrations script --idempotent --project StockFlow.API` in development and apply through a privileged deployment job. Remove schema privileges from the runtime account. A private writable production rollout still needs a secure first-admin provisioning process.
5. For Vercel choose web as root, Vite build and dist output. Set VITE_API to the HTTPS API origin plus /api/v1/. Use same-site subdomains with a matching exact Origin including scheme and port, or proxy through the frontend origin. Strict refresh cookies will fail across unrelated sites. Optional VITE_GITHUB, VITE_VIDEO and VITE_DEVELOPER control landing content.
6. Check health, viewer access, refresh after reload and denial of writes. Route Serilog console output to restricted logs, redact request data at the proxy and limit retention. Monitor 401, 409, 429 and 5xx rates. Back up signing configuration, persist data protection keys where applicable and rehearse rollback.

Compose is development only. No hosted deployment has been verified.

## Optional owner access on the hosted demo

Keep STOCKFLOW_PublicDemo=true. On an initialized demo database with the Admin role, set STOCKFLOW_EnableAdminLogin=true and STOCKFLOW_InitialAdminPassword to a unique password of 16 or more characters including upper and lower case, a digit and a symbol. Store this secret in Render only. Redeploy and sign in as admin@stockflow.demo, then remove STOCKFLOW_InitialAdminPassword and redeploy. The existing account and password are preserved. This setting cannot reset a password. Set STOCKFLOW_EnableAdminLogin=false to block admin access after redeployment.

Only the designated admin and read-only viewers have access in this mode. They share the same database. Use synthetic records only. Never store private business or customer information in the public demo.
