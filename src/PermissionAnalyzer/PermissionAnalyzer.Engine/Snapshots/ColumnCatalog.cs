namespace XrmMockup.PermissionAnalyzer.Engine.Snapshots;

/// <summary>Presentation-only metadata, not extraction rules or evidence of record-level access.</summary>
internal sealed record ColumnDefinition(string LogicalName, string? DisplayName);
internal sealed record TableColumnCatalog(string Table, string? DisplayName, IReadOnlyList<ColumnDefinition> Columns);

