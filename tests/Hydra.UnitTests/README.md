# Hydra.UnitTests

Use this project when you can verify a rule or handler with in-memory inputs and controlled dependencies. Group files by business module and name each file after the class or behavior it covers.

| Put here | Example |
|---|---|
| Input validation | A 101% discount returns a field error before any write |
| Calculations and boundary values | A percentage discount cannot exceed its configured cap |
| Handler delegation | The cart handler forwards the signed-in user ID, variant and quantity |
| Isolated state transitions | A policy rejects cancellation after shipment |

[DiscountTests](Common/DiscountTests.cs) and [ShoppingCartItemHandlerTests](Order/ShoppingCartItemHandlerTests.cs) demonstrate validation and handler tests. Calculation and policy examples are candidates for future tests when those rules can run independently.

## Writing a test

Use xUnit `[Fact]` for one case and `[Theory]` with `[InlineData]` for boundaries. Arrange inputs, call the public method and assert the observable result with Shouldly. Use NSubstitute to replace interfaces or check important interactions such as preventing a write. Use [TestUser](../Hydra.TestSupport/Authentication/TestUser.cs) to provide claims.

Direct handler calls skip routing and authorization. Put HTTP permissions, translated LINQ queries, database constraints and transactions in [integration tests](../Hydra.IntegrationTests/README.md).

From the backend root, run `dotnet test tests/Hydra.UnitTests`. No PostgreSQL installation is needed.
