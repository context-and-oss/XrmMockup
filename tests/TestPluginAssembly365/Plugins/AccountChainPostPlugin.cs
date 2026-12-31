using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.ServiceBased;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    public class AccountChainPostPlugin : DIPlugin
    {
        public AccountChainPostPlugin()
        {
            RegisterStep<Account, AccountStepService>(EventOperation.Update, ExecutionStage.PostOperation,
                service => service.ChainFax)
                .AddFilteredAttributes(x => x.Fax);
        }
    }
}
