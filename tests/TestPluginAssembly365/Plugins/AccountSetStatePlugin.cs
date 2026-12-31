using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.ServiceBased;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    public class AccountSetStatePlugin : DIPlugin
    {
        public AccountSetStatePlugin()
        {
            RegisterStep<Account, AccountStepService>(EventOperation.SetState, ExecutionStage.PostOperation,
                service => service.OnSetState)
                .SetExecutionMode(ExecutionMode.Synchronous);
            RegisterStep<Account, AccountStepService>(EventOperation.SetStateDynamicEntity, ExecutionStage.PostOperation,
                service => service.OnSetState)
                .SetExecutionMode(ExecutionMode.Synchronous);
        }
    }
}
