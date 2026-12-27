# Hydra backend tests

Run from the backend repository root with the .NET 10 SDK. Only integration tests require local PostgreSQL server tools.

```powershell
dotnet test Hydra.slnx
dotnet test tests/Hydra.UnitTests --filter "FullyQualifiedName~ShoppingCartItemHandlerTests"
dotnet test tests/Hydra.UnitTests --collect:"XPlat Code Coverage"
```

Coverlet writes a Cobertura XML file under the project's TestResults directory.

## Choosing a project

| What are you checking? | Project guide |
|---|---|
| An isolated rule or handler | [Hydra.UnitTests](Hydra.UnitTests/README.md) |
| HTTP, database or service behavior across components | [Hydra.IntegrationTests](Hydra.IntegrationTests/README.md) |
| Dependencies between modules | [Hydra.ArchitectureTests](Hydra.ArchitectureTests/README.md) |
| Reusable setup shared by tests | [Hydra.TestSupport](Hydra.TestSupport/README.md) |

Microsoft.NET.Test.Sdk and xunit.runner.visualstudio provide test discovery and execution for the CLI and Test Explorer. Coverlet collects coverage on request.

- **Hydra.UnitTests** groups xUnit tests by module. Use Shouldly for assertions and NSubstitute for service dependencies. Keep database and network calls out of this suite.
- **Hydra.ArchitectureTests** checks project references, compiled Core dependencies, module discovery, handler conventions and EF configuration placement.
- **Hydra.IntegrationTests** exercises Hydra.Web through an in-process HTTP client and a real PostgreSQL server.
- **Hydra.TestSupport** holds reusable helpers. Use `TestUser.Create(userId)` for a fresh principal when testing a handler directly. These calls bypass HTTP authentication and authorization.

Name tests `Method_Scenario_ExpectedBehavior`. Add package versions in `Directory.Packages.props`.

## Running integration tests

Run `dotnet test tests/Hydra.IntegrationTests` or use Test Explorer. On Windows the fixture looks for PostgreSQL 18 under Program Files. For a custom installation, set `HYDRA_TEST_PG_BIN` to the directory containing initdb.exe and pg_ctl.exe before starting the test runner.

The fixture starts a temporary password-protected cluster on loopback and removes it after the collection. It does not use your existing database service. The fixture also checks PATH for initdb and pg_ctl.

The optional Windows wrapper runs the full solution and accepts a custom installation directory.

```powershell
.\tests\Test-LocalPostgres.ps1 -Bin 'C:\Program Files\PostgreSQL\18\bin'
```

## Writing API tests

Derive from `ApiTest(PostgresFixture postgres)` as in [SearchTests](Hydra.IntegrationTests/Common/SearchTests.cs). Each case gets a fresh host, in-memory cache and uniquely named database initialized with EF migrations. The databases are discarded with the server at the end of the run. Use `WithDatabaseAsync` for scoped database access and `Client` for HTTPS requests. Automatic redirects are disabled.

The Testing host skips recurring jobs and the Hangfire dashboard. The factory removes hosted workers. HTTP authorization remains active. Each host has its own NSubstitute replacement for IZarinpalClientService. Configure its responses explicitly before verifying a payment. Replace other external providers before exercising endpoints that send messages or contact other gateways.

Use one `WithServiceAsync<T>` call per simulated request so EF tracking state stays within that request. Check persisted changes in a fresh `WithDatabaseAsync` scope. Direct service calls exercise business rules only. Use `Client` to test routing and authorization middleware.

## Business regression tests

- [Discount validation](Hydra.UnitTests/Common/DiscountTests.cs) checks invalid amounts, date ranges, coupons and usage limits before writes.
- [Payments](Hydra.IntegrationTests/Order/PaymentTests.cs) covers sequential duplicate verification, rejected payments, payment purpose and receipt ownership.
- [Orders](Hydra.IntegrationTests/Order/OrderTests.cs) covers invalid quantities, cancellation rules and anonymous HTTP access.
- [Cart and inventory](Hydra.IntegrationTests/Order/CartAndInventoryTests.cs) checks quantity merging, wishlist and customer isolation, stock limits and transaction history.
