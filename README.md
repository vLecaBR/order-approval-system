# Order Processing and Approval System

An ASP.NET Core API that manages customers, orders and pricing, and a Node-RED flow that decides whether an order is approved. The API asks Node-RED to evaluate an order, Node-RED reads the order back from the API and applies the approval rules, and the API stores the decision.

```mermaid
sequenceDiagram
    participant C as Client
    participant A as API (.NET)
    participant N as Node-RED

    C->>A: POST /api/orders/{id}/process
    A->>N: POST /evaluate-order { orderId }
    N->>A: GET /api/orders/{id}
    A-->>N: order with total amount
    N-->>A: { orderId, decision, reason }
    A-->>C: order with the new status
```

## Requirements

- .NET SDK 10 (pinned in `global.json`)
- Node.js 22.9 or newer and Node-RED 5.x, only for the local option
- Docker with Compose, only for the Docker option

## Running

### Docker Compose

```powershell
docker compose up --build
```

The API listens on http://localhost:5080 and Node-RED on http://localhost:1880. The flow is loaded automatically and the two services reach each other by service name. Stop everything with `docker compose down`.

### Locally

Start the API:

```powershell
dotnet run --project src/OrderApproval.Api --launch-profile http
```

Start Node-RED (`npm install -g node-red` if needed), pointing it at the API:

```powershell
$env:API_BASE_URL = "http://localhost:5080"
$env:APPROVAL_THRESHOLD = "5000"
node-red
```

Open http://localhost:1880, choose Import from the menu, select `node-red/order-evaluation-flow.json` and press Deploy. Both variables are optional and default to the values above.

The API runs on plain HTTP at port 5080 on purpose. The .NET development certificate is self-signed, and Node-RED would reject it unless a TLS node were configured. In development the interactive API documentation is at http://localhost:5080/scalar.

## Endpoints

API (`http://localhost:5080`):

| Method | Route | Description |
|---|---|---|
| POST | `/api/orders` | Create an order for an existing customer (`customerId`) or a new one (`customer`). |
| GET | `/api/orders` | List orders. |
| GET | `/api/orders/{id}` | Get an order with items, subtotal, discount and total. |
| POST | `/api/orders/{id}/process` | Ask Node-RED for a decision and store it. |
| GET | `/api/customers` | List customers. Two are seeded: John Doe (Regular, id 1) and Maria Silva (Preferred, id 2). |
| GET | `/health` | Health check. |

Node-RED (`http://localhost:1880`):

| Method | Route | Description |
|---|---|---|
| POST | `/evaluate-order` | Body `{ "orderId": 1 }`. Returns `{ orderId, decision, reason }`, where decision is `Approved`, `RequiresApproval` or `Rejected`. |

The requests used for the demo are in `src/OrderApproval.Api/OrderApproval.Api.http`.

## Example

Create an order for the Preferred customer:

```http
POST http://localhost:5080/api/orders
Content-Type: application/json

{
  "customerId": 2,
  "items": [
    { "productName": "Industrial Sensor", "quantity": 3, "unitPrice": 1800.00 }
  ]
}
```

Process it with `POST /api/orders/1/process`. The 10% discount brings the total to 4,860, under the 5,000 threshold:

```json
{
  "id": 1,
  "status": "Approved",
  "createdAt": "2026-12-08T01:16:18.034Z",
  "customer": { "id": 2, "name": "Maria Silva", "customerType": "Preferred" },
  "items": [
    { "id": 1, "productName": "Industrial Sensor", "quantity": 3, "unitPrice": 1800.00, "lineTotal": 5400.00 }
  ],
  "pricingStrategy": "PreferredCustomerPricing",
  "subtotal": 5400.00,
  "discount": 540.00,
  "totalAmount": 4860.00,
  "decisionReason": "Amount within auto-approval limit",
  "processedAt": "2026-12-08T01:16:18.600Z"
}
```

The same cart for a Regular customer totals 5,400 and comes back as `RequiresApproval`.

If Node-RED is down, times out or sends an invalid answer, the API responds with 503, 504 or 502 and the order stays `Pending`, so the call can be repeated.

## Tests

```powershell
dotnet test
```

`tests/OrderApproval.UnitTests` covers pricing, the order state machine, validation and the services with a fake evaluation client. `tests/OrderApproval.IntegrationTests` exercises the endpoints through `WebApplicationFactory` with the same fake in place of Node-RED.

## Design decisions

- Approval rules live only in Node-RED. The API provides the data and the flow applies the policy, so there is a single place to change the threshold or add a rule.
- Pricing uses an abstract `PricingStrategy` and the total is never submitted. A new customer type is a new subclass chosen by a factory, and clients send items only, so the amount Node-RED sees always comes from the pricing classes.
- A failed evaluation never changes the status. The API maps failures to 502, 503 and 504, and an order only leaves `Pending` after a valid decision, so there is no approval by default.
- No automatic retry. The call is synchronous and the order stays `Pending`, so the caller can retry safely, while an internal retry would add latency and hide the failure.
- Only `Pending` orders can be processed, one request at a time per order. Other statuses return 409, and a second concurrent request also gets 409 instead of reaching Node-RED. The lock is in memory, so it holds for a single instance.
- Expected errors use a `Result` type. They are part of the service contract and visible in its signatures, and a global handler covers what is actually unexpected.
- An unknown `customerId` returns 422. The JSON is valid, but it refers to something that does not exist.
- Storage is in memory behind repository interfaces. It keeps the setup minimal, and a database would be a new repository implementation.
