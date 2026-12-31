using DG.XrmFramework.BusinessDomain.ServiceContext;
using XrmPluginCore.Enums;

namespace TestPluginAssembly365.Plugins.ServiceBased
{
    public class AccountPostImagePlugin : DIPlugin
    {
        public AccountPostImagePlugin()
        {
            RegisterStep<Account, IAccountService>(
                EventOperation.Update,
                ExecutionStage.PostOperation,
                service => service.HandlePostImage)
                .AddFilteredAttributes(a => a.ParentAccountId)
                .WithPostImage(a => a.ParentAccountId);
        }
    }
}