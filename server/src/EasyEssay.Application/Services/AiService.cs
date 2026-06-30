using EasyEssay.Application.Interfaces;
using EasyEssay.Domain.Entities;
using EasyEssay.Domain.ValueObjects;

namespace EasyEssay.Application.Services;

public class AiReviewResult
{
    public int GrammarScore { get; set; }
    public int StyleScore { get; set; }
    public int ClarityScore { get; set; }
    public int StructureScore { get; set; }
    public int ContentScore { get; set; }
    public int ResearchScore { get; set; }
    public int OverallScore { get; set; }
    public List<RubricScore> RubricScores { get; set; } = new();
    public List<CorrectionObject> Corrections { get; set; } = new();
    public bool IsOffensive { get; set; }
    public string? OffenseReason { get; set; }
}

public class BatchStats { public int Total, Success, Failed, Skipped; }

public interface IAiClient
{
    Task<AiReviewResult> AnalyzeAsync(string title, string content, List<RubricCategory>? rubric, string? essayType, string language);
}

public class AiService
{
    private readonly IEssayRepository _essayRepo;
    private readonly IReviewRepository _reviewRepo;
    private readonly IAiClient? _aiClient;
    private readonly IUnitOfWork _unitOfWork;

    public AiService(IEssayRepository essayRepo, IReviewRepository reviewRepo, IUnitOfWork unitOfWork, IAiClient? aiClient = null)
    { _essayRepo = essayRepo; _reviewRepo = reviewRepo; _unitOfWork = unitOfWork; _aiClient = aiClient; }

    public async Task AnalyzeEssayAsync(string essayId, string language)
    {
        var enriched = await _essayRepo.GetByIdAsync(essayId);
        if (enriched == null) throw new KeyNotFoundException("ESSAY_NOT_FOUND");
        var essay = enriched.Essay;

        var useReal = Environment.GetEnvironmentVariable("USE_REAL_AI") == "true";
        AiReviewResult result;
        if (useReal && _aiClient != null)
        {
            try { result = await _aiClient.AnalyzeAsync(essay.Title, essay.Content, essay.Rubric, essay.EssayType, language); }
            catch { result = GetMockData(); }
        }
        else result = GetMockData();

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            string comment = result.IsOffensive
                ? $"⚠️ CONTEÚDO SINALIZADO: Esta redação foi identificada como ofensiva.\n\nMotivo: {result.OffenseReason ?? "Violação de diretrizes."}"
                : "Análise automática da IA.";

            var existing = await _reviewRepo.GetByEssayAndReviewerAsync(essayId, "AI");
            if (existing != null)
            {
                existing.GrammarScore = result.GrammarScore; existing.StyleScore = result.StyleScore;
                existing.ClarityScore = result.ClarityScore; existing.StructureScore = result.StructureScore;
                existing.ContentScore = result.ContentScore; existing.ResearchScore = result.ResearchScore;
                existing.OverallScore = result.OverallScore; existing.Corrections = result.Corrections;
                existing.ReviewComment = comment; existing.IsSubmitted = true;
                existing.UpdatedAt = DateTimeOffset.UtcNow;
                if (result.RubricScores.Count > 0) existing.RubricScores = result.RubricScores;
                await _reviewRepo.UpdateAsync(existing);
            }
            else
            {
                await _reviewRepo.CreateAsync(new PeerReview
                {
                    EssayId = essayId, ReviewerId = "AI",
                    GrammarScore = result.GrammarScore, StyleScore = result.StyleScore,
                    ClarityScore = result.ClarityScore, StructureScore = result.StructureScore,
                    ContentScore = result.ContentScore, ResearchScore = result.ResearchScore,
                    OverallScore = result.OverallScore, RubricScores = result.RubricScores,
                    Corrections = result.Corrections, ReviewComment = comment, IsSubmitted = true
                });
            }

            var stats = await _reviewRepo.GetEssayStatsAsync(essayId);
            await _essayRepo.UpdateEssayStatsAsync(essayId, stats.Count, stats.Average);
            await _essayRepo.UpdateAsync(essayId, null, null, null, result.IsOffensive ? false : true, null, true, null, null);
            await _unitOfWork.CommitTransactionAsync();
        }
        catch { await _unitOfWork.RollbackTransactionAsync(); throw; }
    }

    public async Task<BatchStats> BatchAnalyzeAsync()
    {
        var essays = await _essayRepo.GetAllAsync(new EssayFilter { IsPublic = true, Limit = 10000 });
        var stats = new BatchStats { Total = essays.Count };
        foreach (var e in essays)
        {
            var existing = await _reviewRepo.GetByEssayAndReviewerAsync(e.Essay.Id, "AI");
            if (existing != null) { stats.Skipped++; continue; }
            try { await AnalyzeEssayAsync(e.Essay.Id, "pt-BR"); stats.Success++; }
            catch { stats.Failed++; }
        }
        return stats;
    }

    private static AiReviewResult GetMockData() => new()
    {
        GrammarScore = 85, StyleScore = 90, ClarityScore = 80, StructureScore = 85,
        ContentScore = 90, ResearchScore = 80, OverallScore = 510,
        Corrections = new() { new() { Category = "grammar", SelectedText = "mock", TextStartIndex = 0, TextEndIndex = 4, Comment = "Correção simulada." } }
    };
}
