using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.ServiceBased;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    public class SetCityOnCreateUpdateMultiple : DIPlugin
    {
        public SetCityOnCreateUpdateMultiple()
        {
            RegisterStep<Contact, ContactStepService>(EventOperation.CreateMultiple, ExecutionStage.PreOperation,
                service => service.SetCity);
            RegisterStep<Contact, ContactStepService>(EventOperation.UpdateMultiple, ExecutionStage.PreOperation,
                service => service.SetCity);
        }
    }
}
