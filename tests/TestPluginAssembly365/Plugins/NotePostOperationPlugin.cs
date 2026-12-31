using System;
using Microsoft.Xrm.Sdk;
using TestPluginAssembly365.Plugins.ServiceBased;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    public class Annotation : Entity
    {
        public Annotation() : base("annotation") { }
    }

    public class NotePostOperationPlugin : DIPlugin
    {
        public NotePostOperationPlugin()
        {
            RegisterStep<Annotation, ActivityStepService>(EventOperation.Update, ExecutionStage.PostOperation,
                service => service.UpdateNote)
                .SetExecutionMode(ExecutionMode.Synchronous)
                .SetUserContext(Guid.Parse("3b961284-cd7a-4fa3-af7e-89802e88dd5c"));
        }
    }
}
