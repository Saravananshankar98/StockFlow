# StockFlow interview practice

## 1. Why use decimal for prices?

Decimal represents base-ten monetary values without binary rounding artifacts.

**StockFlow example** — Order.Total adds tax after multiplying quantity by price.

[Source file](../StockFlow.Domain/Model.cs) · **Follow-up** — Where should rounding occur?

## 2. What does encapsulation protect?

A private setter limits mutations to code that enforces invariants.

**StockFlow example** — Stock changes through Product.Change.

[Source file](../StockFlow.Domain/Model.cs) · **Follow-up** — How does EF restore a private setter?

## 3. Why use checked arithmetic?

Integer overflow must fail before an invalid balance is stored.

**StockFlow example** — Adding to Stock uses checked addition.

[Source file](../StockFlow.Domain/Model.cs) · **Follow-up** — When would you choose long?

## 4. What is pattern matching doing here?

A tuple switch checks several conditions together.

**StockFlow example** — A purchase must be Approved before receive succeeds.

[Source file](../StockFlow.Domain/Model.cs) · **Follow-up** — How would partial receipts fit?

## 5. Why use a domain exception?

A recognizable rule violation can become a safe client error.

**StockFlow example** — Insufficient stock throws Rule.

[Source file](../StockFlow.Domain/Model.cs) · **Follow-up** — Which exceptions should stay private?

## 6. How is inheritance used?

A small base type shares state and behavior among related records.

**StockFlow example** — Supplier and Customer inherit contact fields.

[Source file](../StockFlow.Domain/Model.cs) · **Follow-up** — When would composition be simpler?

## 7. What is a computed property?

It derives a value from current inputs on access.

**StockFlow example** — Total sums historical line prices and quantities.

[Source file](../StockFlow.Domain/Model.cs) · **Follow-up** — Can EF translate this expression?

## 8. Why use records for DTOs?

Positional records describe input fields concisely and provide value equality.

**StockFlow example** — Draft carries partner and item input.

[Source file](../StockFlow.Application/Contracts.cs) · **Follow-up** — Does a record freeze its array?

## 9. What is a nullable price for?

Absence and a deliberate zero price have different meanings.

**StockFlow example** — A missing item price uses the product default.

[Source file](../StockFlow.Application/Contracts.cs) · **Follow-up** — Who should approve a free item?

## 10. How is validation separated?

Field checks can run independently of database reads.

**StockFlow example** — ProductValidator checks price precision and required fields.

[Source file](../StockFlow.Application/Contracts.cs) · **Follow-up** — Where does uniqueness belong?

## 11. Why pass a dictionary to the workflow?

A keyed lookup avoids repeatedly scanning the same product collection.

**StockFlow example** — Apply locates products by line product ID.

[Source file](../StockFlow.Application/Contracts.cs) · **Follow-up** — What if a key is missing?

## 12. Why materialize movement generation?

Deferred enumeration could cause side effects twice.

**StockFlow example** — Apply creates the list before returning it.

[Source file](../StockFlow.Application/Contracts.cs) · **Follow-up** — How could you make this pure?

## 13. How does dependency injection help?

The host supplies configured dependencies and owns their lifetimes.

**StockFlow example** — AddDbContext provides a scoped Database.

[Source file](../StockFlow.API/Program.cs) · **Follow-up** — Why avoid a singleton context?

## 14. Why does middleware order matter?

Components can only use state established earlier in the pipeline.

**StockFlow example** — Authentication populates claims before authorization.

[Source file](../StockFlow.API/Program.cs) · **Follow-up** — Where does CORS run?

## 15. What is JWT validation?

The API checks signature, issuer, audience and lifetime before accepting claims.

**StockFlow example** — TokenValidationParameters restricts the audience to StockFlow.

[Source file](../StockFlow.API/Program.cs) · **Follow-up** — How would keys be rotated?

## 16. How are role changes enforced promptly?

A server-side version check can invalidate otherwise current tokens.

**StockFlow example** — OnTokenValidated compares the Identity stamp.

[Source file](../StockFlow.API/Program.cs) · **Follow-up** — What database cost does this add?

## 17. How do clients distinguish failures?

HTTP status codes and Problem Details convey expected errors without stack traces.

**StockFlow example** — A concurrency conflict produces 409.

[Source file](../StockFlow.API/Program.cs) · **Follow-up** — What would you log internally?

