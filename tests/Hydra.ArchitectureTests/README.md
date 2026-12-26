# Hydra.ArchitectureTests

Use this project for rules about how assemblies, namespaces and types depend on each other. A failure should identify the offending dependency or type.

## Enforced rules

| Test file | What it checks |
|---|---|
| [ProjectReferenceTests](ProjectReferenceTests.cs) | Solution membership, host references to every API, Kernel independence, dependency direction and isolation from test projects and tools |
| [ModuleBoundaryTests](ModuleBoundaryTests.cs) | Every compiled Core assembly is free of references to Hydra.Web and Hydra API assemblies |
| [ModuleDiscoveryTests](ModuleDiscoveryTests.cs) | Each API exposes concrete IModule implementations with public parameterless constructors and static handler methods. EF entity configurations stay outside API assemblies. |

[HydraProjects](HydraProjects.cs) discovers production projects in top-level Hydra.* directories. Keep the test output under the backend checkout so it can locate Hydra.slnx. The suite reads literal ProjectReference entries and checks compiled assemblies through the Hydra.Web project reference. It does not evaluate conditional MSBuild imports.

## Existing exceptions

Two direct references are allowed to preserve the current build. Removing either is permitted.

- Hydra.Ai.Api references Hydra.Product.Api.
- Hydra.FileStorage.Core references Hydra.Infrastructure.

Infrastructure may reference Hydra.Auth.Core and Hydra.Kernel. Core-to-Core dependencies are permitted. These direct-reference checks do not prohibit transitive infrastructure access.

## Adding a module

Add the project to Hydra.slnx and reference its API directly from Hydra.Web. Implement IModule in the API and place endpoint methods on classes ending in Handler in a Handler or Handlers namespace. Keep EF configurations in the scanned Core assembly. Rebuild and run the suite. New .Api and .Core projects are included automatically.

## Adding a rule

1. Choose an agreed boundary, such as keeping feature APIs out of Hydra.Kernel.
2. Use the project graph for declared references or load the compiled assembly for type conventions.
3. Collect the violating names and assert the collection is empty. Include the relevant module in the test name.
4. For module-wide rules, use xUnit MemberData so each module has a separate result. Assert that expected discovery sets contain entries.

Reflection checks compiled references. An unused project reference may be absent from assembly metadata. Inspect project files separately if the rule governs declared project references.

Put runtime dependency injection and route registration in [integration tests](../Hydra.IntegrationTests/README.md). Business behavior belongs in [unit](../Hydra.UnitTests/README.md) or integration tests.

Run `dotnet test tests/Hydra.ArchitectureTests` from the backend root. No web host or database is required.
