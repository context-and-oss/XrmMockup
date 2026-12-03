using System.Globalization;

namespace XrmMockup.PermissionAnalyzer.Core.Graph;

internal static class PluginStages
{
    internal static string Name(int stage) => stage switch
    {
        10 => "PreValidation", 20 => "PreOperation", 30 => "MainOperation", 40 => "PostOperation",
        _ => stage.ToString(CultureInfo.InvariantCulture)
    };
}
