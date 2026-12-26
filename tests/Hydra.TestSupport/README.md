# Hydra.TestSupport

This is a shared helper library. It contains no runnable tests. Use it for reusable setup that multiple test suites can share without starting the web host.

| Put here | Keep elsewhere |
|---|---|
| Factories for principals and claims | HTTP authentication tests in Hydra.IntegrationTests |
| Deterministic builders used by multiple suites | A single test's seed records beside that test |
| Shared in-memory fakes with fresh state per call | PostgreSQL lifecycle and WebApplicationFactory in integration infrastructure |

[Authentication/TestUser.cs](Authentication/TestUser.cs) creates a fresh ClaimsPrincipal using Hydra's identity claim type.

```csharp
var buyer = TestUser.Create(42);
var otherCustomer = TestUser.Create(17);
```

These principals are for direct calls. They do not authenticate an HTTP request.

Keep assertions in the consuming test project. Avoid mutable static data, live credentials and production dependencies on this library. The current project references Hydra.Kernel and needs no test runner.

Build with `dotnet build tests/Hydra.TestSupport` from the backend root. Verify helper behavior through its consumers in [unit tests](../Hydra.UnitTests/README.md) and [integration tests](../Hydra.IntegrationTests/README.md).
