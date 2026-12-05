using MineIT.SubstanceSystem.Content;
using MineIT.SubstanceSystem.Contracts;
using MineIT.SubstanceSystem.State;

namespace MineIT.SubstanceSystem;

public interface ISubstanceCandidateSelector
{
    SubstanceCategoryDefinition Select(
        IReadOnlyList<SubstanceCategoryDefinition> candidates,
        ulong deterministicSeed);
}

public interface ISubstanceSystem
{
    SubstanceCatalog Catalog { get; }
    ScanSubstancesResult Scan(SubstanceLedger ledger, ScanSubstancesRequest request);
    SurveySubstanceResult Survey(SubstanceLedger ledger, SurveySubstanceRequest request);
    AnalyzeSubstanceResult Analyze(SubstanceLedger ledger, AnalyzeSubstanceRequest request);
    ProcessSubstanceResult Process(SubstanceLedger ledger, ProcessSubstanceRequest request);
    BootstrapAnalyzedSubstanceResult BootstrapAnalyzed(SubstanceLedger ledger, BootstrapAnalyzedSubstanceRequest request);
    SubstanceQueryResult GetSnapshot(SubstanceLedger ledger, SubstanceQuery query);
}
