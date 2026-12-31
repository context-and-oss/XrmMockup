using DG.XrmFramework.BusinessDomain.ServiceContext;
using XrmPluginCore;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    public class ContactPostImageOnUpdatePlugin : Plugin
    {
        public ContactPostImageOnUpdatePlugin()
        {
            // Regression: legacy context registration with an all-attributes post-image.
#pragma warning disable CS0618, XPC3005
            RegisterPluginStep<Contact>(
                EventOperation.Update,
                ExecutionStage.PostOperation,
                Execute)
                .AddFilteredAttributes(c => c.Description)
                .WithPostImage();
#pragma warning restore CS0618, XPC3005
        }

        protected void Execute(LocalPluginContext localContext)
        {
            // Access post-images to verify they don't throw NullReferenceException
            var postImages = localContext.PluginExecutionContext.PostEntityImages;
            localContext.PluginExecutionContext.SharedVariables["PostImageCount"] = postImages.Count;
        }
    }
}
