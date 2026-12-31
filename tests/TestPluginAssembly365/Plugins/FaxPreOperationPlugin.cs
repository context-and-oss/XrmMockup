using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.ServiceBased;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    public class FaxPreOperationPlugin : DIPlugin
    {
        public FaxPreOperationPlugin()
        {
            RegisterStep<Fax, ActivityStepService>(EventOperation.Create, ExecutionStage.PreOperation,
                service => service.OnFaxCreate);
            RegisterStep<Fax, ActivityStepService>(EventOperation.Update, ExecutionStage.PreOperation,
                service => service.OnFaxUpdate);
        }
    }
}
