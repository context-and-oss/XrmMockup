using Microsoft.Xrm.Sdk;
using XrmPluginCore;

namespace TestPluginAssembly365.Plugins.ServiceBased
{
    internal static class PluginImageExtensions
    {
        // Generated handlers receive null for a missing image. A missing attribute is valid,
        // but a missing image should fail the test rather than look like a null attribute.
        public static T Required<T>(this T? image) where T : class, IPluginImage =>
            image ?? throw new InvalidPluginExecutionException($"Missing registered image: {typeof(T).Name}");
    }
}
