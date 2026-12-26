# Hydra.IntegrationTests

Use this project when a result depends on the application host, middleware, service registration, EF Core or PostgreSQL.

| Put here | Existing example |
|---|---|
| HTTP routing, authentication and authorization | [Anonymous access to customer endpoints](Order/OrderTests.cs) |
| Database query translation and filtering | [Search ranking](Common/SearchTests.cs) |
| Persistence and customer isolation | [Cart merging and stock adjustments](Order/CartAndInventoryTests.cs) |
| Payment verification with a fake gateway | [Repeated callbacks and rejected payments](Order/PaymentTests.cs) |

Further cases belong here for simultaneous purchases of the last unit, concurrent payment callbacks and checkout rollback. Sequential duplicate verification does not establish concurrency safety.

## Writing a test

1. Place the class under its business module and derive from `ApiTest(postgres)` with a `PostgresFixture postgres` constructor parameter.
2. Seed only required records with `WithDatabaseAsync`. Each xUnit case receives a new database with EF migrations and a fresh host.
3. Use `Client` to exercise routing and authorization. For service behavior, use one `WithServiceAsync<T>` per simulated request.
4. Assert response status and business results with Shouldly. Read persisted changes through a fresh database scope.
5. Configure the NSubstitute Zarinpal client before verification. Replace any other external provider before invoking code that sends messages or makes payments.

## Running locally

Run `dotnet test tests/Hydra.IntegrationTests` from the backend root. Microsoft.AspNetCore.Mvc.Testing supplies WebApplicationFactory for in-process HTTP. Npgsql connects to the temporary local PostgreSQL cluster.

Install PostgreSQL server tools. The fixture checks the default PostgreSQL 18 directory and PATH. For another installation set `HYDRA_TEST_PG_BIN` to the directory containing both initdb and pg_ctl. Restart Test Explorer after changing its environment. The fixture creates a private data directory and removes it when the collection finishes. No existing database service or credentials are required.

Keep pure validation in [unit tests](../Hydra.UnitTests/README.md). Browser journeys belong in the frontend end-to-end suite.
