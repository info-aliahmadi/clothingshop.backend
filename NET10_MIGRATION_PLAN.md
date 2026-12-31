# Hydra backend migration from .NET 9 to .NET 10

Scope covers the 29 backend and test projects. Preserve API contracts, existing migrations and frontend behavior. Keep unrelated refactoring separate.

## 1. Record the .NET 9 baseline

- [x] Created upgrade/net10 from 89b6745. The .NET 9 baseline passed 76 tests with the six local logging sources included. The Git ignore rule now permits those sources.
- [x] Ran the .NET 9 baseline and verified .NET 10 from the backend root. Use Hydra.slnx because Hydra.sln omits the test projects.

```powershell
dotnet --version
dotnet restore Hydra.slnx
dotnet build Hydra.slnx -c Release --no-restore
dotnet test Hydra.slnx -c Release --no-build
```

## 2. Upgrade the backend

- [x] Installed SDK 10.0.405 locally with runtime 10.0.16.
- [ ] Verify SDK 10 on build agents and record the deployed image tag before rollout.
- [x] Change net9.0 to net10.0 in all 29 project files.
- [x] In Directory.Packages.props, align ASP.NET Core, Identity, MVC Testing and EF Core design/tools packages on a stable 10.0 patch. Upgrade the Npgsql EF provider and EFCore.NamingConventions to compatible 10.x releases.
- [x] Check DynamicLinq, the second-level cache interceptor and its providers against EF Core 10. Resolve dependency conflicts before continuing.
- [x] Verify whether Hydra.Web uses Microsoft.AspNetCore.OpenApi. Remove it if unused, otherwise align it with ASP.NET Core 10. If moving to Swashbuckle 10, update the Microsoft.OpenApi namespace and Bearer security requirement in Hydra.Infrastructure/Configuration/ServiceCollectionExtensions.cs.
- [x] Updated both Dockerfiles to 10.0 and Hydra.slnx. Use the backend root as the build context.
- [x] Release build and publish succeeded. All 77 tests passed (9 unit, 53 architecture, 15 integration including Swagger). Build warnings remain.

## 3. Rehearse on isolated infrastructure

**Production startup runs Database.Migrate().** Development startup skips it. Check the database target before running the production configuration.

- [x] EF reports no pending model changes. Explicitly retained Auth.permission_role and the original seed values. No migration or snapshot edits were needed.

```powershell
dotnet ef migrations has-pending-model-changes --project Hydra.Infrastructure --startup-project Hydra.Web --context ApplicationDbContext
```

- [ ] Review NuGet audit warnings for MailKit, MimeKit, Microsoft.Bcl.Cryptography, SQLitePCLRaw.lib.e_sqlite3 and System.Security.Cryptography.Pkcs before production rollout.
- [ ] Build the release image and rehearse production startup against the copy with isolated jobs and external services. Confirm a second startup succeeds without further schema changes.
- [ ] Test login, protected and anonymous routes, Swagger authorization in development, product filtering, cache invalidation, checkout, inventory updates, Hangfire and PDF/image/video processing.

## 4. Release and rollback

- [ ] Require passing tests, a successful container rehearsal and a verified PostgreSQL backup. Confirm the previous image works with the resulting schema or prepare a tested database recovery procedure before deployment.
- [ ] Start one instance first. Check migration logs, authentication, order creation, error rates and job processing before rolling out the rest.
- [ ] If checks fail, pause rollout. Restore the previous image only if schema-compatible. Otherwise stop writes and follow the rehearsed recovery procedure, accounting for orders placed since backup.

## References

- [ASP.NET Core migration guide](https://learn.microsoft.com/en-us/aspnet/core/migration/90-to-100?view=aspnetcore-10.0)
- [EF Core 10 breaking changes](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-10.0/breaking-changes)
- [Swashbuckle 10 migration guide](https://github.com/domaindrivendev/Swashbuckle.AspNetCore/blob/master/docs/migrating-to-v10.md)
