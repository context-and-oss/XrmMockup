using System;
using System.Activities;

using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Workflow;


namespace DG.Some.Namespace
{
    public sealed partial class AccountCustomActivity : CodeActivity
    {
        protected override void Execute(CodeActivityContext executionContext)
        {
            var trace = executionContext.GetExtension<ITracingService>();
            var accountId = inputEntity.Get(executionContext).Id;
            var date = someDate.Get(executionContext);
            trace.Trace("AccountCustomActivity: {0}, {1}", accountId, date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        }

        // Define Input/Output Arguments
        [RequiredArgument]
        [Input("InputEntity")]
        [ReferenceTarget("account")]
        public InArgument<EntityReference> inputEntity { get; set; }

        [Input("Some date")]
        public InArgument<DateTime> someDate { get; set; }

        [Output("TaskCreated")]
        [ReferenceTarget("task")]
        public OutArgument<EntityReference> taskCreated { get; set; }
    }
}
