using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Hydra.Ai.Core.Interfaces;
using Hydra.Ai.Core.Models;
using Hydra.Ecommerce.Core.Enums;
using Hydra.FileStorage.Core.Interfaces;
using Hydra.FileStorage.Core.Models;
using Hydra.Kernel;
using Hydra.Kernel.Enums;
using Hydra.Kernel.GeneralModels;
using Hydra.Product.Core.Interfaces;
using Hydra.Product.Core.Models;
using Microsoft.Extensions.Logging;

namespace Hydra.Ai.Api.Services
{
    public class ProductImporterService : IProductImporterService
    {
        private readonly HttpClient _httpClient;
        private readonly ILlmClient _llmClient;
        private readonly IFileStorageService _fileStorageService;
        private readonly ICategoryService _categoryService;
        private readonly IProductAttributeService _productAttributeService;
        private readonly ILogger<ProductImporterService> _logger;

        private static readonly JsonSerializerOptions PromptJsonOptions = new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            PropertyNameCaseInsensitive = true
        };

        private static readonly Regex ClutterTagsRegex = new(
            @"<(?:script|style|noscript|svg|nav|header|footer|aside|iframe)[^>]*>[\s\S]*?</(?:script|style|noscript|svg|nav|header|footer|aside|iframe)>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex NextDataRegex = new(
            @"<script\s+id=[""']__NEXT_DATA__[""'][^>]*>([\s\S]*?)</script>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex JsonLdRegex = new(
            @"<script[^>]*type=[""']application/ld\+json[""'][^>]*>([\s\S]*?)</script>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex MetaTagRegex = new(
            @"<meta\s+[^>]*?(?:name|property)=[""'](?<key>[^""']+)[""'][^>]*?content=[""'](?<val>[^""']*)[""'][^>]*?>|<meta\s+[^>]*?content=[""'](?<val>[^""']*)[""'][^>]*?(?:name|property)=[""'](?<key>[^""']+)[""'][^>]*?>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex TitleTagRegex = new(
            @"<title[^>]*>(?<title>[^<]+)</title>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex DescriptionContainerRegex = new(
            @"<(?:div|section|article|p)[^>]*?(?:id|class|itemprop)=[""'][^""']*(?:product[-_]?desc|product[-_]?detail|pdp[-_]?desc|pdp[-_]?detail|description|item[-_]?description|feature[-_]?bullets|tab[-_]?desc|specifications|specs|woocommerce-product-details__short-description|expert[-_]?review)[^""']*[""'][^>]*>([\s\S]*?)</(?:div|section|article|p)>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex ListItemRegex = new(
            @"<li[^>]*>([\s\S]*?)</li>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex TableRowRegex = new(
            @"<tr[^>]*>([\s\S]*?)</tr>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex LineBreaksRegex = new(
            @"<(?:br\s*/?|/p|/div|/h[1-6]|/tr|/li)>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex TableCellRegex = new(
            @"<t[hd][^>]*>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex HtmlTagRegex = new(
            @"<[^>]+>",
            RegexOptions.Compiled);

        private static readonly Regex WhitespaceRegex = new(
            @"[ \t]+",
            RegexOptions.Compiled);

        private static readonly Regex ConsecutiveNewlinesRegex = new(
            @"(\r?\n){3,}",
            RegexOptions.Compiled);

