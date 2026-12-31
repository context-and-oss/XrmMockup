using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.ServiceBased;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    public class AccountPostPlugin : DIPlugin
    {
        public AccountPostPlugin()
        {
            RegisterStep<Account, AccountStepService>(EventOperation.Update, ExecutionStage.PostOperation,
                service => service.CreateChildren);
            RegisterStep<Account, AccountStepService>(EventOperation.Create, ExecutionStage.PostOperation,
                service => service.CreateChildren);
        }
    }
}
