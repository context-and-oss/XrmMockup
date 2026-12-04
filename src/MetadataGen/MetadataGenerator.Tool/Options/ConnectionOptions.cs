using System.CommandLine;
using System.CommandLine.Parsing;

namespace XrmMockup.MetadataGenerator.Tool.Options;

/// <summary>
/// Connection options forwarded to DataverseConnection through configuration.
/// </summary>
internal sealed class ConnectionOptions
{
    public Option<string?> DataverseUrl { get; } = new(CliOptions.DataverseUrl.Primary, CliOptions.DataverseUrl.Alias)
    {
        Description = CliOptions.DataverseUrl.Description,
        Arity = ArgumentArity.ZeroOrOne
    };

    // Validated and normalised here so an unknown value fails at parse time with the valid values
    // listed, instead of surfacing later as a connection failure.
    public Option<string?> CredentialType { get; } = new(CliOptions.CredentialType.Primary, CliOptions.CredentialType.Alias)
    {
        Description = CliOptions.CredentialType.Description,
        Arity = ArgumentArity.ExactlyOne,
        HelpName = CliOptions.CredentialType.HelpName,
        CustomParser = result =>
        {
            var value = result.Tokens.Count == 1 ? result.Tokens[0].Value.Trim() : string.Empty;
            var match = Array.Find(
                CliOptions.CredentialType.AllowedValues,
                allowed => string.Equals(allowed, value, StringComparison.OrdinalIgnoreCase));

            if (match is null)
            {
                result.AddError(
                    $"'{value}' is not a valid {CliOptions.CredentialType.Primary}. " +
                    $"Valid values: {string.Join(", ", CliOptions.CredentialType.AllowedValues)}.");
                return null;
            }

            return match;
        }
    };

    public Option<string?> TenantId { get; } = new(CliOptions.TenantId.Primary)
    {
        Description = CliOptions.TenantId.Description,
        Arity = ArgumentArity.ExactlyOne
    };

    public ConfigurationOverrides GetOverrides(ParseResult parseResult)
    {
        // DataverseConnection owns connection defaults and validation. Only explicit CLI
        // values are added as the highest-precedence configuration source.
        var overrides = new Dictionary<string, string?>();
        AddOverride(CliOptions.DataverseUrl.ConfigurationKey, parseResult.GetValue(DataverseUrl));
        AddOverride(CliOptions.CredentialType.ConfigurationKey, parseResult.GetValue(CredentialType));
        AddOverride(CliOptions.TenantId.ConfigurationKey, parseResult.GetValue(TenantId));
        return new ConfigurationOverrides(overrides);

        void AddOverride(string key, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
                overrides[key] = value;
        }
    }
}
