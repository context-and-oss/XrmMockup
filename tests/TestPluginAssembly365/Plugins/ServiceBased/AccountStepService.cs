using System;
using DG.Some.Namespace;
using DG.XrmFramework.BusinessDomain.ServiceContext;
using Microsoft.Xrm.Sdk;

namespace TestPluginAssembly365.Plugins.ServiceBased
{
    public sealed class AccountStepService
    {
        private readonly IPluginExecutionContext context;
        private readonly IOrganizationService service;
        private readonly ITracingService tracing;

        public AccountStepService(IPluginExecutionContext context, IOrganizationServiceFactory factory, ITracingService tracing)
        {
            this.context = context;
            service = factory.CreateOrganizationService(context.UserId);
            this.tracing = tracing;
        }

        public void ChainFax() => service.Update(new Account(context.PrimaryEntityId) { Fax = new Random().Next().ToString() });

        public void DeleteAccount() => service.Delete(Account.EntityLogicalName, context.PrimaryEntityId);

        public void CreateChildren()
        {
            // Account joins in TestRetrieveMultiple rely on both related records.
            foreach (var prefix in new[] { "Some new lead ", "Some other lead " })
            {
                service.Create(new ctx_parent
                {
                    ctx_Name = prefix + Guid.NewGuid().ToString("N"),
                    ctx_AccountId = new Account(context.PrimaryEntityId).ToEntityReference()
                });
            }
        }

        // Only the registration of the two state messages matters for this probe.
        public void OnSetState() { }

        public void TraceTag()
        {
            context.SharedVariables.TryGetValue("tag", out var tag);
            tracing.Trace("Stage {0}: tag={1}, inInputParameters={2}",
                context.Stage, tag, context.InputParameters.ContainsKey("tag"));
        }

        public void ApplyTag()
        {
            if (context.SharedVariables.TryGetValue("tag", out var value))
                ((Entity)context.InputParameters["Target"])["name"] = value;
        }

        public void TraceAccount()
        {
            var target = (Entity)context.InputParameters["Target"];
            tracing.Trace("Creating account");
            tracing.Trace("Account name is {0}", target.GetAttributeValue<string>("name"));
        }

        public void TraceAndThrow()
        {
            tracing.Trace("About to throw");
            throw new InvalidPluginExecutionException(AccountTraceThrowPlugin.ThrowMessage);
        }
    }
}
