using TestPluginAssembly365.Plugins.ServiceBased;

namespace TestPluginAssembly365.Plugins.SyncAsyncTest
{
    // One extra level keeps opt-in plugins out of the fixture's direct-base scan.
    public abstract class TestPlugin : DIPlugin
    {
    }
}
