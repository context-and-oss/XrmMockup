#if DATAVERSE_SERVICE_CLIENT
using System;
using System.Threading;
using System.Threading.Tasks;
using Azure.Core;
using Azure.Identity;
using DataverseConnection;
using DG.Tools.XrmMockup;
using DG.Tools.XrmMockup.Online;
using Xunit;

namespace DG.XrmMockupTest.Online
{
    /// <summary>
    /// Verifies explicit connection settings without loading configuration or authenticating.
    /// </summary>
    public class OnlineConnectionSettingsTests
    {
        [Fact]
        public void UrlOnly_RetainsLibraryAuthenticationDefaults()
        {
            var defaults = new DataverseOptions();
            var options = new DataverseOptions();

            OnlineDataService.ConfigureConnection(options, new Env { Url = "https://org.crm.dynamics.com" });

            Assert.Equal("https://org.crm.dynamics.com", options.DataverseUrl);
            Assert.Equal(defaults.CredentialType, options.CredentialType);
            Assert.Equal(DataverseCredentialType.InteractiveBrowserCredential, options.CredentialType);
            Assert.Null(options.TenantId);
            Assert.Null(options.TokenCredential);
            Assert.Null(options.AzureCliCredentialOptions);
            Assert.Null(options.DeviceCodeCredentialOptions);
            Assert.Null(options.InteractiveBrowserCredentialOptions);
            Assert.Null(options.TokenBrokerSocket);
            Assert.Null(options.BrokerTokenCredentialOptions);
        }

        [Theory]
        [InlineData(DataverseCredentialType.InteractiveBrowserCredential)]
        [InlineData(DataverseCredentialType.DeviceCodeCredential)]
        [InlineData(DataverseCredentialType.AzureCliCredential)]
        [InlineData(DataverseCredentialType.Broker)]
        public void CredentialTypeAndTenant_AreForwarded(DataverseCredentialType credentialType)
        {
            var options = new DataverseOptions();
            OnlineDataService.ConfigureConnection(options, new Env
            {
                Url = "https://org.crm.dynamics.com",
                TenantId = "00000000-0000-0000-0000-000000000001",
                CredentialType = credentialType
            });

            Assert.Equal(credentialType, options.CredentialType);
            Assert.Equal("00000000-0000-0000-0000-000000000001", options.TenantId);
        }

        [Fact]
        public void AllConnectionOptions_AreForwardedWithoutAuthenticating()
        {
            var environment = new Env
            {
                Url = "https://org.crm.dynamics.com",
                TenantId = "target-tenant",
                CredentialType = DataverseCredentialType.AzureCliCredential,
                TokenCredential = new NonAuthenticatingCredential(),
                AzureCliCredentialOptions = new AzureCliCredentialOptions { TenantId = "cli-tenant" },
                DeviceCodeCredentialOptions = new DeviceCodeCredentialOptions { TenantId = "device-tenant" },
                InteractiveBrowserCredentialOptions = new InteractiveBrowserCredentialOptions { TenantId = "browser-tenant" },
                TokenBrokerSocket = "/run/dataverse.sock",
                BrokerTokenCredentialOptions = new BrokerTokenCredentialOptions
                {
                    Timeout = TimeSpan.FromSeconds(15),
                    MaxResponseBytes = 1024
                }
            };
            var options = new DataverseOptions();

            OnlineDataService.ConfigureConnection(options, environment);

            Assert.Equal(environment.Url, options.DataverseUrl);
            Assert.Equal(environment.TenantId, options.TenantId);
            Assert.Equal(environment.CredentialType.Value, options.CredentialType);
            Assert.Same(environment.TokenCredential, options.TokenCredential);
            Assert.Same(environment.AzureCliCredentialOptions, options.AzureCliCredentialOptions);
            Assert.Same(environment.DeviceCodeCredentialOptions, options.DeviceCodeCredentialOptions);
            Assert.Same(environment.InteractiveBrowserCredentialOptions, options.InteractiveBrowserCredentialOptions);
            Assert.Equal(environment.TokenBrokerSocket, options.TokenBrokerSocket);
            Assert.Same(environment.BrokerTokenCredentialOptions, options.BrokerTokenCredentialOptions);
            // Mapping does not mutate the caller's credential-specific tenant settings.
            Assert.Equal("cli-tenant", environment.AzureCliCredentialOptions.TenantId);
            Assert.Equal("device-tenant", environment.DeviceCodeCredentialOptions.TenantId);
            Assert.Equal("browser-tenant", environment.InteractiveBrowserCredentialOptions.TenantId);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public void MissingUrl_FailsBeforeAuthentication(string url)
        {
            Assert.Throws<ArgumentException>(() => new OnlineDataService(new Env { Url = url }));
        }

        private sealed class NonAuthenticatingCredential : TokenCredential
        {
            public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
                throw new InvalidOperationException("This test must not authenticate.");

            public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
                throw new InvalidOperationException("This test must not authenticate.");
        }
    }
}
#endif
