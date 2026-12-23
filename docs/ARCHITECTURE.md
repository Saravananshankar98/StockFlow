# Architecture
```mermaid
flowchart LR
 Browser[React and RTK Query] -->|JSON over HTTP| API[ASP.NET Core controllers]
 API --> Application[DTOs and workflows]
 API --> Infrastructure[EF Core and Identity]
 Infrastructure --> Application
 Application --> Domain[Orders and stock rules]
 Infrastructure --> DB[(SQL Server or local SQLite)]
```

The two order types share lines, totals and inventory effects. Order.Transition checks the current state and returns the direction of stock flow. Workflow.Apply converts each line to a signed quantity. Product.Change validates the result before changing the balance. Catalog.Commit persists changes and adds an audit entry within one transaction. The request scope discards unsaved tracked changes on failure.

Controllers currently coordinate some business checks and persistence directly. Extract draft validation and reporting into application services as those features grow. A single Records component supplies the shared CRUD behavior. The browser caches server state through RTK Query, invalidates reads after writes and keeps access tokens in memory.

## Measuring performance
Capture a cold page load and a repeat navigation in browser Network tools. Compare transferred bytes, query counts and time to usable rows. Type a SKU rapidly and check that the 300 ms debounce merges requests. Inspect SQL execution plans for stock history by product and order status plus date. Compare elapsed time and logical reads on identical data before adding indexes. Projected pages limit transferred rows. Offset pagination can become expensive at high offsets. The dashboard materializes orders in the selected range and is a candidate for SQL aggregation. Check Vite chunk output before changing lazy imports.
