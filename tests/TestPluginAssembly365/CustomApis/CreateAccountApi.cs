using DG.XrmFramework.BusinessDomain.ServiceContext;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xrm.Sdk;
using XrmPluginCore;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    public class CreateAccountApi : Plugin
    {
        public CreateAccountApi()
        {
            RegisterAPI<CreateAccountService>("CreateAccount", service => service.Create)
                .AddRequestParameter("Name", CustomApiParameterType.String)
                .AddResponseProperty("Name", CustomApiParameterType.String);
        }

        protected override IServiceCollection OnBeforeBuildServiceProvider(IServiceCollection services)
            => services.AddScoped<CreateAccountService>();
    }

    public sealed class CreateAccountService
    {
        private readonly IOrganizationService service;

        public CreateAccountService(IPluginExecutionContext context, IOrganizationServiceFactory factory)
        {
            service = factory.CreateOrganizationService(context.UserId);
        }

        public CreateAccountResponse Create(CreateAccountRequest request)
        {
            service.Create(new Account { Name = request.Name });
            return new CreateAccountResponse(request.Name);
        }
    }
}
