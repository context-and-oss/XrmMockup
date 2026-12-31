using System;
using DG.XrmFramework.BusinessDomain.ServiceContext;
using Microsoft.Xrm.Sdk;

namespace TestPluginAssembly365.Plugins.ServiceBased
{
    public sealed class ActivityStepService
    {
        private readonly IOrganizationService service;
        private readonly Entity target;

        public ActivityStepService(IPluginExecutionContext context, IOrganizationServiceFactory factory)
        {
            service = factory.CreateOrganizationService(context.UserId);
            target = (Entity)context.InputParameters["Target"];
        }

        public void OnFaxCreate() => target["category"] = "test category";
        public void OnFaxUpdate() => target["isbilled"] = true;

        public void UpdateNote()
        {
            if (Guid.TryParse(target.GetAttributeValue<string>("notetext"), out var noteId))
                service.Update(new Entity("annotation", noteId) { ["notetext"] = "updated by admin plugin" });
        }

        public void MarkTask()
        {
            // Skip the update that stamps the marker itself.
            if (!target.Contains("category"))
                service.Update(new Task { Id = target.Id, Category = "FilterMatched" });
        }
    }
}
