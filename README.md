# XrmMockup

![NuGet Version](https://img.shields.io/nuget/v/XrmMockup365?label=nuget%20%7C%20XrmMockup)
![NuGet Version (MetadataGenerator)](https://img.shields.io/nuget/v/XrmMockup.MetadataGenerator?label=nuget%20%7C%20MetadataGenerator)
![NuGet Version (PermissionAnalyzer)](https://img.shields.io/nuget/v/XrmMockup.PermissionAnalyzer?label=nuget%20%7C%20PermissionAnalyzer)

XrmMockup is a tool which simulates ***your*** exact Dynamics 365/CRM instance locally including all of its logic in the form of workflows, plugins, and the security model.

This means you can write tests towards XrmMockup as though it was the real CRM instance, and check that it behaves as expected with all of your customizations.

You can test (and debug!) the entirety of the functionality you have implemented in your CRM system, with all 
the plugins and workflows automatically being run inside your test cases if necessary -- along with all the standard out-of-the-box CRM logic. 

Find more in-depth information and examples in the [wiki](https://github.com/delegateas/XrmMockup/wiki).

## Supported frameworks

XrmMockup365 targets .NET Framework 4.6.2, .NET Framework 4.8, and .NET 10.
The test suite runs on .NET Framework 4.8 and .NET 10, including regression coverage
for plugins compiled against .NET Framework 4.6.2.

## Features

* Simulates a target Dynamics 365/CRM instance by reading a local copy of its metadata.
* Supports executing most of the standard requests via an `IOrganizationService`.
* Automatically executes plugins and workflows during requests which trigger them.
* Enforces the security model of CRM, thus allowing you to test your security roles and business unit setup.
* Enables changing the time of the internal clock of XrmMockup during tests, which enables testing of time-based events (i.e waiting workflows or other time-sensitive business logic).

Permission SDK tests can load a CLI-generated snapshot on every supported framework;
direct source analysis runs in .NET 10+. See [SDK setup](docs/permission-analysis-sdk.md).

## Online data (.NET 10)

Configure live Dataverse data access explicitly through `XrmMockupSettings.OnlineEnvironment`.
The online connection does **not** load `appsettings.json`, register `IConfiguration`, or read
`DataverseUrl`, `DataverseTenantId`, or `DataverseCredentialType` configuration keys.
Test projects do not need a configuration file.

```csharp
using DataverseConnection;
using DG.Tools.XrmMockup;

var settings = new XrmMockupSettings
{
    MetadataDirectoryPath = "./Metadata",
    OnlineEnvironment = new Env
    {
        Url = "https://your-org.crm4.dynamics.com",
        TenantId = "00000000-0000-0000-0000-000000000001",
        CredentialType = DataverseCredentialType.DeviceCodeCredential
    }
};

var mockup = XrmMockup365.GetInstance(settings);
```

`Env` exposes all current DataverseConnection options directly:

| Setting | Purpose |
|---------|---------|
| `Url` | Required Dataverse environment URL. Existing URL-only initializers remain supported. |
| `TenantId` | Optional target tenant for browser, device-code, or Azure CLI authentication. Overrides the tenant in credential-specific options. |
| `CredentialType` | Optional `DataverseCredentialType`: `InteractiveBrowserCredential`, `DeviceCodeCredential`, `AzureCliCredential`, or `Broker`. Unset means the library default: interactive browser sign-in. |
| `TokenCredential` | Explicit Azure `TokenCredential`. Overrides credential selection and credential-specific options; configure its tenant on the credential itself. |
| `AzureCliCredentialOptions` | Azure Identity options for Azure CLI authentication. |
| `DeviceCodeCredentialOptions` | Azure Identity options for device-code authentication, such as a device-code callback. |
| `InteractiveBrowserCredentialOptions` | Azure Identity options for browser authentication, such as a redirect URI. |
| `TokenBrokerSocket` | Absolute Unix-domain socket path; required for broker authentication. |
| `BrokerTokenCredentialOptions` | Broker transport timeout and response-size limits. |

To opt into another Azure Identity credential chain or service-principal authentication, supply
the credential explicitly. For example:

```csharp
OnlineEnvironment = new Env
{
    Url = "https://your-org.crm4.dynamics.com",
    TokenCredential = new Azure.Identity.DefaultAzureCredential()
}
```

A supplied credential may use its own environment-based settings; XrmMockup does not load
configuration for it. `TenantId` is not applied to a custom credential or broker authentication.
Unset credential options retain the connection library's defaults. Connection and credential
validation remain owned by DataverseConnection/Azure Identity, except that XrmMockup requires a URL.

The connection is initialized when the metadata cache is first built for the settings instance.
Use a new `XrmMockupSettings` instance when changing connection settings; modifying an already-used
settings instance does not rebuild its cached connection. Ordinary offline tests should leave
`OnlineEnvironment` unset.

## Releasing

Maintainers: see [RELEASE.md](RELEASE.md) for PR labels, repository setup, and independent product releases.
