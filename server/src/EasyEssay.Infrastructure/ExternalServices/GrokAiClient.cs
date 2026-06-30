using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EasyEssay.Application.Services;
using EasyEssay.Domain.ValueObjects;

namespace EasyEssay.Infrastructure.ExternalServices;

/// <summary>
/// OpenAI-compatible AI client (works with Grok/xAI, OpenAI, and any compatible API).
/// Groq AI client for essay analysis using OpenAI-compatible API.
/// </summary>
public class GrokAiClient : IAiClient
{
    private readonly HttpClient _http;

    public GrokAiClient(HttpClient? httpClient = null)
    {
        _http = httpClient ?? new HttpClient();
    }

    public async Task<AiReviewResult> AnalyzeAsync(
        string title, string content, List<RubricCategory>? rubric, string? essayType, string language)
    {
        var apiKey = Environment.GetEnvironmentVariable("XAI_API_KEY")
            ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY")
            ?? throw new InvalidOperationException("XAI_API_KEY não está configurada");

        var model = Environment.GetEnvironmentVariable("AI_MODEL") ?? "grok-2-latest";
        var baseUrl = Environment.GetEnvironmentVariable("OPENAI_BASE_URL") ?? "https://api.openai.com/v1";

        var hasCustomRubric = rubric is { Count: > 0 };
        essayType = string.IsNullOrEmpty(essayType) ? "argumentative" : essayType;

        var languageMap = new Dictionary<string, string>
        {
            ["pt-BR"] = "Portuguese (Português do Brasil)",
            ["en"] = "English",
            ["es"] = "Spanish",
            ["fr"] = "French"
        };
        var targetLangName = languageMap.GetValueOrDefault(language, "Portuguese (Português do Brasil)");

        // Build rubric instructions
        string rubricInstructions;
        var categoriesList = new List<string>();

        if (hasCustomRubric)
        {
            var sb = new StringBuilder("Evaluate based strictly on these CUSTOM categories:\n");
            foreach (var cat in rubric!)
            {
                var maxScore = cat.MaxScore > 0 ? cat.MaxScore : 200;
                sb.AppendLine($"- \"{cat.Name}\" (Max {maxScore} pts): {cat.Description}");
                categoriesList.Add(cat.Name);
            }
            rubricInstructions = sb.ToString();
        }
        else
        {
            rubricInstructions = """
                Evaluate based on these STANDARD categories (Max 200 pts each):
                - grammar (Grammar & Mechanics)
                - style (Style & Voice)
                - clarity (Clarity & Flow)
                - structure (Structure & Organization)
                - content (Content & Ideas)
                - research (Research & Evidence)
                """;
            categoriesList = new List<string> { "grammar", "style", "clarity", "structure", "content", "research" };
        }

        var systemPrompt = $$"""
            You are an expert writing tutor analyzing a(n) "{{essayType}}" essay.

            ADAPT YOUR FEEDBACK TO THE GENRE:
            - If "narrative" or "descriptive": Focus on imagery, storytelling, character development, and emotional impact.
            - If "argumentative" or "persuasive": Focus on thesis statement, logic, evidence, and rhetoric.
            - If "analytical" or "expository": Focus on clarity, objectivity, and depth of analysis.
            - If "reflective": Focus on personal insight and connection.

            LANGUAGE INSTRUCTIONS:
            - **All comments and feedback text MUST be in {{targetLangName}}.**
            - **JSON Keys and Category Names MUST remain in English (matching the rubric provided).**
            - Even if the essay is written in a different language, explain the corrections in {{targetLangName}}.

            MODERATION GUIDE:
            - Check for hate speech, explicit violence, etc. Set "isOffensive" to true if found.

            SCORING GUIDE:
            {{rubricInstructions}}

            CORRECTIONS GUIDE:
            - Identify specific issues relevant to the "{{essayType}}" genre.
            - "category" field in corrections must match one of: {{string.Join(", ", categoriesList)}}.
            - For 'exactQuote', copy the text exactly from the user input.

            OUTPUT JSON FORMAT:
            {
              "scores": [
                { "categoryName": "string (must match rubric)", "score": 0, "feedback": "short specific feedback string" }
              ],
              "isOffensive": false,
              "offenseReason": null,
              "corrections": [
                { "category": "string", "exactQuote": "string", "comment": "string" }
              ]
            }
            """;

        var userPrompt = $"Title: {title}\n\nEssay Content:\n{content}";

        // Build request
        var requestBody = new
        {
            model,
            temperature = 0.2,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            },
            response_format = new { type = "json_object" }
        };

