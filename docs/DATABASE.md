# Database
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

Identity owns users, roles and membership. Sessions store only digests of random refresh tokens. Audit and movement actors are snapshots to preserve the identity shown at the time of an event. Audit references are polymorphic text values. Domain records have timestamps and an application-managed GUID concurrency token.

The shared Order and Line tables replace four parallel purchase and sales tables. The API assigns a supplier for purchases or a customer for sales. Add a database check for exclusive ownership before permitting direct imports. Line prices are historical snapshots. Tax and discount are absolute INR values. Totals are derived. Unique indexes enforce SKU, supplier code, customer code and product per order. Category and supplier references avoid repeated master data. Product.Stock deliberately duplicates the ledger balance for fast reads. Reconcile it by summing signed movements grouped by product.

SQL Server migration files are in StockFlow.API/Migrations. Regenerate with dotnet ef migrations add NAME --project StockFlow.API with Environment set to Development and Local set to false in appsettings.json. Review the idempotent script before applying it. SQLite is a separate disposable provider and does not exercise SQL Server migrations.