## 18. What does the health route verify?

Readiness can include a dependency connectivity probe.

**StockFlow example** — CanConnectAsync checks the database.

[Source file](../StockFlow.API/Program.cs) · **Follow-up** — Does it prove migrations are current?

## 19. How does rate limiting work?

A fixed window caps requests during a defined interval.

**StockFlow example** — The auth policy allows sixty requests per minute across callers.

[Source file](../StockFlow.API/Program.cs) · **Follow-up** — How would you partition limits?

## 20. How are passwords checked?

Identity verifies the supplied password against its stored hash.

**StockFlow example** — CheckPasswordSignInAsync also tracks failed attempts.

[Source file](../StockFlow.API/Auth.cs) · **Follow-up** — How do lockout rules affect availability?

## 21. Why rotate refresh tokens?

Each successful exchange invalidates the previous credential.

**StockFlow example** — A session is removed and a new digest stored in one save.

[Source file](../StockFlow.API/Auth.cs) · **Follow-up** — How do concurrent refreshes interact?

## 22. Why use HttpOnly cookies?

Browser JavaScript cannot directly read an HttpOnly credential.

**StockFlow example** — The refresh cookie is scoped to auth paths.

[Source file](../StockFlow.API/Auth.cs) · **Follow-up** — What can XSS still do?

## 23. How does the API reduce CSRF exposure?

A custom request header requires cross-origin browser preflight and strict cookies restrict cross-site sending.

**StockFlow example** — Authenticate checks X-StockFlow.

[Source file](../StockFlow.API/Auth.cs) · **Follow-up** — Why restrict allowed origins?

## 24. How is authentication different from authorization?

Identity establishes who is calling and permissions decide what that identity may do.

**StockFlow example** — A signed-in viewer can read the dashboard.

[Source file](../StockFlow.API/Auth.cs) · **Follow-up** — Where are write roles checked?

## 25. How is pagination performed?

Filter before counting and order before skipping and taking rows.

**StockFlow example** — List caps page size at 200.

[Source file](../StockFlow.API/Catalog.cs) · **Follow-up** — When is keyset pagination preferable?

## 26. How does projection protect API boundaries?

Selecting specific fields keeps persistence details out of responses.

**StockFlow example** — Product pages return named fields and a version.

[Source file](../StockFlow.API/Catalog.cs) · **Follow-up** — How would typed response contracts help?

## 27. Why use async database calls?

They release the request thread during I/O.

**StockFlow example** — List awaits CountAsync and ToListAsync.

[Source file](../StockFlow.API/Catalog.cs) · **Follow-up** — Can one context run both concurrently?

## 28. What does CancellationToken provide?

A client disconnect can signal downstream work to stop.

**StockFlow example** — Commit passes the token to SaveChangesAsync.

[Source file](../StockFlow.API/Catalog.cs) · **Follow-up** — What happens after commit?

## 29. What is an atomic transaction?

All participating changes succeed or are discarded together.

**StockFlow example** — Commit saves domain changes and audit within the same transaction.

[Source file](../StockFlow.API/Catalog.cs) · **Follow-up** — Why are there two saves?

## 30. How does the API avoid duplicate receipts?

A state rule rejects sequential replay and concurrency checking handles racing writers.

**StockFlow example** — Receive can only run from Approved.

[Source file](../StockFlow.API/Catalog.cs) · **Follow-up** — How would idempotency keys help?

## 31. Why deactivate products?

Historical transactions should retain valid product references.

**StockFlow example** — DELETE sets Active false.

[Source file](../StockFlow.API/Catalog.cs) · **Follow-up** — Should inactive SKUs be reusable?

## 32. How do you avoid N plus one reads?

Load all related products required by the request in one query.

**StockFlow example** — DraftOrder uses Contains on selected IDs.

[Source file](../StockFlow.API/Catalog.cs) · **Follow-up** — How large can that list grow?

## 33. How does optimistic concurrency work?

EF compares the original token during an update and reports a conflict if no row matches.

**StockFlow example** — Modified records receive new GUID versions.

[Source file](../StockFlow.Infrastructure/Database.cs) · **Follow-up** — How would SQL rowversion differ?

## 34. Why enforce unique indexes?

Two valid requests can race past application checks.

**StockFlow example** — The product SKU index arbitrates concurrent inserts.