        var json = JsonSerializer.Serialize(requestBody);
        var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl.TrimEnd('/')}/chat/completions")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync();
        var chatResponse = JsonSerializer.Deserialize<ChatCompletionResponse>(responseJson)
            ?? throw new InvalidOperationException("IA retornou resposta inválida");

        var responseContent = chatResponse.Choices?.FirstOrDefault()?.Message?.Content
            ?? throw new InvalidOperationException("IA retornou resposta vazia");

        var aiResp = JsonSerializer.Deserialize<AiJsonResponse>(responseContent)
            ?? throw new InvalidOperationException("Falha ao interpretar JSON da IA");

        // Map to AiReviewResult
        var result = new AiReviewResult
        {
            IsOffensive = aiResp.IsOffensive,
            OffenseReason = aiResp.OffenseReason
        };

        var totalScore = 0;

        if (hasCustomRubric)
        {
            var mappedScores = new List<RubricScore>();
            foreach (var s in aiResp.Scores ?? Enumerable.Empty<AiCategoryScore>())
            {
                var maxScore = 200;
                foreach (var r in rubric!)
                {
                    if (string.Equals(r.Name, s.CategoryName, StringComparison.OrdinalIgnoreCase))
                    {
                        if (r.MaxScore > 0) maxScore = r.MaxScore;
                        break;
                    }
                }
                var safeScore = Math.Clamp(s.Score, 0, maxScore);
                mappedScores.Add(new RubricScore
                {
                    CategoryName = s.CategoryName,
                    Score = safeScore,
                    MaxScore = maxScore,
                    Feedback = s.Feedback
                });
                totalScore += safeScore;
            }
            result.RubricScores = mappedScores;
        }
        else
        {
            var scoreMap = new Dictionary<string, int>();
            foreach (var s in aiResp.Scores ?? Enumerable.Empty<AiCategoryScore>())
            {
                var key = s.CategoryName.Split(' ')[0].ToLower();
                var safeScore = Math.Clamp(s.Score, 0, 200);
                scoreMap[key] = safeScore;
                totalScore += safeScore;
            }

            result.GrammarScore = scoreMap.GetValueOrDefault("grammar");
            result.StyleScore = scoreMap.GetValueOrDefault("style");
            result.ClarityScore = scoreMap.GetValueOrDefault("clarity");
            result.StructureScore = scoreMap.GetValueOrDefault("structure");
            result.ContentScore = scoreMap.GetValueOrDefault("content");
            result.ResearchScore = scoreMap.GetValueOrDefault("research");
        }

        result.OverallScore = result.IsOffensive ? 0 : totalScore;

        // Map corrections with exact text position finding
        foreach (var c in aiResp.Corrections ?? Enumerable.Empty<AiCorrectionJson>())
        {
            var byteIdx = content.IndexOf(c.ExactQuote, StringComparison.Ordinal);
            if (byteIdx == -1)
            {
                Console.WriteLine($"[Grok] Could not find exact quote: \"{c.ExactQuote}\"");
                continue;
            }

            var charIdx = content[..byteIdx].Length;
            var charLen = c.ExactQuote.Length;

            result.Corrections.Add(new CorrectionObject
            {
                Category = c.Category,
                SelectedText = c.ExactQuote,
                TextStartIndex = charIdx,
                TextEndIndex = charIdx + charLen,
                Comment = c.Comment
            });
        }

        return result;
    }

    // ====== JSON deserialization models ======

    private class ChatCompletionResponse
    {
        [JsonPropertyName("choices")] public List<Choice>? Choices { get; set; }
    }

    private class Choice
    {
        [JsonPropertyName("message")] public MessageContent? Message { get; set; }
    }

    private class MessageContent
    {
        [JsonPropertyName("content")] public string? Content { get; set; }
    }

    private class AiJsonResponse
    {
        [JsonPropertyName("scores")] public List<AiCategoryScore>? Scores { get; set; }
        [JsonPropertyName("isOffensive")] public bool IsOffensive { get; set; }
        [JsonPropertyName("offenseReason")] public string? OffenseReason { get; set; }
        [JsonPropertyName("corrections")] public List<AiCorrectionJson>? Corrections { get; set; }
    }

    private class AiCategoryScore
    {
        [JsonPropertyName("categoryName")] public string CategoryName { get; set; } = "";
        [JsonPropertyName("score")] public int Score { get; set; }
        [JsonPropertyName("feedback")] public string Feedback { get; set; } = "";
    }

    private class AiCorrectionJson
    {
        [JsonPropertyName("category")] public string Category { get; set; } = "";
        [JsonPropertyName("exactQuote")] public string ExactQuote { get; set; } = "";
        [JsonPropertyName("comment")] public string Comment { get; set; } = "";
    }
}
