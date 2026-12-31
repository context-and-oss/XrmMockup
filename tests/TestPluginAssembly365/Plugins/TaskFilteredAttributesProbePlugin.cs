using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.ServiceBased;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    public class TaskFilteredAttributesProbePlugin : DIPlugin
    {
        public TaskFilteredAttributesProbePlugin()
        {
            RegisterStep<Task, ActivityStepService>(EventOperation.Update, ExecutionStage.PostOperation,
                service => service.MarkTask)
                .AddFilteredAttributes(
                    x => x.StatusCode,
                    x => x.StateCode,
                    x => x.Description);
        }
    }
}
