namespace XrmMockup.PermissionAnalyzer.Engine;

/// <summary>
/// An error in the input, such as a missing file. Reported without a stack trace.
/// </summary>
internal sealed class AnalysisInputException(string message) : Exception(message);
