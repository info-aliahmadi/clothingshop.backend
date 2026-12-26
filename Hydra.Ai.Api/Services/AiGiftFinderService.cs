using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Hydra.Ai.Core.Interfaces;
using Hydra.Ai.Core.Models;
using Hydra.Common.Core.Interfaces;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.GeneralModels;
using Hydra.Product.Core.Interfaces;
using Hydra.Product.Core.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hydra.Ai.Api.Services
{
    public class AiGiftFinderService : IAiGiftFinderService
    {
        private readonly ILlmClient _llmClient;
        private readonly IProductService _productService;
        private readonly IProductAttributeService _productAttributeService;
        private readonly ISearchTermService _searchTermService;
        private readonly IMemoryCache _cache;
        private readonly IAiSettingService _aiSettingService;
        private readonly ILogger<AiGiftFinderService> _logger;

        private static readonly JsonSerializerOptions PromptJsonOptions = new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            PropertyNameCaseInsensitive = true
        };

        private static readonly Dictionary<string, (int MinMonths, int MaxMonths, string LabelEn, string LabelFa, string LabelAr)> AgeMap = new(StringComparer.OrdinalIgnoreCase)
        {
            ["0-12m"] = (0, 12, "0 to 12 months", "۰ تا ۱۲ ماه", "0 إلى 12 شهراً"),
            ["1-2y"] = (12, 24, "1 to 2 years", "۱ تا ۲ سال", "1 إلى 2 سنة"),
            ["2-3y"] = (24, 36, "2 to 3 years", "۲ تا ۳ سال", "2 إلى 3 سنوات"),
            ["3-5y"] = (36, 60, "3 to 5 years", "۳ تا ۵ سال", "3 إلى 5 سنوات"),
            ["5-8y"] = (60, 96, "5 to 8 years", "۵ تا ۸ سال", "5 إلى 8 سنوات"),
            ["8-12y"] = (96, 144, "8 to 12 years", "۸ تا ۱۲ سال", "8 إلى 12 سنة"),
            ["12y+"] = (144, 240, "12+ years", "۱۲ سال به بالا", "12+ سنة")
        };

        // Mirrors the seeded AttributeType.Style catalog (ProductAttributeConfiguration) and is only
        // used when the store has no published Style attributes to match against.
        private static readonly List<ProductAttributeModel> DefaultStyleAttributes = new()
        {
            new() { Key = "casual", DisplayName = "غیررسمی", Description = "Casual everyday looks", AttributeType = AttributeType.Style },
            new() { Key = "formal", DisplayName = "رسمی", Description = "Formal and dressy outfits", AttributeType = AttributeType.Style },
            new() { Key = "sporty", DisplayName = "ورزشی", Description = "Sport and activewear", AttributeType = AttributeType.Style },
            new() { Key = "vintage", DisplayName = "وینتیج", Description = "Vintage-inspired pieces", AttributeType = AttributeType.Style },
            new() { Key = "bohemian", DisplayName = "بوهمی", Description = "Bohemian relaxed looks", AttributeType = AttributeType.Style }
        };

        public AiGiftFinderService(
            ILlmClient llmClient,
            IProductService productService,
            IProductAttributeService productAttributeService,
            ISearchTermService searchTermService,
            IMemoryCache cache,
            IAiSettingService aiSettingService,
            ILogger<AiGiftFinderService> logger)
        {
            _llmClient = llmClient;
            _productService = productService;
            _productAttributeService = productAttributeService;
            _searchTermService = searchTermService;
            _cache = cache;
            _aiSettingService = aiSettingService;
            _logger = logger;
        }

        public async Task<Result<GiftFinderResponse>> FindGiftsAsync(GiftFinderRequest request, CancellationToken cancellationToken = default)
        {
            var result = new Result<GiftFinderResponse>
            {
                Data = new GiftFinderResponse()
            };

            var queryText = (request.Query ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(queryText))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "Please describe the clothing you are looking for.";
                return result;
            }

            // Input boundary: clamp query to 250 chars to prevent prompt injection context-stuffing
            if (queryText.Length > 250)
            {
                queryText = queryText[..250].Trim();
            }

            var take = Math.Clamp(request.Take <= 0 ? 6 : request.Take, 1, 12);
            var settings = _aiSettingService.GetCurrentSettings();

            // Step 0: Check response cache for identical recent searches
            string? cacheKey = null;
            if (settings.EnableResponseCache)
            {
                cacheKey = GenerateCacheKey(queryText, request, take);
                if (_cache.TryGetValue(cacheKey, out GiftFinderResponse? cachedData) && cachedData != null)
                {
                    _logger.LogInformation("Returning cached AI clothing recommendations for query '{Query}' [Key: {CacheKey}]", queryText, cacheKey);
                    result.Data = cachedData;

                    try
                    {
                        await _searchTermService.RecordSearchAsync(queryText, result.Data.Items.Count, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to record search term for cached query '{Query}'", queryText);
                    }

                    return result;
                }
            }

            // Step 1: Extract intent and criteria using LLM
            var parsed = await ExtractIntentAsync(queryText, request, cancellationToken);
            result.Data.Criteria = parsed;

            // Step 2: Query products based on parsed criteria
            var candidates = await FetchCandidateProductsAsync(parsed, request, cancellationToken);

            if (candidates.Count == 0)
            {
                // Fallback: search by raw query input or general published products
                candidates = await FetchFallbackProductsAsync(queryText, parsed, cancellationToken);
            }

            // Step 3: LLM personalized ranking & reasoning
            if (candidates.Count > 0)
            {
                var ranked = await RankAndExplainRecommendationsAsync(queryText, parsed, candidates, take, request.Language, cancellationToken);
                result.Data.Items = ranked.Items;
                result.Data.AiSummary = ranked.Summary;
            }
            else
            {
                result.Data.AiSummary = GetNoResultsSummary(parsed.AgeRangeLabel, request.Language);
            }

            // Save to cache if enabled and valid recommendations were found
            if (settings.EnableResponseCache && cacheKey != null && result.Data.Items.Count > 0)
            {
                var duration = TimeSpan.FromMinutes(Math.Max(15, settings.CacheDurationMinutes));
                _cache.Set(cacheKey, result.Data, duration);
                _logger.LogInformation("Cached AI clothing recommendations for query '{Query}' for {Minutes} minutes [Key: {CacheKey}]", queryText, duration.TotalMinutes, cacheKey);
            }

            // Step 4: Record search analytics into SearchTerm table
            try
            {
                await _searchTermService.RecordSearchAsync(queryText, result.Data.Items.Count, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to record search term for query '{Query}'", queryText);
            }

            return result;
        }

        private static string GenerateCacheKey(string queryText, GiftFinderRequest request, int take)
        {
            var q = queryText.ToLowerInvariant();
            var age = (request.AgeRangeKey ?? string.Empty).Trim().ToLowerInvariant();
            var months = request.ChildAgeMonths?.ToString() ?? string.Empty;
            var lang = (request.Language ?? "auto").Trim().ToLowerInvariant();
            var minP = request.MinPrice?.ToString() ?? string.Empty;
            var maxP = request.MaxPrice?.ToString() ?? string.Empty;

            var growth = request.PreferredGrowthAreaKeys != null
                ? string.Join(",", request.PreferredGrowthAreaKeys.Select(k => k.Trim().ToLowerInvariant()).OrderBy(k => k))
                : string.Empty;

            var categories = request.PreferredCategoryIds != null
                ? string.Join(",", request.PreferredCategoryIds.OrderBy(c => c))
                : string.Empty;

            var rawKey = $"{q}|{age}|{months}|{growth}|{categories}|{minP}|{maxP}|{lang}|{take}";

            using var sha = SHA256.Create();
            var hashBytes = sha.ComputeHash(Encoding.UTF8.GetBytes(rawKey));
            var hash = Convert.ToHexString(hashBytes).ToLowerInvariant()[..24];
            return $"ai:giftfinder:{hash}";
        }

        private async Task<ExtractedCriteria> ExtractIntentAsync(string query, GiftFinderRequest request, CancellationToken cancellationToken)
        {
            var storeAttributes = GetStoreAttributes();
            var growthAttributes = storeAttributes
                .Where(a => a.AttributeType == AttributeType.Style)
                .OrderBy(a => a.DisplayOrder)
                .ToList();
            if (growthAttributes.Count == 0)
            {
                growthAttributes = DefaultStyleAttributes;
            }

            var ageAttributes = storeAttributes
                .Where(a => a.AttributeType == AttributeType.AgeRange)
                .OrderBy(a => a.DisplayOrder)
                .ToList();

            var growthContext = string.Join("\n", growthAttributes.Select(a =>
                $"- key: \"{a.Key}\", displayName: \"{a.DisplayName}\"{(string.IsNullOrWhiteSpace(a.Description) ? "" : $", description: \"{a.Description}\"")}"));

            var ageKeysContext = ageAttributes.Count > 0
                ? string.Join(", ", ageAttributes.Select(a => $"\"{a.Key}\""))
                : @"""0-12m"", ""1-2y"", ""2-3y"", ""3-5y"", ""5-8y"", ""8-12y"", ""12y+""";

            var occasionAttributes = storeAttributes.Where(a => a.AttributeType == AttributeType.Occasion).OrderBy(a => a.DisplayOrder).ToList();
            var occasionContext = occasionAttributes.Count > 0
                ? string.Join("\n", occasionAttributes.Select(a => $"- key: \"{a.Key}\", displayName: \"{a.DisplayName}\""))
                : "- key: \"occasion-casual\", displayName: \"روزمره\"\n- key: \"occasion-formal\", displayName: \"رسمی\"\n- key: \"occasion-party\", displayName: \"مهمانی\"\n- key: \"occasion-work\", displayName: \"اداری\"";

            var genderAttributes = storeAttributes.Where(a => a.AttributeType == AttributeType.Gender).OrderBy(a => a.DisplayOrder).ToList();
            var genderContext = genderAttributes.Count > 0
                ? string.Join(", ", genderAttributes.Select(a => $"\"{a.Key}\" ({a.DisplayName})"))
                : @"""gender-men"" (مردان), ""gender-women"" (زنان), ""gender-unisex"" (همه)";

            var systemPrompt = $@"You are an expert personal fashion stylist and clothing recommendation assistant for 'ClothShop', a premium clothing store.
Analyze the user's clothing shopping query (which can be in English, Persian/Farsi, or Arabic).

Store's Defined Style Attributes (AttributeType.Style):
{growthContext}

Store's Defined Occasion Attributes (AttributeType.Occasion):
{occasionContext}

Store's Defined Gender Attributes (AttributeType.Gender):
{genderContext}

Allowed Kids Clothing Size Keys (AttributeType.AgeRange, sizes by age):
{ageKeysContext}

Extract structured search criteria as a clean JSON object with this exact schema:
{{
  ""ageRangeKey"": ""0-12m"" | ""1-2y"" | ""2-3y"" | ""3-5y"" | ""5-8y"" | ""8-12y"" | ""12y+"" | null,
  ""styleKeys"": [""key from Store's Defined Style Attributes""],
  ""occasionKeys"": [""key from Store's Defined Occasion Attributes""],
  ""genderKey"": ""key from Store's Defined Gender Attributes"" | null,
  ""sizeKey"": ""xs"" | ""s"" | ""m"" | ""l"" | ""xl"" | ""2xl"" | ""3xl"" | null,
  ""keywords"": [""english keyword"", ""farsi keyword""],
  ""fitNotes"": [""fit or care note, e.g. 'runs small, size up'""],
  ""minPrice"": number or null,
  ""maxPrice"": number or null,
  ""detectedLanguage"": ""fa"" | ""en"" | ""ar""
}}

Rules:
- ageRangeKey is ONLY for children's clothing, using the kids size keys above. If the query is about adult clothing, set ageRangeKey to null and use sizeKey instead.
- If an age is mentioned in months or years, map strictly to the best matching kids size key.
- sizeKey is the adult garment size (XS to 3XL). Map Persian size words too: خیلی کوچک=xs, کوچک=s, متوسط=m, بزرگ=l, خیلی بزرگ=xl. Leave null if no size is mentioned.
- For styleKeys, select 1 to 3 keys strictly from the Store's Defined Style Attributes list above.
- For occasionKeys, select 0 to 2 keys strictly from the Store's Defined Occasion Attributes list above.
- genderKey must be one of the Store's Defined Gender Attributes, or null when the query does not specify who the clothing is for.
- keywords should name the garment type and notable traits (fabric, color, season, pattern), in both the query's language and English.
- Capture fabric, season, fit or care constraints mentioned by the user as fitNotes (in the query's language).
- Output ONLY valid JSON, with no markdown code fences or explanatory text.";

            var preferredGrowthNote = request.PreferredGrowthAreaKeys?.Count > 0
                ? string.Join(", ", request.PreferredGrowthAreaKeys)
                : "none";
            var userPrompt = $"User query: \"{query}\"\nExplicit kids size key (ageRangeKey): {request.AgeRangeKey ?? "none"}\nExplicit wearer age in months: {(request.ChildAgeMonths.HasValue ? request.ChildAgeMonths.Value.ToString() : "none")}\nExplicit style keys: {preferredGrowthNote}\nExplicit min price: {request.MinPrice}\nExplicit max price: {request.MaxPrice}";

            var parsed = await _llmClient.CompleteJsonAsync<IntentExtractionDto>(systemPrompt, userPrompt, cancellationToken);

            var criteria = new ExtractedCriteria();

            var resolvedAgeKey = !string.IsNullOrWhiteSpace(request.AgeRangeKey)
                ? request.AgeRangeKey.Trim()
                : (parsed != null
                    ? MapAgeKey(parsed.AgeRangeKey, request.ChildAgeMonths, ageAttributes)
                    : DeriveAgeKeyFromMonths(request.ChildAgeMonths) ?? DeriveAgeKeyFromText(query));

            criteria.AgeRangeKey = resolvedAgeKey;
            criteria.AgeRangeLabel = GetLocalizedAgeLabel(resolvedAgeKey, request.Language, query, ageAttributes);

            // Resolve GrowthAreas against store's AttributeType.Style attributes
            var requestedGrowthKeys = new List<string>();
            if (request.PreferredGrowthAreaKeys?.Count > 0)
            {
                requestedGrowthKeys.AddRange(request.PreferredGrowthAreaKeys.Where(k => !string.IsNullOrWhiteSpace(k)));
            }
            if (parsed?.StyleKeys?.Count > 0)
            {
                requestedGrowthKeys.AddRange(parsed.StyleKeys.Where(k => !string.IsNullOrWhiteSpace(k)));
            }
            if (parsed?.GrowthAreaKeys?.Count > 0)
            {
                requestedGrowthKeys.AddRange(parsed.GrowthAreaKeys.Where(k => !string.IsNullOrWhiteSpace(k)));
            }
            if (parsed?.GrowthAreas?.Count > 0)
            {
                requestedGrowthKeys.AddRange(parsed.GrowthAreas.Where(k => !string.IsNullOrWhiteSpace(k)));
            }

            var matchedGrowthAttrs = MatchGrowthAreaAttributes(requestedGrowthKeys, growthAttributes);
            criteria.GrowthAreaAttributes = matchedGrowthAttrs.Select(ToDisplayModel).ToList();
            criteria.GrowthAreaKeys = matchedGrowthAttrs.Select(a => a.Key).ToList();
            criteria.GrowthAreas = matchedGrowthAttrs.Select(a => a.DisplayName).ToList();

            if (parsed != null)
            {
                criteria.Keywords = parsed.Keywords ?? new List<string>();
                criteria.SafetyAdvisories = parsed.FitNotes ?? parsed.SafetyAdvisories ?? new List<string>();
                criteria.MinPrice = request.MinPrice ?? parsed.MinPrice;
                criteria.MaxPrice = request.MaxPrice ?? parsed.MaxPrice;
            }
            else
            {
                criteria.MinPrice = request.MinPrice;
                criteria.MaxPrice = request.MaxPrice;
                criteria.Keywords = new List<string> { query };
            }

            return criteria;
        }

        private async Task<List<ProductDisplayModel>> FetchCandidateProductsAsync(
            ExtractedCriteria criteria,
            GiftFinderRequest request,
            CancellationToken cancellationToken)
        {
            var filter = new ProductFilterDisplayModel
            {
                PageIndex = 1,
                PageSize = 36,
                HasStockQuantity = true,
                FromSellUnitPrice = criteria.MinPrice,
                ToSellUnitPrice = criteria.MaxPrice,
                CategoryIds = request.PreferredCategoryIds
            };

            if (!string.IsNullOrEmpty(criteria.AgeRangeKey))
            {
                filter.AttributeKeys = new List<string> { criteria.AgeRangeKey };
            }
            else if (criteria.GrowthAreaKeys.Count > 0)
            {
                filter.AttributeKeys = criteria.GrowthAreaKeys;
            }

            var queryResult = await _productService.GetPublishedProducts(filter);
            var items = queryResult.Succeeded && queryResult.Data != null
                ? queryResult.Data.Items ?? new List<ProductDisplayModel>()
                : new List<ProductDisplayModel>();

            if (items.Count > 0 && criteria.GrowthAreaKeys.Count > 0)
            {
                var targetGrowthKeys = new HashSet<string>(criteria.GrowthAreaKeys, StringComparer.OrdinalIgnoreCase);
                items = items
                    .OrderByDescending(p => (p.Attributes ?? []).Count(a =>
                        a.AttributeType == AttributeType.Style && targetGrowthKeys.Contains(a.Key)))
                    .ThenByDescending(p => p.ApprovedTotalReviews > 0 ? (double)p.ApprovedRatingSum / p.ApprovedTotalReviews : 0)
                    .ToList();
            }

            return items;
        }

        private async Task<List<ProductDisplayModel>> FetchFallbackProductsAsync(
            string query,
            ExtractedCriteria criteria,
            CancellationToken cancellationToken)
        {
            // Try matching by Style attribute keys before broadening to keywords
            if (criteria.GrowthAreaKeys.Count > 0)
            {
                var growthFilter = new ProductFilterDisplayModel
                {
                    PageIndex = 1,
                    PageSize = 16,
                    AttributeKeys = criteria.GrowthAreaKeys,
                    HasStockQuantity = true,
                    FromSellUnitPrice = criteria.MinPrice,
                    ToSellUnitPrice = criteria.MaxPrice
                };
                var growthResult = await _productService.GetPublishedProducts(growthFilter);
                if (growthResult.Succeeded && growthResult.Data?.Items?.Count > 0)
                {
                    return growthResult.Data.Items;
                }
            }

            // Broaden search: remove age key constraint, search by keyword or most popular
            var keyword = criteria.Keywords.FirstOrDefault() ?? query;
            var filter = new ProductFilterDisplayModel
            {
                PageIndex = 1,
                PageSize = 16,
                SearchInput = keyword.Length > 2 ? keyword : null,
                HasStockQuantity = true,
                FromSellUnitPrice = criteria.MinPrice,
                ToSellUnitPrice = criteria.MaxPrice
            };

            var queryResult = await _productService.GetPublishedProducts(filter);
            if (queryResult.Succeeded && queryResult.Data?.Items?.Count > 0)
            {
                return queryResult.Data.Items;
            }

            // Final fallback: any published in-stock items
            var generalFilter = new ProductFilterDisplayModel
            {
                PageIndex = 1,
                PageSize = 12,
                HasStockQuantity = true
            };
            var generalResult = await _productService.GetPublishedProducts(generalFilter);
            return generalResult.Data?.Items ?? new List<ProductDisplayModel>();
        }

        private async Task<(List<GiftFinderProductItem> Items, string Summary)> RankAndExplainRecommendationsAsync(
            string userQuery,
            ExtractedCriteria criteria,
            List<ProductDisplayModel> candidates,
            int take,
            string? requestedLanguage,
            CancellationToken cancellationToken)
        {
            var isFa = IsPersian(requestedLanguage, userQuery);
            var isAr = !isFa && (requestedLanguage ?? string.Empty).StartsWith("ar", StringComparison.OrdinalIgnoreCase);

            // Prepare condensed product summary for LLM context
            var productContext = candidates.Take(12).Select(p => new
            {
                p.Id,
                p.Name,
                p.ShortDescription,
                Categories = p.Categories?.Select(c => c.Name).ToList(),
                Attributes = p.Attributes?.Select(a => $"{a.AttributeType}: {a.DisplayName}").ToList(),
                Keywords = p.MetaKeywords
            }).ToList();

            var growthAreasText = criteria.GrowthAreas.Count > 0
                ? string.Join(", ", criteria.GrowthAreas)
                : "General";

            var replyLang = isFa ? "Persian (Farsi)" : (isAr ? "Arabic" : "English");

            var systemPrompt = $@"You are a warm, knowledgeable fashion stylist for ClothShop, a clothing store.
The user asked for: ""{userQuery}"".
Extracted Size: {criteria.AgeRangeLabel ?? criteria.AgeRangeKey ?? "not specified"}.
Target Styles: {growthAreasText}.
Language to reply in: {replyLang}.

From the provided product catalog, pick the best {take} matching garments and give a concrete reason for each, covering fit, fabric, color and how well it suits the requested occasion. Prefer items that match the requested size, style and gender; skip items that clearly contradict them.

Return JSON in this format:
{{
  ""summary"": ""Warm 1-2 sentence introduction in the requested language explaining why these pieces were selected."",
  ""recommendations"": [
    {{
      ""productId"": 123,
      ""matchScore"": 0.95,
      ""reason"": ""Explanation of style, fit, fabric and occasion matching tailored to this query."",
      ""highlights"": [""Badge 1"", ""Badge 2""]
    }}
  ]
}}
Output strictly valid JSON.";

            var userPrompt = $"User Query: \"{userQuery}\"\nProducts available:\n{JsonSerializer.Serialize(productContext, PromptJsonOptions)}";

            var rankingResult = await _llmClient.CompleteJsonAsync<RankingResponseDto>(systemPrompt, userPrompt, cancellationToken);

            var items = new List<GiftFinderProductItem>();
            var candidateMap = candidates.ToDictionary(c => c.Id);

            if (rankingResult?.Recommendations != null && rankingResult.Recommendations.Count > 0)
            {
                foreach (var rec in rankingResult.Recommendations)
                {
                    if (candidateMap.TryGetValue(rec.ProductId, out var prod))
                    {
                        items.Add(new GiftFinderProductItem
                        {
                            Product = prod,
                            MatchScore = Math.Clamp(rec.MatchScore, 0.5, 1.0),
                            RecommendationReason = rec.Reason,
                            Highlights = rec.Highlights ?? new List<string>()
                        });
                    }
                }
            }

            // If LLM returned fewer items than needed, fill from candidates
            if (items.Count == 0)
            {
                foreach (var prod in candidates.Take(take))
                {
                    items.Add(new GiftFinderProductItem
                    {
                        Product = prod,
                        MatchScore = 0.85,
                        RecommendationReason = isFa
                            ? $"این مدل برای {criteria.AgeRangeLabel ?? "سبک انتخابی شما"} بسیار مناسب است و از جنس و فیت مطلوبی برخوردار است."
                            : $"A well-made piece well-suited for {criteria.AgeRangeLabel ?? "this style"}.",
                        Highlights = new List<string> { criteria.AgeRangeLabel ?? "Good Fit", "Quality Fabric" }
                    });
                }
            }

            var summary = rankingResult?.Summary;
            if (string.IsNullOrWhiteSpace(summary))
            {
                summary = isFa
                    ? $"با توجه به درخواست شما برای {criteria.AgeRangeLabel ?? "سبک مورد نظر"}، بهترین گزینه‌های کلات‌شاپ پیشنهاد می‌شوند:"
                    : $"Based on your criteria for {criteria.AgeRangeLabel ?? "your style"}, here are our top recommendations from ClothShop:";
            }

            return (items.Take(take).ToList(), summary);
        }

        private List<ProductAttributeModel> GetStoreAttributes()
        {
            try
            {
                var res = _productAttributeService.GetPublishedAttributeByAttributeTypesList(new[]
                {
                    AttributeType.AgeRange,
                    AttributeType.Size,
                    AttributeType.Style,
                    AttributeType.Occasion,
                    AttributeType.Gender
                });
                return res.Succeeded && res.Data != null ? res.Data : new List<ProductAttributeModel>();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to load store attributes for AI clothing recommendations");
                return new List<ProductAttributeModel>();
            }
        }

        private static List<ProductAttributeModel> MatchGrowthAreaAttributes(
            IEnumerable<string> requested,
            List<ProductAttributeModel> available)
        {
            var matched = new List<ProductAttributeModel>();
            var requestedList = requested.Select(r => r.Trim()).Where(r => !string.IsNullOrEmpty(r)).ToList();

            foreach (var req in requestedList)
            {
                var found = available.FirstOrDefault(a =>
                    string.Equals(a.Key, req, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(a.DisplayName, req, StringComparison.OrdinalIgnoreCase) ||
                    (a.DisplayName != null && a.DisplayName.Contains(req, StringComparison.OrdinalIgnoreCase)) ||
                    (a.Description != null && a.Description.Contains(req, StringComparison.OrdinalIgnoreCase)));

                if (found != null && !matched.Any(m => m.Key.Equals(found.Key, StringComparison.OrdinalIgnoreCase)))
                {
                    matched.Add(found);
                }
            }

            return matched;
        }

        private static ProductAttributeDisplayModel ToDisplayModel(ProductAttributeModel model)
        {
            return new ProductAttributeDisplayModel
            {
                Id = model.Id,
                Key = model.Key,
                DisplayName = model.DisplayName,
                AttributeType = model.AttributeType,
                Description = model.Description,
                DisplayOrder = model.DisplayOrder,
                ImagePreview = model.ImagePreview
            };
        }

        private static string GetNoResultsSummary(string? ageLabel, string? lang)
        {
            var isFa = (lang ?? string.Empty).StartsWith("fa", StringComparison.OrdinalIgnoreCase) || lang == "auto";
            return isFa
                ? $"متأسفانه در حال حاضر محصول کاملاً منطبق با مشخصات {(ageLabel != null ? $"«{ageLabel}»" : "")} در انبار موجود نیست، اما می‌توانید سایر دسته‌بندی‌های کلات‌شاپ را بررسی فرمایید."
                : $"We currently don't have items strictly matching these criteria in stock. Please explore our other categories or check back soon!";
        }

        private static string? MapAgeKey(string? rawKey, int? ageMonths, List<ProductAttributeModel> ageAttributes)
        {
            if (ageMonths.HasValue)
            {
                return DeriveAgeKeyFromMonths(ageMonths.Value);
            }

            if (!string.IsNullOrWhiteSpace(rawKey))
            {
                var clean = rawKey.Trim();
                if (AgeMap.ContainsKey(clean))
                {
                    return clean;
                }
                var attrMatch = ageAttributes.FirstOrDefault(a =>
                    string.Equals(a.Key, clean, StringComparison.OrdinalIgnoreCase));
                if (attrMatch != null)
                {
                    return attrMatch.Key;
                }
            }

            return null;
        }

        private static string? DeriveAgeKeyFromMonths(int? months)
        {
            if (!months.HasValue) return null;
            var m = months.Value;
            if (m <= 12) return "0-12m";
            if (m <= 24) return "1-2y";
            if (m <= 36) return "2-3y";
            if (m <= 60) return "3-5y";
            if (m <= 96) return "5-8y";
            if (m <= 144) return "8-12y";
            return "12y+";
        }

        private static string? DeriveAgeKeyFromText(string query)
        {
            var q = query.ToLowerInvariant();
            if (q.Contains("نوزاد") || q.Contains("infant") || q.Contains("baby") || q.Contains("0-1")) return "0-12m";
            if (q.Contains("1 سال") || q.Contains("یک سال") || q.Contains("1 year") || q.Contains("1yo")) return "1-2y";
            if (q.Contains("2 سال") || q.Contains("دو سال") || q.Contains("2 year") || q.Contains("2yo")) return "2-3y";
            if (q.Contains("3 سال") || q.Contains("4 سال") || q.Contains("3 year") || q.Contains("4 year") || q.Contains("3yo") || q.Contains("4yo") || q.Contains("پیش دبستانی") || q.Contains("preschool")) return "3-5y";
            if (q.Contains("5 سال") || q.Contains("6 سال") || q.Contains("7 سال") || q.Contains("5 year") || q.Contains("6 year") || q.Contains("7 year")) return "5-8y";
            if (q.Contains("8 سال") || q.Contains("9 سال") || q.Contains("10 سال") || q.Contains("11 سال")) return "8-12y";
            if (q.Contains("نوجوان") || q.Contains("teen") || q.Contains("12 سال") || q.Contains("13 سال")) return "12y+";
            return null;
        }

        public static string GetLocalizedAgeLabel(string? key, string? requestedLanguage, string query, List<ProductAttributeModel> ageAttributes)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                var isFaQuery = IsPersian(requestedLanguage, query);
                return isFaQuery ? "بدون محدودیت سایز" : "Any size";
            }

            if (AgeMap.TryGetValue(key, out var info))
            {
                var lang = (requestedLanguage ?? string.Empty).Trim().ToLowerInvariant();
                if (lang.StartsWith("en")) return info.LabelEn;
                if (lang.StartsWith("ar")) return info.LabelAr;
                if (lang.StartsWith("fa") || lang == "auto" || string.IsNullOrEmpty(lang))
                {
                    return IsPersian(requestedLanguage, query) ? info.LabelFa : info.LabelEn;
                }
                return info.LabelFa;
            }

            var custom = ageAttributes.FirstOrDefault(a => string.Equals(a.Key, key, StringComparison.OrdinalIgnoreCase));
            return custom?.DisplayName ?? key;
        }

        private static bool IsPersian(string? requestedLanguage, string query)
        {
            if ((requestedLanguage ?? string.Empty).StartsWith("fa", StringComparison.OrdinalIgnoreCase)) return true;
            if ((requestedLanguage ?? string.Empty).StartsWith("en", StringComparison.OrdinalIgnoreCase)) return false;
            if ((requestedLanguage ?? string.Empty).StartsWith("ar", StringComparison.OrdinalIgnoreCase)) return false;
            return ContainsPersianArabic(query);
        }

        private static bool ContainsPersianArabic(string text)
        {
            return text.Any(c => (c >= 0x0600 && c <= 0x06FF) || (c >= 0xFB50 && c <= 0xFDFF) || (c >= 0xFE70 && c <= 0xFEFF));
        }

        private class IntentExtractionDto
        {
            [JsonPropertyName("styleKeys")]
            public List<string>? StyleKeys { get; set; }

            [JsonPropertyName("fitNotes")]
            public List<string>? FitNotes { get; set; }

            [JsonPropertyName("ageRangeKey")]
            public string? AgeRangeKey { get; set; }

            [JsonPropertyName("ageRangeLabel")]
            public string? AgeRangeLabel { get; set; }

            [JsonPropertyName("growthAreaKeys")]
            public List<string>? GrowthAreaKeys { get; set; }

            [JsonPropertyName("growthAreas")]
            public List<string>? GrowthAreas { get; set; }

            [JsonPropertyName("keywords")]
            public List<string>? Keywords { get; set; }

            [JsonPropertyName("safetyAdvisories")]
            public List<string>? SafetyAdvisories { get; set; }

            [JsonPropertyName("minPrice")]
            public decimal? MinPrice { get; set; }

            [JsonPropertyName("maxPrice")]
            public decimal? MaxPrice { get; set; }

            [JsonPropertyName("detectedLanguage")]
            public string? DetectedLanguage { get; set; }
        }

        private class RankingResponseDto
        {
            [JsonPropertyName("summary")]
            public string? Summary { get; set; }

            [JsonPropertyName("recommendations")]
            public List<RecommendationItemDto>? Recommendations { get; set; }
        }

        private class RecommendationItemDto
        {
            [JsonPropertyName("productId")]
            public int ProductId { get; set; }

            [JsonPropertyName("matchScore")]
            public double MatchScore { get; set; } = 0.9;

            [JsonPropertyName("reason")]
            public string Reason { get; set; } = string.Empty;

            [JsonPropertyName("highlights")]
            public List<string>? Highlights { get; set; }
        }
    }
}