[Source file](../StockFlow.Infrastructure/Database.cs) · **Follow-up** — How does collation affect duplicate detection?

## 35. How are relationships enforced?

Foreign keys ensure referenced records exist.

**StockFlow example** — A line points to a product with restricted deletion.

[Source file](../StockFlow.Infrastructure/Database.cs) · **Follow-up** — What happens when an order is removed?

## 36. Why a composite index?

Column order can support a common filter and ordered scan.

**StockFlow example** — Movement history indexes ProductId and CreatedAt.

[Source file](../StockFlow.Infrastructure/Database.cs) · **Follow-up** — How would you inspect its execution plan?

## 37. When does LINQ run in memory?

Materialization switches subsequent operations to objects.

**StockFlow example** — Summary groups fetched orders by month.

[Source file](../StockFlow.API/Insights.cs) · **Follow-up** — Which grouping could move to SQL?

## 38. Why use AsNoTracking?

Read-only requests generally need no change snapshots.

**StockFlow example** — Summary loads orders without tracking.

[Source file](../StockFlow.API/Insights.cs) · **Follow-up** — How does this affect identity resolution?

## 39. Why use RTK Query?

It centralizes request state, caching and refetch rules.

**StockFlow example** — A successful write invalidates Data subscriptions.

[Source file](../web/src/services/api.ts) · **Follow-up** — How would per-record tags reduce traffic?

## 40. How are simultaneous refreshes handled?

A shared pending promise coordinates requests in one browser context.

**StockFlow example** — Expired requests await the same refresh and then retry.

[Source file](../web/src/services/api.ts) · **Follow-up** — What about multiple tabs?

## 41. How does strict TypeScript help?

Union types require handling different data shapes before use.

**StockFlow example** — A record cell may contain a scalar or line array.

[Source file](../web/src/services/api.ts) · **Follow-up** — How could per-feature interfaces help?

## 42. What is lazy loading?

Dynamic imports defer downloading modules until needed.

**StockFlow example** — The dashboard is loaded through React.lazy.

[Source file](../web/src/main.tsx) · **Follow-up** — How do you handle a failed import?

## 43. Why use an error boundary?

An unexpected render failure can be replaced by recovery guidance.

**StockFlow example** — Boundary catches render exceptions.

[Source file](../web/src/main.tsx) · **Follow-up** — Does it cover asynchronous event errors?

## 44. What is a frontend permission guard?

It removes irrelevant navigation or actions for a role.

**StockFlow example** — Staff cannot open the reports screen.

[Source file](../web/src/main.tsx) · **Follow-up** — What if a client calls the API directly?

## 45. Why debounce search?

A short delay reduces requests while a person types.

**StockFlow example** — The effect clears its previous timeout.

[Source file](../web/src/features/Records.tsx) · **Follow-up** — How do you avoid stale results?

## 46. How are order lines updated?

An immutable array replacement lets React detect changes.

**StockFlow example** — The editor maps the selected line to a new object.

[Source file](../web/src/features/Records.tsx) · **Follow-up** — Why prefer stable row IDs?

## 47. What makes a unit test independent?

It exercises deterministic rules without infrastructure.

**StockFlow example** — ReceiveExactlyOnce uses an in-memory product dictionary.

[Source file](../StockFlow.UnitTests/WorkflowTests.cs) · **Follow-up** — Which race can this miss?

## 48. What does the relational test demonstrate?

Separate contexts can reproduce a stale writer and verify rollback.

**StockFlow example** — The second save must leave only the first movement.

[Source file](../StockFlow.IntegrationTests/PersistenceTests.cs) · **Follow-up** — Why repeat on SQL Server?

## 49. Why use a multi-stage build?

The runtime image only needs published outputs and the runtime.

**StockFlow example** — The SDK stage publishes StockFlow.API.

[Source file](../StockFlow.API/Dockerfile) · **Follow-up** — How should secrets reach the container?

## 50. Why use a database health check?

A running container can still be initializing.

**StockFlow example** — The API depends on a successful SQL query.

[Source file](../docker-compose.yml) · **Follow-up** — How should transient outages be handled?

## 51. What belongs in continuous integration?

Automate repeatable build and behavior checks before merging.

**StockFlow example** — The workflow includes a SQL Server test job step.

[Source file](../.github/workflows/ci.yml) · **Follow-up** — What would gate deployment?
