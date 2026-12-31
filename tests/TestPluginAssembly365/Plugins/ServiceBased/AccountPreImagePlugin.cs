using DG.XrmFramework.BusinessDomain.ServiceContext;
using XrmPluginCore.Enums;

namespace TestPluginAssembly365.Plugins.ServiceBased
{
    public class AccountPreImagePlugin : DIPlugin
    {
        public AccountPreImagePlugin()
        {
            // Regression: nameof resolves an overloaded handler from the registered image.
            RegisterStep<Account, IAccountService>(
                EventOperation.Update,
                ExecutionStage.PostOperation,
                nameof(IAccountService.HandleUpdate))
                .AddFilteredAttributes(a => a.ParentAccountId)
                .WithPreImage(a => a.ParentAccountId);
        }
    }
}