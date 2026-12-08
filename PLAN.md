# Work Plan

This document describes how the Order Processing and Approval System was planned and built: the phases, what each one delivers and the main decisions behind them. The README covers how to run the project.

## Goal

Build a small end-to-end solution where an ASP.NET Core API owns customers, orders and pricing, and a Node-RED flow owns the approval rules. The API calls Node-RED to evaluate an order, Node-RED calls the API back to read the order, decides, and the API stores the decision as the order status.

Two principles guided the plan:

1. Get the mandatory end-to-end flow working first, then add the extras.
2. Keep it small. One API project organized by folders, two test projects, no extra layers that the problem does not need.

## Phases

### Phase 1: Solution setup

Create the solution, the API project (controllers, not minimal APIs) and the test projects. Pin the SDK with `global.json` (.NET 10 LTS) and enable nullable reference types and warnings as errors for every project through `Directory.Build.props`.

Done when `dotnet build` and `dotnet test` run clean on an empty solution.

### Phase 2: Domain model and pricing

Model `Customer`, `Order` and `OrderItem` with the one-to-many relationships Customer to Orders and Order to OrderItems. The order total is always derived from its items and cannot be set from outside.

Pricing uses an abstract `PricingStrategy` with two subclasses, `RegularPricing` and `PreferredCustomerPricing`. The base class computes the subtotal; each subclass decides the discount. A factory picks the strategy from the customer type, so the service never branches on it.

Done when the pricing rules and the order invariants are covered by unit tests.

### Phase 3: Orders API

In-memory repositories behind interfaces, an `OrderService` with the business logic, and a thin `OrdersController`. Endpoints for creating an order (with an existing or a new customer) and reading it. Input validation returns `400` with field-level errors; a `customerId` that does not exist returns `422`. Every error response uses Problem Details. Two sample customers are seeded at startup, and the API exposes `GET /api/orders`, `GET /api/customers`, a `/health` check and, in development, OpenAPI with Scalar.

Done when an order can be created and read back with its customer type, items, subtotal, discount and total.

### Phase 4: Processing and the call to Node-RED

`POST /api/orders/{id}/process` sends the order id to Node-RED through a typed `HttpClient` and stores the returned decision. The order only changes status when Node-RED answers with a valid decision for that order. Otherwise the status stays `Pending` and the API returns a specific error: `503` when Node-RED is unreachable, `504` on timeout and `502` for an invalid answer. Only `Pending` orders can be processed, and two simultaneous requests for the same order cannot both reach Node-RED. A correlation id (`X-Correlation-Id`) is read or generated per request, added to the log scope and forwarded to Node-RED.

Done when the service tests show that a failed evaluation never changes the order status.

### Phase 5: Node-RED flow

A `POST /evaluate-order` endpoint that validates the input, calls `GET /api/orders/{id}` on the API, checks the order data and applies the approval rules in visible `switch` and `change` nodes. The flow is split into labeled groups (input, lookup, validation, decision, response, error handling) and handles a missing order and a failed API call with clear JSON errors. The API base URL and the approval threshold come from environment variables.

Done when the exported flow JSON is in the repository and the boundary values (0, 5000.00, 5000.01) return the expected decisions.

### Phase 6: Integration tests

Endpoint tests with `WebApplicationFactory`, replacing the Node-RED client with a fake. They cover the success path and the main error codes (`400`, `404`, `409`, `422`, `502`, `503`, `504`), and check that the order stays `Pending` when the evaluation fails.

### Phase 7: Docker Compose and CI

`docker compose up` starts the API and Node-RED with the flow already loaded and both services pointing at each other. The Dockerfile is a multi-stage build that runs as the non-root image user on port 8080, published on 5080. Node-RED loads the flow from the repository as its `flows.json`. A GitHub Actions workflow builds the solution and runs the tests on every push.

### Phase 8: End-to-end check

Run the demo scenarios against the running services and keep them in an `.http` file:

| Scenario | Expected |
|---|---|
| Regular customer, total 1,500 | Approved |
| Regular customer, total 7,200 | RequiresApproval |
| Preferred customer, subtotal 5,400 (total 4,860) | Approved |
| Same cart, Regular customer | RequiresApproval |
| Order without items | 400 |
| Process an order that does not exist | 404 |
| Process with Node-RED stopped | 503, status stays Pending |
| Evaluate a missing order directly in Node-RED | 404 |
| Process an order that was already approved | 409 |
| Create an order for a customer that does not exist | 422 |

### Phase 9: Documentation

A short README with how to run both components, the endpoints, a sample request and response, and a brief design decisions section.

## Main decisions

| Decision | Reason |
|---|---|
| Approval rules live only in Node-RED | The assessment asks to keep approval decisions in Node-RED and not duplicate them in .NET. The API provides data and the flow applies the policy. |
| Node-RED evaluates the total after discount | That is the amount the customer pays. It also shows the pricing design affecting the outcome: the same cart can be approved for a preferred customer and sent for manual approval for a regular one. |
| Missing order returns `404` from Node-RED, not `Rejected` | Rejected is a business decision about an order that exists. A missing order is an integration error. |
| Only `Pending` orders can be processed (`409` otherwise) | Protects decisions that were already made and keeps the endpoint safe to retry after a failure. |
| Distinct error codes for integration failures (`502`, `503`, `504`) | Tells the caller what went wrong and whether a retry makes sense. The status never changes on failure. |
| No automatic retry on the call to Node-RED | The call is synchronous and the order stays `Pending`, so the caller can retry safely. An internal retry would add latency and hide the failure. |
| In-memory storage behind repository interfaces | Requested to keep setup minimal. Moving to a database means a new repository implementation, not changes in the services. |
| Preferred discount (10%) and approval threshold (5000) come from configuration | Commercial and approval policies change more often than code. |
| Result type for expected errors, global handler for unexpected ones | Expected failures are part of the service contract and visible in its signature; exceptions stay for what is actually exceptional. |
| `422` for an unknown `customerId` | The request is well formed but refers to something that does not exist. |
| One API project plus test projects | The problem is small. More projects or patterns like CQRS would add structure without adding value. |

## Out of scope

Authentication, a user interface, a real database and the manual approval workflow itself. An order that requires approval stays in `RequiresApproval`.
