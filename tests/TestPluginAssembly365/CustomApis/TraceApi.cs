using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xrm.Sdk;
using XrmPluginCore;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    public class TraceApi : Plugin
    {
        public TraceApi()
        {
            RegisterAPI<TraceApiService>(nameof(TraceApi), service => service.Trace)
                .AddResponseProperty("Done", CustomApiParameterType.Boolean);
        }

        protected override IServiceCollection OnBeforeBuildServiceProvider(IServiceCollection services)
            => services.AddScoped<TraceApiService>();
    }

    public sealed class TraceApiService
    {
        private readonly ITracingService tracing;

        public TraceApiService(ITracingService tracing) => this.tracing = tracing;

        public TraceApiResponse Trace()
        {
            tracing.Trace("TraceApi running");
            tracing.Trace("TraceApi step {0}", 2);
            return new TraceApiResponse(true);
        }
    }
}
