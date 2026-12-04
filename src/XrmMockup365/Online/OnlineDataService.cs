#if DATAVERSE_SERVICE_CLIENT
using System;
using DataverseConnection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace DG.Tools.XrmMockup.Online
{
    /// <summary>
    /// In-process implementation for connecting to a live Dataverse environment.
    /// Used for testing with real data when OnlineEnvironment is configured.
    /// Authentication is configured explicitly through Env and defaults to interactive browser
    /// sign-in. No configuration files or IConfiguration are loaded.
    /// </summary>
    internal class OnlineDataService : IOnlineDataService
    {
        private readonly ServiceProvider _serviceProvider;
        private readonly ServiceClient _serviceClient;
        private bool _disposed;

        public OnlineDataService(Env environment)
        {
            // Use DataverseConnection for authentication
            var services = new ServiceCollection();
            // Validate before resolving ServiceClient, which can initiate authentication.
            ValidateEnvironment(environment);
            services.AddDataverse(options => ConfigureConnection(options, environment));
            _serviceProvider = services.BuildServiceProvider();
            _serviceClient = _serviceProvider.GetRequiredService<ServiceClient>();
        }

        internal static void ConfigureConnection(DataverseOptions options, Env environment)
        {
            ValidateEnvironment(environment);
            options.DataverseUrl = environment.Url;
            options.TenantId = environment.TenantId;
            if (environment.CredentialType.HasValue)
                options.CredentialType = environment.CredentialType.Value;
            options.TokenCredential = environment.TokenCredential;
            options.AzureCliCredentialOptions = environment.AzureCliCredentialOptions;
            options.DeviceCodeCredentialOptions = environment.DeviceCodeCredentialOptions;
            options.InteractiveBrowserCredentialOptions = environment.InteractiveBrowserCredentialOptions;
            options.TokenBrokerSocket = environment.TokenBrokerSocket;
            options.BrokerTokenCredentialOptions = environment.BrokerTokenCredentialOptions;
        }

        private static void ValidateEnvironment(Env environment)
        {
            if (string.IsNullOrWhiteSpace(environment.Url))
                throw new ArgumentException("OnlineEnvironment.Url must be provided.", nameof(environment));
        }

        public bool IsConnected => _serviceClient?.IsReady == true;

        public Entity Retrieve(string entityName, Guid id, ColumnSet columnSet)
        {
            if (entityName == null) throw new ArgumentNullException(nameof(entityName));
            if (columnSet == null) throw new ArgumentNullException(nameof(columnSet));

            return _serviceClient.Retrieve(entityName, id, columnSet);
        }

        public EntityCollection RetrieveMultiple(QueryExpression query)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));

            return _serviceClient.RetrieveMultiple(query);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _serviceClient?.Dispose();
            _serviceProvider?.Dispose();
        }
    }
}
#endif
