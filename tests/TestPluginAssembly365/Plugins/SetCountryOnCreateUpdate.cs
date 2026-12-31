using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.ServiceBased;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    public class SetCountryOnCreateUpdate : DIPlugin
    {
        public SetCountryOnCreateUpdate()
        {
            RegisterStep<Contact, ContactStepService>(EventOperation.Create, ExecutionStage.PreOperation,
                service => service.SetCountry);
            RegisterStep<Contact, ContactStepService>(EventOperation.Update, ExecutionStage.PreOperation,
                service => service.SetCountry);
        }
    }
}
