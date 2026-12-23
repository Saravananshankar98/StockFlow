# API guide

Prefix all paths with /api/v1. Development Swagger is served at /swagger. Send JSON and X-StockFlow: 1 to auth POST routes. Use a cookie jar for refresh and logout. The server accepts an Authorization header with Bearer followed by the access token.

| Method | Path | Purpose |
|---|---|---|
| POST | auth/login, auth/demo, auth/refresh, auth/logout | Session lifecycle |
| GET | auth/me | Current profile |
| GET | dashboard/summary, dashboard/charts | Snapshot and period analytics |
| GET, POST | products, categories, customers, suppliers | List or create |
| PUT, DELETE | products/{id}, categories/{id}, customers/{id}, suppliers/{id} | Replace with version or deactivate |
| GET, POST, PUT | purchase-orders, sales-orders | List, create, update draft by ID |
| POST | purchase-orders/{id}/{step} | submit, approve, receive or cancel |
| POST | sales-orders/{id}/{step} | confirm, complete or cancel |
| GET | inventory, inventory/transactions | Balances and ledger |
| POST | inventory/adjustments | Signed change and reason |
| GET | reports/sales, reports/purchases, reports/inventory | Order or product pages |
| GET | users, roles, audit-logs | Administration |
| POST, PUT | users, users/{id} | Create or change role, display name and activation |

Example product body
```json
{"name":"USB dock","sku":"DOCK-42","categoryId":1,"supplierId":1,"cost":800,"price":1200,"unit":"pcs","stock":4,"reorder":2,"active":true}
```
Example draft and illustrative response
```json
{"partnerId":1,"tax":18,"discount":10,"items":[{"productId":1,"quantity":2,"price":100}]}
```
```json
{"id":85,"version":"0994d357-f9e3-4832-b9e8-47228308d600"}
```
Use actual IDs returned by your database. For purchases choose products belonging to the selected supplier. POST transitions with an empty body. An invalid transition returns 400. Conflicting writes return 409. Authentication and role failures return 401 and 403. Business exceptions use Problem Details.

GET products?q=USB&page=1&size=20&sort=stock supports category, supplier and status. Pages contain items, total, page and size. Maximum size is 200. For movement history use product. For orders use partner. Dates use inclusive from and exclusive to. Dashboard sales count completed orders by order creation date. Current inventory and recent movement snapshots are independent of the reporting period.
