using DG.XrmFramework.BusinessDomain.ServiceContext;
using XrmPluginCore.Enums;

namespace TestPluginAssembly365.Plugins.ServiceBased
{
    public class AccountPrePostImagePlugin : DIPlugin
    {
        public AccountPrePostImagePlugin()
        {
            RegisterStep<Account, IAccountService>(
                EventOperation.Update,
                ExecutionStage.PostOperation,
                service => service.HandlePrePostImage)
                .AddFilteredAttributes(a => a.ParentAccountId)
                .WithPreImage(a => a.ParentAccountId)
                .WithPostImage(a => a.ParentAccountId);
        }
    }
}