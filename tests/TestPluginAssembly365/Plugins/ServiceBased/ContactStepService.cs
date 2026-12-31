using System.Linq;
using DG.Some.Namespace;
using DG.XrmFramework.BusinessDomain.ServiceContext;
using Microsoft.Xrm.Sdk;

namespace TestPluginAssembly365.Plugins.ServiceBased
{
    public sealed class ContactStepService
    {
        private readonly IPluginExecutionContext context;
        private readonly IOrganizationService service;

        public ContactStepService(IPluginExecutionContext context, IOrganizationServiceFactory factory)
        {
            this.context = context;
            service = factory.CreateOrganizationService(context.UserId);
        }

        private Entity Target => context.InputParameters["Target"] as Entity
            ?? throw new InvalidPluginExecutionException("Invalid request type.");

        public void SetCountry() => Target["address2_country"] = "Denmark";

        public void SetCity()
        {
            var targets = context.InputParameters["Targets"] as EntityCollection
                ?? throw new InvalidPluginExecutionException("Invalid request type.");
            foreach (var entity in targets.Entities)
                entity["address2_city"] = "Copenhagen";
        }

        public void CheckActive()
        {
            var entity = (Entity)context.OutputParameters["BusinessEntity"];
            if (entity.ToEntity<Contact>().StateCode == contact_statecode.Inactive)
                throw new InvalidPluginExecutionException("Inactive contacts cannot be retrieved.");
        }

        public void UpdateLastName()
        {
            if (Target is Contact { LastName: "Donald Duck" } contact)
                service.Update(new Contact(contact.Id) { LastName = "Micky Mouse" });
        }

        public void CheckSystemAttributes()
        {
            var contact = Target.ToEntity<Contact>();
            if (contact.FirstName != "CheckSystemAttributes") return;
            contact.LastName = contact.CreatedOn?.ToString();
            contact.FirstName = "updated";
            service.Update(contact);
        }

        private static readonly string[] SystemFields =
            { "ownerid", "createdon", "createdby", "modifiedon", "modifiedby", "statecode", "statuscode" };

        private static string Flags(Entity entity) => string.Join(",", SystemFields.Where(entity.Contains));
        private bool IsProbe => Target.GetAttributeValue<string>("firstname") == ContactSystemFieldsProbePlugin.Marker;

        public void RecordValidation()
        {
            if (IsProbe) Target["address1_line1"] = Flags(Target);
        }

        public void RecordOperation()
        {
            if (IsProbe) Target["address1_line2"] = Flags(Target);
        }

        public void RecordPostOperation(ContactSystemFieldsProbePlugin_Contact_Create_PostOperationPostImage? image)
        {
            if (!IsProbe) return;
            // Post-operation Target writes do not persist. Observe presence, including null values.
            service.Update(new Contact(Target.Id)
            {
                Address1_Line3 = Flags(image.Required().Entity),
                Address1_City = Flags(Target)
            });
        }
    }
}
