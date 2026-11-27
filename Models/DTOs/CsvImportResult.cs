#nullable enable

namespace DemoCrm.Models.DTOs;

/// <summary>
/// Summary returned by a CSV import so the UI can report imported versus
/// skipped rows and the reasons for the skips.
/// </summary>
public sealed class CsvImportResult
{
    private readonly List<string> _errors = new();

    public int TotalRows { get; set; }

    public int ImportedCount { get; private set; }

    public int SkippedCount { get; private set; }

    public IReadOnlyList<string> Errors => _errors;

    public void MarkImported() => ImportedCount++;

    public void MarkSkipped(string reason)
    {
        SkippedCount++;
        AddError(reason);
    }

    public void AddError(string message)
    {
        // Keep the alert readable even for a badly formed large file.
        if (_errors.Count < 25)
        {
            _errors.Add(message);
        }
    }
}
