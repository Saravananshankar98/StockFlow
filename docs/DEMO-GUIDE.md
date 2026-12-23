# Recruiter demo

Use **Try Live Demo** for read-only exploration. The hosted option requires PublicDemo=true and an isolated sample database. No public deployment is claimed.

## Local accounts
In StockFlow.API/appsettings.json set DemoPassword to the password supplied in the original project brief before creating the development database. The populated JSON is excluded from Git. New local accounts share that initial value.

| Account | Capabilities |
|---|---|
| admin@stockflow.demo | Full administration and operations |
| manager@stockflow.demo | Catalog, inventory, reports and order processing |
| staff@stockflow.demo | Read operational data and create drafts |

## Two-minute recruiter walkthrough

**0–20 seconds.** “StockFlow helps a distributor answer a practical question. How much can we sell today? Here is the read-only dashboard. I can compare completed sales with received purchases and find products below the reorder level.”

**20–40 seconds.** “I’ll switch to a development manager account. Staff can prepare drafts, while managers handle approvals. I’ll use a new product with one unit in stock.” Prepare the product in advance for a timed demo. Use a unique SKU and remember its supplier.

**40–75 seconds.** “I’ll create a purchase order for five units. Submitting and approving it leaves the balance at one. Receiving it raises the balance to six.” Open Inventory, search by SKU and show movement history.

**75–105 seconds.** “I’ll confirm a sale for four. The balance is now two. A second order for three fails because there are only two available. Cancelling the original confirmed sale restores its four units.”

**105–120 seconds.** “The API documents these operations in Swagger. The backend separates domain rules from database persistence. I verified the workflow locally with browser and API checks.” For a live timed presentation keep drafts and Swagger open in advance.

## Three-minute technical walkthrough

- **0–25 s** — Sign in locally. Explain the short-lived access token, the HttpOnly refresh cookie and the difference between hiding an action and enforcing a role on the API. Show the staff adjustment rejection in smoke.mjs.
- **25–50 s** — Inspect dashboard/summary in Network. Explain INR valuation as current stock times cost. Show a SKU search and its paged response.
- **50–75 s** — In Products create a speaker with an unused SKU, category, supplier, INR 800 cost, INR 1200 price, one opening unit and reorder level two. Open the movement ledger.
- **75–110 s** — Create a purchase draft for five units with the matching supplier. Submit and approve. Inspect the unchanged balance. Receive and show six units. Explain how the state transition prevents another receipt.
- **110–145 s** — Create and confirm a sale for four units. Show two remaining. Try confirming a draft for three and inspect the 400 response. Cancel the first confirmed sale and show the compensating entry.
- **145–180 s** — Open Swagger and locate the order POST routes. Trace Catalog.Transition through Workflow.Apply and Product.Change. Show the stale writer integration test. Explain that SQLite passed locally and SQL Server still requires a separate run.

Use a new SKU on repeat demonstrations. The sample data persists between starts.
