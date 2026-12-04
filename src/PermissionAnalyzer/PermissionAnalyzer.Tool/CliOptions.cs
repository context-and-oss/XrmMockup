namespace XrmMockup.PermissionAnalyzer.Tool;

/// <summary>
/// CLI option definitions for consistency.
/// </summary>
internal static class CliOptions
{
    internal static class Explore
    {
        public const string Primary = "--explore";
        public const string Description = "Explore permissions interactively in your browser. Loads source or --snapshot once; Ctrl+C stops the server";
    }

    internal static class Port
    {
        public const string Primary = "--port";
        public const string Description = "Local permission explorer port (default: 8765). Requires --explore";
    }

    internal static class Solution
    {
        public const string Primary = "--solution";
        public const string Alias = "-s";
        public const string Description = "Solution (.sln or .slnx) or project (.csproj) to analyze. A project is analyzed with the projects it references. Default: XrmMockup:Permissions:Solution, else the single solution in the current directory";
    }

    internal static class Snapshot
    {
        public const string Primary = "--snapshot";
        public const string Description = "Query a saved analysis snapshot without loading source. --metadata replaces only its role catalog";
    }

    internal static class SaveSnapshot
    {
        public const string Primary = "--save-snapshot";
        public const string Description = "Save the complete extracted graph and analysis metadata for later queries, then stop. Explicit query/report options also produce a report; --explore starts the explorer";
    }

    internal static class Metadata
    {
        public const string Primary = "--metadata";
        public const string Alias = "-m";
        public const string Description = "XrmMockup metadata folder. Default: XrmMockup:Permissions:MetadataDirectory, else XrmMockup:Metadata:OutputDirectory, else ./Metadata next to the configuration when it exists. With --snapshot, reads only SecurityRoles and overrides the embedded role catalog";
    }

    internal static class Exclude
    {
        public const string Primary = "--exclude";
        public const string Alias = "-x";
        public const string Description = "Leave out projects matching this pattern, e.g. \"*.Tests\" or \"tests/*\". Repeatable; adds to XrmMockup:Permissions:ExcludeProjects";
    }

    internal static class PluginSolution
    {
        public const string Primary = "--plugin-solution";
        public const string Description = "A solution or project with plugin code that the analyzed code fires but doesn't include. Used for plugin cascades only. Repeatable; adds to XrmMockup:Permissions:PluginSolutions";
    }

    internal static class Config
    {
        public const string Primary = "--config";
        public const string Alias = "-c";
        public const string Description = "Configuration file. appsettings.{DOTNET_ENVIRONMENT}.json in its folder and environment variables apply over it. Default: appsettings.json in the current directory, when it exists";
    }

    internal static class Format
    {
        public const string Primary = "--format";
        public const string Alias = "-f";
        public const string Description = "Output format: text, json, markdown (for a pull request comment or job summary) or sarif (for code scanning)";
        public static readonly string[] AllowedValues = Enum.GetNames<Tool.Output.ReportFormat>().Select(n => n.ToLowerInvariant()).ToArray();
    }

    internal static class Output
    {
        public const string Primary = "--output";
        public const string Alias = "-o";
        public const string Description = "Write the report to this file instead of standard output";
    }

    internal static class Plugin
    {
        public const string Primary = "--plugin";
        public const string Description = "Only analyze one plugin, or some of its steps: <type>[:<message>[:<stage>]], e.g. AccountPostPlugin:Update";
    }

    internal static class CustomApi
    {
        public const string Primary = "--custom-api";
        public const string Description = "Only analyze one custom API, by unique name";
    }

    internal static class Function
    {
        public const string Primary = "--function";
        public const string Description = "Only analyze one Azure Function, by function name";
    }

    internal static class Entry
    {
        public const string Primary = "--entry";
        public const string Description = "Only analyze this method, e.g. Contoso.Sync.Importer.Run, as an entry point. Repeatable";
    }

    internal static class Operation
    {
        public const string Primary = "--operation";
        public const string Description = "Only analyze a user operation on a table and the plugin steps it fires: \"<message> <table>\", e.g. \"Update account\"";
    }

    internal static class Attributes
    {
        public const string Primary = "--attributes";
        public const string Description = "The columns the --operation sets, which decide the Update steps filtered on columns it fires. Comma-separated or repeatable";
    }

    internal static class Role
    {
        public const string Primary = "--role";
        public const string Alias = "-r";
        public const string Description = "Security role of the caller and the application user, by name. Repeatable; roles combine. Replaces XrmMockup:Permissions:Principals";
    }

    internal static class User
    {
        public const string Primary = "--user";
        public const string Description = "Check caller and application-user privileges against a Dataverse user's direct and team roles, by UPN or email";
    }

    internal static class CallerUser
    {
        public const string Primary = "--caller-user";
        public const string Description = "Dataverse user that app code impersonates through CallerId, by UPN or email";
    }

    internal static class DataverseUrl
    {
        public const string Primary = "--dataverse-url";
        public const string Alias = "-u";
        public const string Description = "Dataverse environment URL; overrides DataverseUrl in configuration";
    }

    internal static class TenantId
    {
        public const string Primary = "--tenant-id";
        public const string Description = "Microsoft Entra tenant ID; overrides DataverseTenantId in configuration";
    }

    internal static class CredentialType
    {
        public const string Primary = "--credential-type";
        public const string Alias = "-t";
        public const string Description = "Azure credential: browser (default), devicecode or azcli";
        public static readonly string[] AllowedValues = ["browser", "devicecode", "azcli"];
    }

    internal static class CallerRole
    {
        public const string Primary = "--caller-role";
        public const string Description = "Security role of the user that app code acts for by setting CallerId, by name. Repeatable";
    }

    internal static class Detail
    {
        public const string Primary = "--detail";
        public const string Alias = "-d";
        public const string Description = "How much of the text report to show: minimal shows only the privileges to change per role, compact adds the entry points that need them, normal shows what needs attention with its sources, detailed adds granted requirements and assumptions, full adds every source and call path. Text only; the other formats ignore it";
        public static readonly string[] AllowedValues = Enum.GetNames<Tool.Output.Detail>().Select(n => n.ToLowerInvariant()).ToArray();
    }

    internal static class Table
    {
        public const string Primary = "--table";
        public const string Description = "Only report requirements on these tables. Comma-separated or repeatable";
    }

    internal static class Privilege
    {
        public const string Primary = "--privilege";
        public const string Description = "Only report these privileges, such as Write or prvBulkDelete. Comma-separated or repeatable";
    }

    internal static class RunsAs
    {
        public const string Primary = "--runs-as";
        public const string Description = "Only report requirements of these identities: Caller, User, ApplicationUser, ImpersonatedCaller or System. Comma-separated or repeatable";
    }

    internal static class Basis
    {
        public const string Primary = "--basis";
        public const string Description = "Only report requirements with these bases: direct, execute-privilege, all-implementations, all-lookup-targets or filter-unknown. Comma-separated or repeatable";
    }

    internal static class NoRoles
    {
        public const string Primary = "--no-roles";
        public const string Description = "Only list what the code needs, without checking it against the roles in XrmMockup:Permissions:Principals and Users";
    }

    internal static class FailOnMissing
    {
        public const string Primary = "--fail-on-missing";
        public const string Description = "Exit with 1 when the roles don't grant a privilege the code needs, and with 2 when there are no roles to check against";
    }

    internal static class Strict
    {
        public const string Primary = "--strict";
        public const string Description = "Fail like --fail-on-missing, and also on unresolved operations, identities without roles and privileges that can't be checked";
    }
}
