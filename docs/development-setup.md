# SDK resolution and Visual Studio

The repository targets net11.0 and global.json pins .NET SDK 11.0.101. Installing the SDK and installing a compatible Visual Studio are separate requirements.

## Diagnosed local failure

The reported Microsoft.NET.Sdk not found errors were reproduced with Visual Studio 2026 18.10.12201.205 and its MSBuild 18.10.1.42706. The SDK is present at C:/Program Files/dotnet/sdk/11.0.101. Its minimumMSBuildVersion file requires 18.11.0 merely to load the SDK. The running IDE's MSBuild is older, so its resolver rejects the installed SDK and reports MSB4236. Visual Studio 2022 17.14 is also too old for this project.

Microsoft supports targeting net11.0 in Visual Studio 2026 18.12 or later: [SDK/MSBuild/Visual Studio compatibility](https://learn.microsoft.com/en-us/dotnet/core/porting/versioning-sdk-msbuild-vs).

## IDE fix

1. Save your work and close Visual Studio.
2. Open Visual Studio Installer and update Visual Studio Community 2026 to 18.12 or newer, with ASP.NET and web development installed.
3. Reopen SalonManagement.slnx in the updated IDE and restore/reload the projects.

The user chose to perform the IDE update personally. No IDE installation, global SDK settings or machine environment variables were changed by this task. Project SDK declarations remain valid and the framework/pin remain net11.0 / 11.0.101.

## Working command-line build

From the repository root:

```powershell
dotnet --version
dotnet build SalonManagement.slnx -c Release
dotnet test SalonManagement.slnx -c Release
```

The dotnet CLI uses the SDK-bundled MSBuild independently of the older IDE. SDK resolution was verified directly for both reported projects using dotnet msbuild -getProperty:TargetFramework, and the project suite builds through the CLI.

Run the read-only Windows diagnostic:

```powershell
./scripts/check-dotnet.ps1
./scripts/check-dotnet.ps1 -RequireVisualStudio
```

The first command reports the selected SDK, its actual minimum MSBuild and each installed IDE. The second fails if no installed Visual Studio supports this net11.0 target, which can be used as a local IDE-readiness check. It does not install or modify anything.
