using ViExPlanner.Core.Communication;

namespace ViExPlanner.DatabaseORM.Interface.Service;

public interface IImportService
{
    /// <summary>
    /// Stores what is new in the export (the rules are in <see cref="Core.Tools.ImportMerger"/>), adds the
    /// accounts money.db has not seen yet, and records the import. All of it is saved at once, or nothing is.
    /// </summary>
    Task<ImportResult> ImportAsync(BankExport export, DateTime importedAt);

    /// <summary>Every import, newest first.</summary>
    Task<List<ImportRecord>> GetImportsAsync();
}