        private static readonly Regex ImgTagRegex = new(
            @"<img\s+[^>]*?src=[""'](?<src>[^""']+)[""'][^>]*?>",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public ProductImporterService(
            HttpClient httpClient,
            ILlmClient llmClient,
            IFileStorageService fileStorageService,
            ICategoryService categoryService,
            IProductAttributeService productAttributeService,
            ILogger<ProductImporterService> logger)
        {
            _httpClient = httpClient;
            _llmClient = llmClient;
            _fileStorageService = fileStorageService;
            _categoryService = categoryService;
            _productAttributeService = productAttributeService;
            _logger = logger;
        }

        public async Task<Result<ProductImportResultModel>> ExtractFromUrlAsync(
            int userId,
            ProductImportRequest request,
            CancellationToken cancellationToken = default)
        {
            var result = new Result<ProductImportResultModel>
            {
                Data = new ProductImportResultModel()
            };

            var url = (request.Url ?? string.Empty).Trim();
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "Invalid product URL. Please provide a valid HTTP or HTTPS address.";
                return result;
            }

            // Guard against loopback or private network calls
            if (uri.IsLoopback || uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "Cannot scrape local or private network addresses.";
                return result;
            }

            result.Data.SourceUrl = url;

            // Step 1: Scrape webpage HTML & structured metadata with targeted content extraction
            ScrapedPageData scrapedData;
            try
            {
                scrapedData = await FetchAndParsePageAsync(uri, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to scrape page at {Url}", url);
                result.Data.Warnings.Add($"Webpage fetch error: {ex.Message}");
                scrapedData = CreateFallbackScrapedData(uri);
            }

            result.Data.RawExtractedDescription = scrapedData.RawExtractedContent;
            result.Data.ExtractedBrand = scrapedData.Brand;
            result.Data.ExtractedPrice = scrapedData.Price;

            // Step 2: Prepare taxonomy context for the LLM
            var storeCategories = GetAvailableCategories();
            var categoryNamesContext = string.Join(", ", storeCategories.Select(c => c.Name));

            // Step 3: LLM Content Enhancement & SEO Generation
            var extractedDto = await ExtractProductWithLlmAsync(scrapedData, request.TargetLanguage, categoryNamesContext, cancellationToken);

            if (extractedDto == null)
            {
                // Fallback to heuristic extraction if LLM is unavailable or fails
                extractedDto = BuildFallbackExtractedDto(scrapedData);
                result.Data.Warnings.Add("AI parsing was unavailable; extracted structured metadata using page heuristics.");
            }

            // Step 4: Map extracted taxonomy to store IDs (if full import requested)
            var matchedCategoryIds = request.OnlyContentAndSeo
                ? new List<int>()
                : MapCategoryIds(extractedDto.MatchedCategoryNames, storeCategories);
            var matchedAttributeIds = request.OnlyContentAndSeo
                ? new List<int>()
                : MapAttributeIds(extractedDto.MatchedAgeKey);

            // Step 5: Images handling (skip downloading when OnlyContentAndSeo is true)
            var uploadedImages = new List<ProductImageModel>();
            int? primaryImageId = null;
            FileUploadModel? primaryImageModel = null;
            var imageStatus = request.OnlyContentAndSeo
                ? "Skipped image download (content & SEO mode)."
                : "No images downloaded.";

            if (!request.OnlyContentAndSeo && request.AutoDownloadImages)
            {
                (uploadedImages, primaryImageId, primaryImageModel, imageStatus) = await ProcessImagesAsync(
                    userId,
                    extractedDto.ImageUrls ?? scrapedData.ImageUrls,
                    uri,
                    request.AutoDownloadImages,
                    Math.Clamp(request.MaxImages, 1, 10),
                    extractedDto.Name,
                    result.Data.Warnings,
                    cancellationToken);
            }

            result.Data.ImageDownloadStatus = imageStatus;
            result.Data.ExtractedBrand = extractedDto.Brand ?? scrapedData.Brand;
            result.Data.ExtractedPrice = extractedDto.SuggestedPrice ?? scrapedData.Price;

            // Step 6: Assemble ProductModel
            var product = BuildProductModel(
                userId,
                extractedDto,
                matchedCategoryIds,
                matchedAttributeIds,
                storeCategories,
                uploadedImages,
                primaryImageId,
                primaryImageModel,
                url,
                request.OnlyContentAndSeo);

            result.Data.Product = product;

            return result;
        }

        public async Task<Result<ProductSeoResultModel>> GenerateProductSeoAsync(
            ProductSeoRequest request,
            CancellationToken cancellationToken = default)
        {
            var result = new Result<ProductSeoResultModel>
            {
                Data = new ProductSeoResultModel()
            };

            var name = (request.Name ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "نام محصول جهت تولید متاتگ‌های سئو الزامی است.";
                return result;
            }

            var cleanFullDesc = CleanHtmlToStructuredText(request.FullDescription ?? string.Empty);
            if (cleanFullDesc.Length > 2500)
            {
                cleanFullDesc = cleanFullDesc.Substring(0, 2500);
            }

            var isFa = request.TargetLanguage == "fa" || request.TargetLanguage == "auto";

            var systemPrompt = @"You are a master SEO and e-commerce growth specialist for 'ClothShop' (کلات‌شاپ), a premium clothing store.

Your task:
Analyze the provided product name, short description, full description excerpt, brand, and category, then generate search-engine-optimized, high-CTR metadata:
1. 'metaTitle': Exactly 50 to 60 characters, keyword-rich and appealing to shoppers, ending with '| کلات‌شاپ' (or '| ClothShop' if English).
2. 'metaDescription': Exactly 140 to 155 characters, click-worthy, highlighting key benefits or style value, size suitability if known, and a subtle call-to-action (e.g. 'خرید آنلاین با بهترین قیمت در کلات‌شاپ').
3. 'metaKeywords': 6 to 10 highly relevant comma-separated search terms mixing Persian search queries and English brand/model terms.
4. 'suggestions': An optional list of 1-3 short actionable SEO tips for this product.

Target output language: " + (isFa ? "Persian (Farsi)" : "English") + @".

Return ONLY a valid JSON object matching this exact schema:
{
  ""metaTitle"": ""... (50-60 chars)"",
  ""metaDescription"": ""... (140-155 chars)"",
  ""metaKeywords"": ""keyword1, keyword2, keyword3, ..."",
  ""suggestions"": [""tip 1"", ""tip 2""]
}";

            var inputPayload = new
            {
                name,
                shortDescription = request.ShortDescription,
                descriptionExcerpt = cleanFullDesc,
                brand = request.Brand,
                categoryNames = request.CategoryNames
            };

            var userPrompt = $"Product content:\n{JsonSerializer.Serialize(inputPayload, PromptJsonOptions)}";

            try
            {
                var dto = await _llmClient.CompleteJsonAsync<ProductSeoResultModel>(systemPrompt, userPrompt, cancellationToken);
                if (dto != null && !string.IsNullOrWhiteSpace(dto.MetaTitle))
                {
                    result.Data = dto;
                    return result;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to generate product SEO with LLM");
            }

            // Fallback heuristic SEO generation
            var fallbackTitle = $"{name} | کلات‌شاپ";
            var fallbackSummary = !string.IsNullOrWhiteSpace(request.ShortDescription)
                ? request.ShortDescription
                : cleanFullDesc;
            var fallbackDesc = !string.IsNullOrWhiteSpace(fallbackSummary)
                ? (fallbackSummary.Length > 155 ? fallbackSummary.Substring(0, 152) + "..." : fallbackSummary)
                : $"خرید آنلاین {name} با بهترین قیمت و ضمانت کیفیت در فروشگاه پوشاک کلات‌شاپ.";

            var keywords = new List<string> { "خرید لباس", "کلات شاپ", name };
            if (!string.IsNullOrWhiteSpace(request.Brand)) keywords.Add(request.Brand);
            if (request.CategoryNames != null) keywords.AddRange(request.CategoryNames);

            result.Data = new ProductSeoResultModel
            {
                MetaTitle = fallbackTitle.Length > 60 ? fallbackTitle.Substring(0, 60) : fallbackTitle,
                MetaDescription = fallbackDesc,
                MetaKeywords = string.Join(", ", keywords.Distinct()),
                Suggestions = new List<string> { "ایجاد شده بر اساس نام و مشخصات کالا." }
            };

            return result;
        }

        public async Task<Result<ArticleSeoResultModel>> GenerateArticleSeoAsync(
            ArticleSeoRequest request,
            CancellationToken cancellationToken = default)
        {
            var result = new Result<ArticleSeoResultModel>
            {
                Data = new ArticleSeoResultModel()
            };

            var subject = (request.Subject ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(subject))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "عنوان مقاله برای تولید اطلاعات سئو الزامی است.";
                return result;
            }

            var cleanBody = CleanHtmlToStructuredText(request.Body ?? string.Empty);
            var excerpt = cleanBody.Length > 800 ? cleanBody.Substring(0, 800) : cleanBody;

            var isFa = request.TargetLanguage == "fa" || request.TargetLanguage == "auto" || string.IsNullOrWhiteSpace(request.TargetLanguage);

            var systemPrompt = @"You are a master content strategist, editorial SEO specialist, and growth lead for 'ClothShop' (کلات‌شاپ) Magazine & Blog, a premier portal on style, fashion trends, fabric and fit guides, and smart clothing shopping.

Your task:
Analyze the provided article subject, content excerpt, tags, and topics, then generate search-engine-optimized, high-CTR metadata:
1. 'metaTitle': Exactly 50 to 60 characters, captivating and informative for shoppers/readers, ending with '| کلات‌شاپ' (or '| ClothShop' if English).
2. 'metaDescription': Exactly 140 to 155 characters, click-worthy, summarizing core insights or practical advice with strong reading incentive.
3. 'metaKeywords': 6 to 10 highly relevant comma-separated search terms mixing specific topics, garment types, and shopper search queries.
4. 'suggestions': An optional list of 1-3 short actionable editorial SEO tips for this article.

Target output language: " + (isFa ? "Persian (Farsi)" : "English") + @".

Return ONLY a valid JSON object matching this exact schema:
{
  ""metaTitle"": ""... (50-60 chars)"",
  ""metaDescription"": ""... (140-155 chars)"",
  ""metaKeywords"": ""keyword1, keyword2, keyword3, ..."",
  ""suggestions"": [""tip 1"", ""tip 2""]
}";

            var inputPayload = new
            {
                subject,
                bodyExcerpt = excerpt,
                tags = request.Tags,
                topics = request.Topics
            };

            var userPrompt = $"Article content:\n{JsonSerializer.Serialize(inputPayload, PromptJsonOptions)}";

            try
            {
                var dto = await _llmClient.CompleteJsonAsync<ArticleSeoResultModel>(systemPrompt, userPrompt, cancellationToken);
                if (dto != null && !string.IsNullOrWhiteSpace(dto.MetaTitle))
                {
                    result.Data = dto;
                    return result;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to generate article SEO with LLM");
            }

            // Fallback heuristic SEO generation
            var fallbackTitle = $"{subject} | کلات‌شاپ";
            var fallbackSummary = !string.IsNullOrWhiteSpace(cleanBody) ? cleanBody : subject;
            var fallbackDesc = fallbackSummary.Length > 155 ? fallbackSummary.Substring(0, 152) + "..." : fallbackSummary;

            var keywords = new List<string> { "مجله کلات شاپ", "مقالات کلات شاپ", subject };
            if (request.Tags != null) keywords.AddRange(request.Tags);
            if (request.Topics != null) keywords.AddRange(request.Topics);

            result.Data = new ArticleSeoResultModel
            {
                MetaTitle = fallbackTitle.Length > 60 ? fallbackTitle.Substring(0, 60) : fallbackTitle,
                MetaDescription = fallbackDesc,
                MetaKeywords = string.Join(", ", keywords.Distinct()),
                Suggestions = new List<string> { "ایجاد شده بر اساس موضوع و متن مقاله." }
            };

            return result;
        }

        public async Task<Result<FormatProductDescriptionResultModel>> FormatProductDescriptionAsync(
            FormatProductDescriptionRequest request,
            CancellationToken cancellationToken = default)
        {
            var result = new Result<FormatProductDescriptionResultModel>
            {
                Data = new FormatProductDescriptionResultModel()
            };

            var rawInput = (request.Content ?? string.Empty).Trim();
            var textContent = CleanHtmlToStructuredText(rawInput);
            if (string.IsNullOrWhiteSpace(textContent) || textContent.Length < 10)
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "متن وارد شده برای قالب‌بندی و بهبود با هوش مصنوعی بسیار کوتاه است. لطفاً ابتدا توضیحاتی در ویرایشگر بنویسید.";
                return result;
            }

            var isFa = request.TargetLanguage == "fa" || request.TargetLanguage == "auto" || string.IsNullOrWhiteSpace(request.TargetLanguage);

            var systemPrompt = $@"You are a master e-commerce copywriter, garment and textile specialist, and editor for 'ClothShop' (کلات‌شاپ), a premium clothing store.

Your mission:
Take the user's rough draft, notes, or partially written product description, ELEVATE and ENHANCE it into high-converting, persuasive, professional e-commerce content, and format it into clean, rich HTML that matches the exact layout generated by the ClothShop product extraction system.

Target output language: {(isFa ? "Persian (Farsi)" : "English")}.

CRITICAL RULES FOR 'formattedDescription':
- Must be clean, semantic HTML directly supported by modern rich-text editors (Tiptap). Only use: <p>, <h3>, <ul>, <li>, <strong>, <em>, <table>, <tr>, <th>, <td>.
- Do NOT wrap the output in outer <div>, <html>, or <body> tags.
- Do NOT use markdown code fences inside the JSON string (do not use ```html or ```).
- How to make the description better:
  * Preserve ALL real product facts, specs, dimensions, materials, size recommendations, and features mentioned by the user in their draft.
  * Do NOT fabricate false specifications, certifications, or imaginary warranties that contradict or aren't supported by the user's text.
  * Correct spelling, grammar, and punctuation mistakes, and polish awkward phrasing into warm, professional, engaging copy that appeals to shoppers.
  * If the input is in English or mixed languages, translate and localize into fluent, elegant Persian (or English if target language is English).
  * Expand brief bullet points or sentence fragments into well-structured, fluent paragraphs and lists.
  * Organize the description into these structured sections with <h3> headers (matching the URL extractor schema):
    {(isFa ? @"1. Introduction: 1-2 engaging paragraphs introducing the garment, style, and wearing experience.
    2. <h3>ویژگی‌های کلیدی و برجسته</h3> with an informative bulleted list (<ul><li>...</li></ul>). Each bullet should start with <strong>عنوان:</strong> followed by explanation.
    3. <h3>جنس و نگهداری</h3> with an informative bulleted list covering fabric, quality, comfort, and care/washing instructions.
    4. <h3>مشخصات و اقلام همراه</h3> detailing materials (e.g. cotton, linen, wool blend), dimensions/size chart, pieces included, or accessories from the user's input.
    5. <h3>فیت و راهنمای سایز</h3> outlining fit (regular/slim/oversized) and size recommendations (e.g. runs small, size up)." : @"1. Introduction: 1-2 engaging paragraphs introducing the garment, style, and wearing experience.
    2. <h3>Key Features & Highlights</h3> with an informative bulleted list (<ul><li>...</li></ul>). Each bullet should start with <strong>Title:</strong> followed by explanation.
    3. <h3>Fabric & Care</h3> with an informative bulleted list covering material, quality, comfort, and care/washing instructions.
    4. <h3>Specifications & What's Included</h3> detailing materials, dimensions/size chart, pieces included, or accessories from the user's input.
    5. <h3>Fit & Size Guide</h3> outlining fit (regular/slim/oversized) and size recommendations.")}

Return ONLY a valid JSON object matching this exact schema:
{{
  ""formattedDescription"": ""<p>Introduction...</p><h3>...</h3><ul><li><strong>...:</strong> ...</li></ul>..."",
  ""shortDescription"": ""1-2 sentence hook highlighting fabric, fit and styling options""
}}";

            var inputPayload = new
            {
                userWrittenContent = rawInput,
                productName = request.ProductName,
                shortDescription = request.ShortDescription,
                brand = request.Brand,
                categoryNames = request.CategoryNames
            };

            var userPrompt = $"User's draft content to format and enhance:\n{JsonSerializer.Serialize(inputPayload, PromptJsonOptions)}";

            try
            {
                var dto = await _llmClient.CompleteJsonAsync<FormatProductDescriptionResultModel>(systemPrompt, userPrompt, cancellationToken);
                if (dto != null && !string.IsNullOrWhiteSpace(dto.FormattedDescription))
                {
                    dto.FormattedDescription = CleanHtmlFences(dto.FormattedDescription);
                    result.Data = dto;
                    return result;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to format product description with LLM");
            }

            result.Status = ResultStatusEnum.ExceptionThrowed;
            result.Message = "خطا در برقراری ارتباط با سرویس هوش مصنوعی یا عدم دریافت پاسخ معتبر.";
            return result;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="request"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public async Task<Result<FormatArticleContentResultModel>> FormatArticleContentAsync(
            FormatArticleContentRequest request,
            CancellationToken cancellationToken = default)
        {
            var result = new Result<FormatArticleContentResultModel>
            {
                Data = new FormatArticleContentResultModel()
            };

            var rawInput = (request.Content ?? string.Empty).Trim();
            var textContent = CleanHtmlToStructuredText(rawInput);
            if (string.IsNullOrWhiteSpace(textContent) || textContent.Length < 10)
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "متن وارد شده برای قالب‌بندی و بهبود مقاله با هوش مصنوعی بسیار کوتاه است. لطفاً ابتدا یادداشت‌ها یا متنی در ویرایشگر بنویسید.";
                return result;
            }

            var isFa = request.TargetLanguage == "fa" || request.TargetLanguage == "auto" || string.IsNullOrWhiteSpace(request.TargetLanguage);

            var systemPrompt = $@"You are a master editorial copywriter, fashion and style specialist, and chief editor for 'ClothShop' (کلات‌شاپ) Magazine & Blog.
ClothShop is a trusted, creative media portal dedicated to style, fashion trends, fabric and fit guides, wardrobe advice, and smart shopping.

Your mission:
Take the author's draft, notes, bullet points, or rough text, ELEVATE and ENHANCE it into an engaging, cohesive, beautifully written magazine/blog article, and format it into clean, semantic rich HTML suitable for direct use in rich-text editors.

Target output language: {(isFa ? "Persian (Farsi)" : "English")}.

CRITICAL RULES FOR 'formattedContent':
- Must be clean, semantic HTML directly supported by Tiptap rich-text editor. Only use: <p>, <h3>, <h4>, <ul>, <li>, <strong>, <em>, <blockquote>.
- Do NOT wrap the output in outer <div>, <html>, or <body> tags.
- Do NOT use markdown code fences inside the JSON string (do not use ```html or ```).
- Preserve the author's core ideas, topics, and style guidance while substantially improving flow, vocabulary, rhythm, and clarity.
- Correct all spelling, grammar, punctuation, and awkward phrasing.
- If the draft is in bullet points or fragments, expand them into fluent, engaging paragraphs and well-structured lists.
- Structure of the article:
  {(isFa ? @"1. Compelling Introduction: 1-2 paragraphs introducing the core subject, why it matters for shoppers or style lovers, and hooking the reader.
  2. Informative body sections with clear, descriptive <h3> headings.
  3. Actionable bullet points (<ul><li><strong>عنوان نکته:</strong> توضیح کاربردی...</li></ul>) to highlight key takeaways or recommendations.
  4. Practical tips, styling guidance, or shopping insights.
  5. Conclusion / Summary section: Warm, encouraging wrap-up paragraph summarizing the main lesson or message." : @"1. Compelling Introduction: 1-2 paragraphs introducing the core topic, why it matters for style and wardrobe, and setting a warm hook.
  2. Informative body sections with clear, descriptive <h3> headings.
  3. Actionable bullet points (<ul><li><strong>Key Takeaway:</strong> explanation...</li></ul>) highlighting practical steps.
  4. Practical advice or styling benefits.
  5. Conclusion: A warm, encouraging closing paragraph summarizing the main message.")}

Return ONLY a valid JSON object matching this exact schema:
{{
  ""formattedContent"": ""<p>Introduction...</p><h3>...</h3><p>...</p><ul><li><strong>...:</strong> ...</li></ul><p>Conclusion...</p>"",
  ""summary"": ""1-2 sentence compelling summary/lead paragraph for the article"",
  ""suggestedTags"": [""tag1"", ""tag2"", ""tag3""]
}}";

            var inputPayload = new
            {
                userWrittenContent = rawInput,
                subject = request.Subject,
                tags = request.Tags,
                topics = request.Topics
            };

            var userPrompt = $"Author's article draft to format and enhance:\n{JsonSerializer.Serialize(inputPayload, PromptJsonOptions)}";

            try
            {
                var dto = await _llmClient.CompleteJsonAsync<FormatArticleContentResultModel>(systemPrompt, userPrompt, cancellationToken);
                if (dto != null && !string.IsNullOrWhiteSpace(dto.FormattedContent))
                {
                    dto.FormattedContent = CleanHtmlFences(dto.FormattedContent);
                    result.Data = dto;
                    return result;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to format article content with LLM");
            }

            result.Status = ResultStatusEnum.ExceptionThrowed;
            result.Message = "خطا در برقراری ارتباط با سرویس هوش مصنوعی یا عدم دریافت پاسخ معتبر.";
            return result;
        }

        private static string CleanHtmlFences(string html)
        {
            if (string.IsNullOrWhiteSpace(html)) return string.Empty;
            var trimmed = html.Trim();
            if (trimmed.StartsWith("```html", StringComparison.OrdinalIgnoreCase))
            {
                trimmed = trimmed.Substring(7);
            }
            else if (trimmed.StartsWith("```"))
            {
                trimmed = trimmed.Substring(3);
            }
            if (trimmed.EndsWith("```"))
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 3);
            }
            return trimmed.Trim();
        }

        private async Task<ScrapedPageData> FetchAndParsePageAsync(Uri uri, CancellationToken cancellationToken)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, uri);
            req.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36");
            req.Headers.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,*/*;q=0.8");
            req.Headers.TryAddWithoutValidation("Accept-Language", "fa,en-US,en;q=0.9");

            using var resp = await _httpClient.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            resp.EnsureSuccessStatusCode();

            var html = await resp.Content.ReadAsStringAsync(cancellationToken);
            var data = new ScrapedPageData();

            // 1. Extract Page Title
            var titleMatch = TitleTagRegex.Match(html);
            if (titleMatch.Success)
            {
                data.Title = WebUtility.HtmlDecode(titleMatch.Groups["title"].Value.Trim());
            }

            // 2. Extract Meta tags (OG, Twitter, standard description)
            foreach (Match m in MetaTagRegex.Matches(html))
            {
                var key = m.Groups["key"].Value.ToLowerInvariant();
                var val = WebUtility.HtmlDecode(m.Groups["val"].Value.Trim());
                if (string.IsNullOrWhiteSpace(val)) continue;

                if (key == "description" || key == "og:description" || key == "twitter:description")
                {
                    if (string.IsNullOrEmpty(data.Description) || val.Length > data.Description.Length)
                    {
                        data.Description = val;
                    }
                }
                else if (key == "og:title" || key == "twitter:title")
                {
                    if (string.IsNullOrEmpty(data.Title))
                    {
                        data.Title = val;
                    }
                }
                else if (key == "og:image" || key == "twitter:image")
                {
                    if (Uri.TryCreate(uri, val, out var absoluteImgUri))
                    {
                        data.ImageUrls.Add(absoluteImgUri.ToString());
                    }
                }
                else if (key == "product:price:amount" && decimal.TryParse(val, out var p))
                {
                    data.Price = p;
                }
                else if (key == "product:brand" || key == "brand")
                {
                    data.Brand = val;
                }
            }

            // 3. Extract JSON-LD Structured Data (Product Schema)
            foreach (Match m in JsonLdRegex.Matches(html))
            {
                var json = m.Groups[1].Value.Trim();
                try
                {
                    using var doc = JsonDocument.Parse(json);
                    ParseJsonLdElement(doc.RootElement, data, uri);
                }
                catch
                {
                    // Ignore malformed JSON-LD scripts
                }
            }

            // 4. Extract Next.js data if available (__NEXT_DATA__ used by Digikala, Torob, etc.)
            TryExtractNextData(html, data);

            // 5. Extract Candidate Images from <img> tags
            foreach (Match m in ImgTagRegex.Matches(html))
            {
                if (data.ImageUrls.Count >= 15) break;

                var src = m.Groups["src"].Value.Trim();
                if (string.IsNullOrWhiteSpace(src) || src.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) continue;

                // Skip common icons, avatars, badges
                if (src.Contains("icon") || src.Contains("logo") || src.Contains("avatar") || src.Contains("badge")) continue;

                if (Uri.TryCreate(uri, src, out var absUri) &&
                    (absUri.AbsolutePath.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                     absUri.AbsolutePath.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                     absUri.AbsolutePath.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                     absUri.AbsolutePath.EndsWith(".webp", StringComparison.OrdinalIgnoreCase)))
                {
                    data.ImageUrls.Add(absUri.ToString());
                }
            }

            // 6. Targeted Content Extraction: Isolate real description and specifications
            ExtractTargetedDescriptionAndSpecs(html, data);

            return data;
        }

        private static void TryExtractNextData(string html, ScrapedPageData data)
        {
            var match = NextDataRegex.Match(html);
            if (!match.Success) return;

            try
            {
                using var doc = JsonDocument.Parse(match.Groups[1].Value);
                if (!doc.RootElement.TryGetProperty("props", out var props) ||
                    !props.TryGetProperty("pageProps", out var pageProps))
                {
                    return;
                }

                // Check for product object in pageProps (Digikala style)
                if (pageProps.TryGetProperty("product", out var product))
                {
                    if (product.TryGetProperty("title_fa", out var titleFa) && !string.IsNullOrWhiteSpace(titleFa.GetString()))
                    {
                        data.Title = titleFa.GetString()!;
                    }
                    else if (product.TryGetProperty("title", out var title) && !string.IsNullOrWhiteSpace(title.GetString()))
                    {
                        data.Title = title.GetString()!;
                    }

                    if (product.TryGetProperty("brand", out var brandProp) && brandProp.TryGetProperty("title_fa", out var brandTitle))
                    {
                        data.Brand = brandTitle.GetString();
                    }

                    // Extract expert reviews (rich description sections in Digikala)
                    if (product.TryGetProperty("expert_reviews", out var expertReviews) &&
                        expertReviews.TryGetProperty("description_sections", out var sections) &&
                        sections.ValueKind == JsonValueKind.Array)
                    {
                        var sbSections = new StringBuilder();
                        foreach (var section in sections.EnumerateArray())
                        {
                            if (section.TryGetProperty("title", out var secTitle) && !string.IsNullOrWhiteSpace(secTitle.GetString()))
                            {
                                sbSections.AppendLine($"\n### {secTitle.GetString()}\n");
                            }
                            if (section.TryGetProperty("text", out var secText) && !string.IsNullOrWhiteSpace(secText.GetString()))
                            {
                                sbSections.AppendLine(secText.GetString());
                            }
                        }
                        if (sbSections.Length > 0)
                        {
                            data.TargetedDescriptionText = sbSections.ToString().Trim();
                        }
                    }

                    // Extract review summary description
                    if (product.TryGetProperty("review", out var review) &&
                        review.TryGetProperty("description", out var reviewDesc) &&
                        !string.IsNullOrWhiteSpace(reviewDesc.GetString()))
                    {
                        if (string.IsNullOrWhiteSpace(data.Description))
                        {
                            data.Description = reviewDesc.GetString()!;
                        }
                    }

                    // Extract specifications / attributes
                    if (product.TryGetProperty("specifications", out var specs) && specs.ValueKind == JsonValueKind.Array)
                    {
                        var sbSpecs = new StringBuilder();
                        foreach (var group in specs.EnumerateArray())
                        {
                            if (group.TryGetProperty("title", out var grpTitle) && !string.IsNullOrWhiteSpace(grpTitle.GetString()))
                            {
                                sbSpecs.AppendLine($"\n[{grpTitle.GetString()}]");
                            }
                            if (group.TryGetProperty("attributes", out var attrs) && attrs.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var attr in attrs.EnumerateArray())
                                {
                                    var titleStr = attr.TryGetProperty("title", out var at) ? at.GetString() : null;
                                    if (attr.TryGetProperty("values", out var vals) && vals.ValueKind == JsonValueKind.Array)
                                    {
                                        var valList = new List<string>();
                                        foreach (var v in vals.EnumerateArray())
                                        {
                                            if (v.ValueKind == JsonValueKind.String) valList.Add(v.GetString()!);
                                        }
                                        if (!string.IsNullOrWhiteSpace(titleStr) && valList.Count > 0)
                                        {
                                            sbSpecs.AppendLine($"- {titleStr}: {string.Join(", ", valList)}");
                                        }
                                    }
                                }
                            }
                        }
                        if (sbSpecs.Length > 0)
                        {
                            data.Specifications = sbSpecs.ToString().Trim();
                        }
                    }
                }
            }
            catch
            {
                // Non-fatal: Next.js JSON may have varied internal shapes
            }
        }

        private static void ExtractTargetedDescriptionAndSpecs(string html, ScrapedPageData data)
        {
            var contentBuilder = new StringBuilder();

            // 1. If we already got targeted sections from Next.js, prioritize them
            if (!string.IsNullOrWhiteSpace(data.TargetedDescriptionText))
            {
                contentBuilder.AppendLine("## توضیحات اصلی محصول:");
                contentBuilder.AppendLine(data.TargetedDescriptionText);
            }

            // 2. Search for dedicated description containers in HTML
            var foundContainerTexts = new List<string>();
            foreach (Match m in DescriptionContainerRegex.Matches(html))
            {
                var innerHtml = m.Groups[1].Value;
                if (innerHtml.Length < 60) continue; // Skip tiny headers or labels

                var clean = CleanHtmlToStructuredText(innerHtml);
                if (clean.Length > 80 && !foundContainerTexts.Any(existing => existing.Contains(clean) || clean.Contains(existing)))
                {
                    foundContainerTexts.Add(clean);
                }
            }

            if (foundContainerTexts.Count > 0)
            {
                contentBuilder.AppendLine("\n## بخش‌های استخراج شده از صفحه محصول:");
                foreach (var text in foundContainerTexts.Take(5))
                {
                    contentBuilder.AppendLine(text);
                    contentBuilder.AppendLine();
                }
            }

            // 3. Extract feature bullet points
            var featureBullets = new List<string>();
            foreach (Match liMatch in ListItemRegex.Matches(html))
            {
                var liText = CleanHtmlToStructuredText(liMatch.Groups[1].Value);
                if (liText.Length >= 20 && liText.Length <= 300)
                {
                    // Filter out navigation/menu/account list items
                    if (!liText.Contains("سبد خرید") &&
                        !liText.Contains("ورود") &&
                        !liText.Contains("ثبت نام") &&
                        !liText.Contains("حساب کاربری") &&
                        !liText.Contains("تماس با ما") &&
                        !liText.Contains("درباره ما") &&
                        !liText.Contains("Login") &&
                        !liText.Contains("Sign up") &&
                        !liText.Contains("Cart") &&
                        !liText.Contains("Checkout"))
                    {
                        featureBullets.Add(liText);
                        if (featureBullets.Count >= 10) break;
                    }
                }
            }

            if (featureBullets.Count > 0)
            {
                data.FeatureBullets = featureBullets;
                contentBuilder.AppendLine("\n## نکات و ویژگی‌های برجسته استخراج شده:");
                foreach (var bullet in featureBullets)
                {
                    contentBuilder.AppendLine($"- {bullet}");
                }
            }

            // 4. Append specifications if extracted
            if (!string.IsNullOrWhiteSpace(data.Specifications))
            {
                contentBuilder.AppendLine("\n## مشخصات فنی:");
                contentBuilder.AppendLine(data.Specifications);
            }

            // 5. If targeted extraction was sparse, clean body text as a fallback
            if (contentBuilder.Length < 300)
            {
                var withoutClutter = ClutterTagsRegex.Replace(html, " ");
                var cleanBody = CleanHtmlToStructuredText(withoutClutter);
                if (cleanBody.Length > 8000)
                {
                    cleanBody = cleanBody.Substring(0, 8000);
                }
                contentBuilder.AppendLine("\n## متن صفحه محصول:");
                contentBuilder.AppendLine(cleanBody);
            }

            var combined = contentBuilder.ToString().Trim();
            // Cap at 15,000 characters to provide comprehensive context without overflowing tokens
            data.RawExtractedContent = combined.Length > 15000 ? combined.Substring(0, 15000) : combined;
            data.BodyTextExcerpt = data.RawExtractedContent;
        }

        private static string CleanHtmlToStructuredText(string html)
        {
            if (string.IsNullOrWhiteSpace(html)) return string.Empty;

            // Replace table cells with separator
            var s = TableCellRegex.Replace(html, " | ");

            // Replace line breaks and block endings with newlines
            s = LineBreaksRegex.Replace(s, "\n");

            // Strip all remaining HTML tags
            s = HtmlTagRegex.Replace(s, " ");

            // Decode HTML entities
            s = WebUtility.HtmlDecode(s);

            // Normalize spaces and multiple newlines
            s = WhitespaceRegex.Replace(s, " ");
            s = ConsecutiveNewlinesRegex.Replace(s, "\n\n");

            return s.Trim();
        }

        private static void ParseJsonLdElement(JsonElement el, ScrapedPageData data, Uri baseUri)
        {
            if (el.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in el.EnumerateArray())
                {
                    ParseJsonLdElement(item, data, baseUri);
                }
                return;
            }

            if (el.ValueKind != JsonValueKind.Object) return;

            var type = el.TryGetProperty("@type", out var t) ? t.GetString() : string.Empty;
            if (string.Equals(type, "Product", StringComparison.OrdinalIgnoreCase))
            {
                if (el.TryGetProperty("name", out var nameProp) && !string.IsNullOrWhiteSpace(nameProp.GetString()))
                {
                    data.Title = nameProp.GetString()!;
                }

                if (el.TryGetProperty("description", out var descProp) && !string.IsNullOrWhiteSpace(descProp.GetString()))
                {
                    var cleanDesc = WebUtility.HtmlDecode(descProp.GetString()!);
                    if (string.IsNullOrEmpty(data.Description) || cleanDesc.Length > data.Description.Length)
                    {
                        data.Description = cleanDesc;
                    }
                }

                if (el.TryGetProperty("sku", out var skuProp))
                {
                    data.Sku = skuProp.GetString();
                }

                if (el.TryGetProperty("brand", out var brandProp))
                {
                    if (brandProp.ValueKind == JsonValueKind.String)
                    {
                        data.Brand = brandProp.GetString();
                    }
                    else if (brandProp.ValueKind == JsonValueKind.Object && brandProp.TryGetProperty("name", out var bn))
                    {
                        data.Brand = bn.GetString();
                    }
                }

                if (el.TryGetProperty("image", out var imgProp))
                {
                    if (imgProp.ValueKind == JsonValueKind.String && Uri.TryCreate(baseUri, imgProp.GetString(), out var imgUri))
                    {
                        data.ImageUrls.Insert(0, imgUri.ToString());
                    }
                    else if (imgProp.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var imgItem in imgProp.EnumerateArray())
                        {
                            if (imgItem.ValueKind == JsonValueKind.String && Uri.TryCreate(baseUri, imgItem.GetString(), out var u))
                            {
                                data.ImageUrls.Insert(0, u.ToString());
                            }
                        }
                    }
                }

                if (el.TryGetProperty("offers", out var offersProp))
                {
                    if (offersProp.ValueKind == JsonValueKind.Object &&
                        offersProp.TryGetProperty("price", out var priceProp))
                    {
                        if (priceProp.ValueKind == JsonValueKind.Number)
                        {
                            data.Price = priceProp.GetDecimal();
                        }
                        else if (priceProp.ValueKind == JsonValueKind.String && decimal.TryParse(priceProp.GetString(), out var p))
                        {
                            data.Price = p;
                        }
                    }
                }
            }
        }

        private async Task<ExtractedProductDto?> ExtractProductWithLlmAsync(
            ScrapedPageData scraped,
            string targetLanguage,
            string storeCategoriesList,
            CancellationToken cancellationToken)
        {
            var isFa = targetLanguage == "fa" || targetLanguage == "auto";

            var systemPrompt = $@"You are a master e-commerce copywriter, garment and textile specialist, and SEO expert for 'ClothShop' (کلات‌شاپ), a premium clothing store.

Your mission:
Analyze the scraped raw product details (title, description, specifications, and features) from the destination URL, ELEVATE and ENHANCE them into high-converting, persuasive, professional e-commerce content, and generate:
1. 'shortDescription': A captivating 1-2 sentence executive summary / hook highlighting what the garment is, why shoppers love it, and its style value.
2. 'fullDescriptionHtml': A deeply informative, beautifully structured rich HTML product description that improves upon the destination URL content.
3. 'metaTitle', 'metaDescription', 'metaKeywords': High-ranking, high-CTR SEO metadata.

Target output language: {(isFa ? "Persian (Farsi)" : "English")}.
Available store categories: [{storeCategoriesList}].
Standard kids size keys (kids' clothing sizes by age): ""0-12m"", ""1-2y"", ""2-3y"", ""3-5y"", ""5-8y"", ""8-12y"", ""12y+"".

CRITICAL RULES FOR 'fullDescriptionHtml':
- Must be clean, semantic HTML directly supported by modern rich-text editors (Tiptap). Only use: <p>, <h3>, <ul>, <li>, <strong>, <em>, <table>, <tr>, <th>, <td>.
- Do NOT wrap the output in outer <div>, <html>, or <body> tags.
- Do NOT use markdown code fences inside the JSON string.
- How to make the description better:
  * If the source content is in English or a foreign language, translate and localize into fluent, elegant Persian with natural phrasing.
  * If the source is dry, technical, or has manufacturer jargon, rewrite it into warm, engaging copy that appeals to shoppers.
  * Correct grammatical errors and awkward phrasing from machine translations.
  * Organize the description into these structured sections with <h3> headers:
    1. Introduction: 1-2 paragraphs introducing the garment, style, and wearing experience.
    2. <h3>ویژگی‌های کلیدی و برجسته</h3> with an informative bulleted list (<ul><li>...</li></ul>).
    3. <h3>جنس و نگهداری</h3> with an informative bulleted list covering fabric, quality, comfort, and care/washing instructions.
    4. <h3>مشخصات و اقلام همراه</h3> detailing materials (e.g. cotton, linen, wool blend), size chart, pieces included, or accessories from the source specs.
    5. <h3>فیت و راهنمای سایز</h3> outlining fit (regular/slim/oversized) and size recommendations (e.g. runs small, size up).

CRITICAL RULES FOR BASIC PRODUCT INFO:
- 'name': Clear, attractive, descriptive product title for customers (in Persian if target language is fa).
- 'slug': Concise, URL-friendly English title in lowercase letters and hyphens (e.g. 'classic-slim-fit-denim-jacket'). Must always be purely in English and represent the product name.
- 'sku': Product model number, manufacturer code, or standard store SKU based on the brand and product code. If a model code/number exists in the source, use it; otherwise create a clean, consistent SKU code.

CRITICAL RULES FOR 'shortDescription':
- Exactly 1 to 2 punchy, captivating sentences.
- Highlights what the garment is, why shoppers love it, and its primary style value.
- Optimized for catalog card previews, search snippets, and WhatsApp/social sharing.

CRITICAL RULES FOR SEO:
- 'metaTitle': 50-60 characters, keyword-focused, formatted as '[Localized Product Name] | کلات‌شاپ'.
- 'metaDescription': 140-155 characters, click-worthy, includes benefit, size/category hook, and a soft CTA (e.g. 'خرید با ضمانت اصالت در کلات‌شاپ').
- 'metaKeywords': 6-10 high-relevance comma-separated keywords combining Persian search terms and English brand/model terms.

Return ONLY a valid JSON object matching this exact schema:
{{
  ""name"": ""Localized, attractive product title for shoppers"",
  ""slug"": ""english-url-friendly-slug"",
  ""sku"": ""SUGGESTED-SKU-OR-SUPPLIER-CODE"",
  ""shortDescription"": ""1-2 sentence hook highlighting style & fabric value"",
  ""fullDescriptionHtml"": ""<p>Introduction...</p><h3>ویژگی‌های کلیدی</h3><ul><li>...</li></ul><h3>جنس و نگهداری</h3><ul><li>...</li></ul><h3>مشخصات و اقلام همراه</h3><ul><li>...</li></ul><h3>فیت و راهنمای سایز</h3><p>...</p>"",
  ""metaTitle"": ""SEO title under 60 chars"",
  ""metaDescription"": ""SEO meta description under 160 chars"",
  ""metaKeywords"": ""comma, separated, relevant, seo, keywords"",
  ""suggestedPrice"": number or null,
  ""brand"": ""brand name or null"",
  ""matchedCategoryNames"": [""name of category from available store categories that best matches""],
  ""matchedAgeKey"": ""3-5y"" or null,
  ""safetyAdvisories"": [""fit or care note, e.g. 'runs small, size up'""],
  ""imageUrls"": [""extracted best image URLs from candidates""]
}}";

            var inputPayload = new
            {
                pageTitle = scraped.Title,
                pageDescription = scraped.Description,
                brand = scraped.Brand,
                detectedPrice = scraped.Price,
                sku = scraped.Sku,
                featureBullets = scraped.FeatureBullets.Take(8).ToList(),
                specifications = scraped.Specifications,
                rawExtractedDescription = scraped.RawExtractedContent
            };

            var userPrompt = $"Product data scraped from destination web page:\n{JsonSerializer.Serialize(inputPayload, PromptJsonOptions)}";

            return await _llmClient.CompleteJsonAsync<ExtractedProductDto>(systemPrompt, userPrompt, cancellationToken);
        }

        private async Task<(List<ProductImageModel> Images, int? PreviewImageId, FileUploadModel? PreviewModel, string Status)> ProcessImagesAsync(
            int userId,
            List<string>? candidateUrls,
            Uri sourcePageUri,
            bool autoDownload,
            int maxImages,
            string productName,
            List<string> warnings,
            CancellationToken cancellationToken)
        {
            var images = new List<ProductImageModel>();
            int? primaryImageId = null;
            FileUploadModel? primaryModel = null;

            if (candidateUrls == null || candidateUrls.Count == 0 || !autoDownload)
            {
                return (images, null, null, "No images selected for download.");
            }

            var urlsToProcess = candidateUrls
                .Distinct()
                .Take(maxImages)
                .ToList();

            var downloadedCount = 0;

            for (var i = 0; i < urlsToProcess.Count; i++)
            {
                var imgUrl = urlsToProcess[i];
                try
                {
                    if (!Uri.TryCreate(sourcePageUri, imgUrl, out var fullImgUri)) continue;

                    using var imgReq = new HttpRequestMessage(HttpMethod.Get, fullImgUri);
                    imgReq.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                    imgReq.Headers.Referrer = sourcePageUri;

                    using var imgResp = await _httpClient.SendAsync(imgReq, cancellationToken);
                    if (!imgResp.IsSuccessStatusCode) continue;

                    var bytes = await imgResp.Content.ReadAsByteArrayAsync(cancellationToken);
                    if (bytes.Length < 1024) continue; // Skip tiny tracker pixels

                    var extension = DetectImageExtension(bytes, imgResp.Content.Headers.ContentType?.MediaType, fullImgUri.AbsolutePath);
                    var cleanFileName = $"ai-import-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6]}{extension}";

                    var uploadModel = new FileUploadModel
                    {
                        FileName = cleanFileName,
                        Alt = productName,
                        Tags = "ai-imported"
                    };

                    var uploadResult = await _fileStorageService.UploadFromBytesAsync(
                        userId,
                        uploadModel,
                        "Product",
                        bytes,
                        cancellationToken);

                    if (uploadResult.Succeeded && uploadResult.Data != null)
                    {
                        var fileId = uploadResult.Data.Id;
                        if (primaryImageId == null)
                        {
                            primaryImageId = fileId;
                            primaryModel = uploadResult.Data;
                        }

                        images.Add(new ProductImageModel
                        {
                            ImageId = fileId,
                            DisplayOrder = i
                        });
                        downloadedCount++;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to download product image from {ImageUrl}", imgUrl);
                    warnings.Add($"Image download failed: {imgUrl}");
                }
            }

            var status = $"Extracted {urlsToProcess.Count} image candidate(s); successfully uploaded {downloadedCount}.";
            return (images, primaryImageId, primaryModel, status);
        }

        private static string DetectImageExtension(byte[] bytes, string? mediaType, string path)
        {
            if (bytes.Length >= 4)
            {
                // JPEG magic: FF D8 FF
                if (bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
                {
                    return ".jpg";
                }
                // PNG magic: 89 50 4E 47
                if (bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
                {
                    return ".png";
                }
                // GIF magic: 47 49 46 38 ("GIF8")
                if (bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x38)
                {
                    return ".gif";
                }
                // BMP magic: 42 4D ("BM")
                if (bytes[0] == 0x42 && bytes[1] == 0x4D)
                {
                    return ".bmp";
                }
            }

            if (mediaType != null)
            {
                if (mediaType.Contains("jpeg") || mediaType.Contains("jpg")) return ".jpg";
                if (mediaType.Contains("png")) return ".png";
                if (mediaType.Contains("gif")) return ".gif";
                if (mediaType.Contains("bmp")) return ".bmp";
            }

            var ext = Path.GetExtension(path);
            if (!string.IsNullOrEmpty(ext))
            {
                var lower = ext.ToLowerInvariant();
                if (lower == ".jpg" || lower == ".jpeg" || lower == ".png" || lower == ".gif" || lower == ".bmp")
                {
                    return lower == ".jpeg" ? ".jpg" : lower;
                }
            }

            return ".jpg";
        }

        private ProductModel BuildProductModel(
            int userId,
            ExtractedProductDto dto,
            List<int> categoryIds,
            List<int> attributeIds,
            List<CategoryModel> availableCategories,
            List<ProductImageModel> images,
            int? primaryImageId,
            FileUploadModel? primaryImageModel,
            string sourceUrl,
            bool onlyContentAndSeo)
        {
            var now = DateTime.UtcNow;
            var safeSlug = HydraHelper.Slugify(dto.Slug ?? dto.Name);
            if (string.IsNullOrWhiteSpace(safeSlug))
            {
                safeSlug = $"item-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6]}";
            }

            var sku = !string.IsNullOrWhiteSpace(dto.Sku)
                ? dto.Sku.Trim()
                : $"KT-{now:yyyyMM}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

            var shortDesc = dto.ShortDescription ?? string.Empty;
            var fullDesc = dto.FullDescriptionHtml ?? dto.ShortDescription ?? string.Empty;
            var metaTitle = dto.MetaTitle ?? dto.Name;
            var metaDesc = dto.MetaDescription ?? (shortDesc.Length > 155 ? shortDesc.Substring(0, 155) : shortDesc);
            var metaKeywords = dto.MetaKeywords ?? string.Empty;

            return new ProductModel
            {
                CreateUserId = userId,
                Name = dto.Name,
                SKU = sku,
                Slug = safeSlug,
                ShortDescription = shortDesc,
                FullDescription = fullDesc,
                MetaTitle = metaTitle,
                MetaDescription = metaDesc,
                MetaKeywords = metaKeywords,
                AdminComment = $"Imported via AI One-Click from: {sourceUrl} on {now:yyyy-MM-dd HH:mm} UTC",
                Published = false, // Draft: requires admin review before publishing
                Deleted = false,
                AllowCustomerReviews = true,
                DisplayStockQuantity = true,
                NotifyAdminForQuantityBelow = true,
                MinStockQuantity = 5,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = 10,
                DeliveryDateType = DeliveryDateType.ThreeDays,
                CurrencyType = CurrencyType.Toman,
                MeasureType = MeasureType.Number,
                TaxCategoryId = 1,
                CreatedOnUtc = now,
                AvailableStartDateTimeUtc = now,
                CategoryIds = categoryIds,
                CategoryNames = availableCategories.Where(c => categoryIds.Contains(c.Id)).Select(c => c.Name).ToList(),
                AttributeIds = attributeIds,
                Images = images,
                ImagePreviewId = primaryImageId,
                ImagePreview = primaryImageModel,
                StockQuantity = 0,
                Variants = onlyContentAndSeo ? new List<ProductVariantModel>() : new List<ProductVariantModel>
                {
                    new()
                    {
                        SKU = sku,
                        SellPrice = dto.SuggestedPrice ?? 0,
                        OldSellPrice = 0,
                        ProductInventory = new ProductInventoryModel
                        {
                            StockQuantity = 0,
                            ReservedQuantity = 0
                        }
                    }
                }
            };
        }

        private List<CategoryModel> GetAvailableCategories()
        {
            try
            {
                var res = _categoryService.GetListForSelect();
                return res.Succeeded && res.Data != null ? res.Data : new List<CategoryModel>();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to retrieve category list for AI taxonomy matching");
                return new List<CategoryModel>();
            }
        }

        private static List<int> MapCategoryIds(List<string>? matchedNames, List<CategoryModel> available)
        {
            var ids = new List<int>();
            if (matchedNames == null || matchedNames.Count == 0) return ids;

            foreach (var name in matchedNames)
            {
                var match = available.FirstOrDefault(c =>
                    string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase) ||
                    (c.Name != null && c.Name.Contains(name, StringComparison.OrdinalIgnoreCase)));

                if (match != null && !ids.Contains(match.Id))
                {
                    ids.Add(match.Id);
                }
            }

            return ids;
        }

        private List<int> MapAttributeIds(string? ageKey)
        {
            var ids = new List<int>();
            if (string.IsNullOrWhiteSpace(ageKey)) return ids;

            try
            {
                var res = _productAttributeService.GetListForSelect();
                if (res.Succeeded && res.Data != null)
                {
                    var match = res.Data.FirstOrDefault(a =>
                        string.Equals(a.Key, ageKey, StringComparison.OrdinalIgnoreCase) ||
                        (a.DisplayName != null && a.DisplayName.Contains(ageKey, StringComparison.OrdinalIgnoreCase)));

                    if (match != null)
                    {
                        ids.Add(match.Id);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to retrieve product attributes for age matching");
            }

            return ids;
        }

        private static ScrapedPageData CreateFallbackScrapedData(Uri uri)
        {
            var hostPart = uri.Host.Replace("www.", "");
            return new ScrapedPageData
            {
                Title = $"Product from {hostPart}",
                Description = $"Imported product from {uri}",
                BodyTextExcerpt = string.Empty,
                RawExtractedContent = string.Empty
            };
        }

        private static ExtractedProductDto BuildFallbackExtractedDto(ScrapedPageData scraped)
        {
            var title = !string.IsNullOrWhiteSpace(scraped.Title) ? scraped.Title : "محصول جدید کلات‌شاپ";
            var raw = !string.IsNullOrWhiteSpace(scraped.RawExtractedContent)
                ? scraped.RawExtractedContent
                : (!string.IsNullOrWhiteSpace(scraped.Description) ? scraped.Description : "توضیحات محصول در حال تکمیل است.");

            var cleanDesc = raw.Length > 2000 ? raw.Substring(0, 2000) : raw;
            var summary = scraped.Description;
            if (string.IsNullOrWhiteSpace(summary))
            {
                summary = cleanDesc.Length > 160 ? cleanDesc.Substring(0, 160) + "..." : cleanDesc;
            }

            var htmlBuilder = new StringBuilder();
            htmlBuilder.Append($"<p>{WebUtility.HtmlEncode(cleanDesc)}</p>");
            if (scraped.FeatureBullets.Count > 0)
            {
                htmlBuilder.Append("<h3>ویژگی‌های کلیدی</h3><ul>");
                foreach (var bullet in scraped.FeatureBullets.Take(6))
                {
                    htmlBuilder.Append($"<li>{WebUtility.HtmlEncode(bullet)}</li>");
                }
                htmlBuilder.Append("</ul>");
            }
            if (!string.IsNullOrWhiteSpace(scraped.Specifications))
            {
                htmlBuilder.Append($"<h3>مشخصات و اقلام همراه</h3><p>{WebUtility.HtmlEncode(scraped.Specifications)}</p>");
            }

            return new ExtractedProductDto
            {
                Name = title,
                Slug = HydraHelper.Slugify(title),
                ShortDescription = summary,
                FullDescriptionHtml = htmlBuilder.ToString(),
                MetaTitle = $"{title} | کلات‌شاپ",
                MetaDescription = summary.Length > 155 ? summary.Substring(0, 155) : summary,
                MetaKeywords = "خرید لباس, پوشاک, خرید لباس آنلاین, کلات شاپ",
                SuggestedPrice = scraped.Price,
                Brand = scraped.Brand,
                ImageUrls = scraped.ImageUrls
            };
        }

        private class ScrapedPageData
        {
            public string Title { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public string? Sku { get; set; }
            public string? Brand { get; set; }
            public decimal? Price { get; set; }
            public List<string> ImageUrls { get; set; } = new();
            public string BodyTextExcerpt { get; set; } = string.Empty;
            public string RawExtractedContent { get; set; } = string.Empty;
            public string TargetedDescriptionText { get; set; } = string.Empty;
            public List<string> FeatureBullets { get; set; } = new();
            public string Specifications { get; set; } = string.Empty;
        }
    }
}
