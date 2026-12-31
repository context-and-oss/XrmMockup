using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.ServiceBased;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    /// <summary>
    /// Diagnostic plugin used by the system-field alignment tests. When a Contact is created with
    /// <see cref="Marker"/> as its first name, it records which system-managed attributes are present
    /// in the Target at each stage (and in the post-image) into observable string fields:
    ///   address1_line1 -> PreValidation Target
    ///   address1_line2 -> PreOperation Target
    ///   address1_line3 -> PostOperation post-image
    ///   address1_city  -> PostOperation Target
    /// This lets tests assert that system fields are absent from the pre-stage Target (matching
    /// Dataverse) but present in the post-image and post-operation Target.
    /// </summary>
    public class ContactSystemFieldsProbePlugin : DIPlugin
    {
        public const string Marker = "ProbeSystemFields";

        public ContactSystemFieldsProbePlugin()
        {
            RegisterStep<Contact, ContactStepService>(EventOperation.Create, ExecutionStage.PreValidation,
                service => service.RecordValidation);
            RegisterStep<Contact, ContactStepService>(EventOperation.Create, ExecutionStage.PreOperation,
                service => service.RecordOperation);
            RegisterStep<Contact, ContactStepService>(EventOperation.Create, ExecutionStage.PostOperation,
                service => service.RecordPostOperation)
                .WithPostImage(c => c.OwnerId, c => c.CreatedOn, c => c.CreatedBy,
                    c => c.ModifiedOn, c => c.ModifiedBy, c => c.StateCode, c => c.StatusCode);
        }
    }
}
