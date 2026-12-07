# CMS.Web/Properties

## Overview
Assembly metadata and OWIN hosting entry-point registration for the `CMS.Web` ASP.NET MVC 5 assembly.

## Interface
- `AssemblyInfo.cs` - Assembly attributes (`AssemblyTitle`, `AssemblyProduct`, `AssemblyVersion`, `ComVisible(false)`, `Guid`) and `[assembly: OwinStartup(typeof(CMS.Web.Startup))]`.

## Invariants
- `ComVisible` is `false`.
- `[assembly: OwinStartup(typeof(CMS.Web.Startup))]` must remain bound to `CMS.Web.Startup` so OWIN initializes cookie authentication at host startup.

## Side Effects
- Enables OWIN host discovery of `CMS.Web.Startup` during application boot.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
