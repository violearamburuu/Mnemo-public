namespace Mnemo.Application.Importing;

public sealed record ImportReport(
    int Added,
    int Updated,
    int Unchanged,
    int Removed,
    int Subjects,
    IReadOnlyList<string> FailedFiles)
{
    public int TotalNotes => Added + Updated + Unchanged;

    public override string ToString() =>
        $"{Subjects} subjects, {TotalNotes} notes: {Added} added, {Updated} updated, "
        + $"{Unchanged} unchanged, {Removed} removed, {FailedFiles.Count} failed";
}
