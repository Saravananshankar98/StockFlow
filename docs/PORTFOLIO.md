# Portfolio copy

## LinkedIn announcement
I built StockFlow to explore a common inventory problem. What happens when an order is approved but the goods have yet to arrive?

In StockFlow, approval leaves the balance untouched. Receipt increases it. A confirmed sale deducts units, and cancelling it creates a traceable reversal. I tested these flows through a React interface and an ASP.NET Core API. I also tested competing writes against a local SQLite database.

The project includes an EF Core SQL Server migration. Running that migration on SQL Server is still on my verification list.

## LinkedIn project description
StockFlow is a personal full-stack inventory project built with React 19, TypeScript and ASP.NET Core 10. It combines role-based access, order processing, stock movements and database-backed analytics. Local verification includes xUnit, Vitest, HTTP workflow checks and a headless Edge walkthrough.

## Resume bullets
- Built an inventory dashboard and paginated product screens using React, TypeScript, MUI and RTK Query.
- Implemented purchase receipts, sales deductions and compensating stock movements with EF Core transactions and optimistic concurrency checks.
- Tested duplicate SKU handling, stale writes, stock availability and role restrictions using relational tests and API checks.

## 60-second pitch
StockFlow is a portfolio project for distributors who need a reliable answer to how much stock is available. I built the frontend in React and TypeScript and the API in ASP.NET Core. A purchase order moves through approval before receipt changes inventory. A sales confirmation checks availability and records the deduction. If the customer cancels, a separate movement restores the balance. I used EF Core concurrency checks to protect against two people updating the same stock at once. My tests cover duplicate receipts, insufficient quantities and a stale database writer. I also exercised both order flows in Edge. The local demonstration uses SQLite. I generated a SQL Server migration and prepared Docker configuration for the next verification step.

## GitHub description
React 19 and ASP.NET Core 10 inventory portfolio with role-based order workflows, a stock ledger, database-backed reporting and relational tests.

## Architecture explanation
React sends authenticated requests through RTK Query. Controllers authorize each action, load the relevant records and invoke C# order and stock rules. EF Core writes the movement, balance and order state within a transaction alongside an audit event. The [walkthroughs](DEMO-GUIDE.md) show where to demonstrate each step.
