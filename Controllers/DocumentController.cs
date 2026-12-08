using Microsoft.AspNetCore.Mvc;
using Microsoft.SemanticKernel.ChatCompletion;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace RAG_API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DocumentController : ControllerBase
{
    private readonly IChatCompletionService _chatCompletionService;
    private readonly IConfiguration _configuration;

    private static string _uploadedDocumentText = @"
        Enterprise Service Level Agreement (SLA)
        1. Service Availability: The Provider guarantees a 99.9% uptime for the API services per calendar month.
        2. Penalties for Non-Compliance: If the uptime falls below 99.9% but is above 99.0%, the Customer is entitled to a 10% credit. If the uptime falls below 99.0%, the Customer is entitled to a 30% credit.
        3. Support Response Times: Priority 1 (Critical) issues will receive a response within 1 hour. Priority 2 (High) within 4 hours. Priority 3 (Standard) within 24 hours.
        4. Termination: Either party may terminate this agreement with 30 days written notice.";

    public DocumentController(IChatCompletionService chatCompletionService, IConfiguration configuration)
    {
        _chatCompletionService = chatCompletionService;
        _configuration = configuration;
    }

    [HttpPost("upload")]
    public IActionResult UploadDocument(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest("No file was uploaded.");

        string extractedText = string.Empty;

        try
        {
            using var stream = file.OpenReadStream();
            using var pdfDocument = PdfDocument.Open(stream);
            foreach (var page in pdfDocument.GetPages())
            {
                extractedText += ContentOrderTextExtractor.GetText(page) + "\n";
            }

            _uploadedDocumentText = extractedText;

            return Ok(new
            {
                Message = "Document uploaded and parsed successfully.",
                FileName = file.FileName,
                TotalCharacters = extractedText.Length,
                ExtractedTextPreview = extractedText[..Math.Min(extractedText.Length, 300)] + "..."
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Failed to parse PDF: {ex.Message}");
        }
    }

    [HttpPost("chat")]
    public async Task<IActionResult> ChatWithDocument([FromBody] string userQuery)
    {
        if (string.IsNullOrWhiteSpace(userQuery))
            return BadRequest("Query cannot be empty.");

        var chatHistory = new ChatHistory();
        chatHistory.AddSystemMessage(
            "You are a strict enterprise document assistant. " +
            "Answer the user's question USING ONLY the provided document text. " +
            "If the answer is not contained in the provided text, reply EXACTLY with: " +
            "'I cannot answer this based on the provided document.'");

        chatHistory.AddSystemMessage($"DOCUMENT TEXT:\n{_uploadedDocumentText}");
        chatHistory.AddUserMessage(userQuery);

        try
        {
            var response = await _chatCompletionService.GetChatMessageContentAsync(chatHistory);

            return Ok(new
            {
                Provider = _configuration["LLMConnection"],
                Query = userQuery,
                Answer = response.Content
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error communicating with LLM: {ex.Message}");
        }
    }
    
[HttpPost("summarize")]
[Consumes("multipart/form-data")]
public async Task<IActionResult> SummarizePdf(
    IFormFile file,
    [FromForm] string? requiredItems = null)
{
    if (file == null || file.Length == 0)
        return BadRequest("Please upload a valid PDF file.");

    if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        return BadRequest("Only PDF files are supported.");

    int pageCount;
    var extractedText = new System.Text.StringBuilder();

    try
    {
        using var stream = file.OpenReadStream();
        using var pdfDocument = PdfDocument.Open(stream);

        pageCount = pdfDocument.NumberOfPages;
        if (pageCount < 1 || pageCount > 20)
        {
            return BadRequest($"PDF must be between 1 and 20 pages. Uploaded file has {pageCount} pages.");
        }

        foreach (var page in pdfDocument.GetPages())
        {
            extractedText.AppendLine($"--- Page {page.Number} ---");
            extractedText.AppendLine(ContentOrderTextExtractor.GetText(page));
        }
    }
    catch (Exception ex)
    {
        return StatusCode(500, $"Failed to parse PDF: {ex.Message}");
    }

    var focusInstruction = string.IsNullOrWhiteSpace(requiredItems)
    ? "Provide a concise one-page executive summary covering: Executive Overview, Key Terms/Numbers, Deadlines/Milestones, and Action Items."
    : $"Extract and summarize ONLY the following required items so the entire output fits cleanly on one page: {requiredItems}. Do NOT include any other sections or topics from the document.";

    /*var focusInstruction = string.IsNullOrWhiteSpace(requiredItems)
        ? "Provide a concise one-page executive summary covering: Executive Overview, Key Terms/Numbers, Deadlines/Milestones, and Action Items."
        : $"Extract and summarize ONLY the following required items so the entire output fits cleanly on one page: {requiredItems}.";
*/
    var chatHistory = new ChatHistory();
    chatHistory.AddSystemMessage(
        "/no_think " +
        "You are an enterprise document summarization assistant. " +
        "Produce a crisp, structured one-page summary (maximum 400 words) using ONLY the provided PDF text. " +
        "Use clear headings and concise bullet points. Do not invent facts not present in the document. " +
        focusInstruction);

    chatHistory.AddUserMessage($"PDF CONTENT ({pageCount} pages):\n{extractedText}");

    try
    {
        var response = await _chatCompletionService.GetChatMessageContentAsync(chatHistory);

        return Ok(new
        {
            Provider = _configuration["LLMConnection"],
            FileName = file.FileName,
            PagesProcessed = pageCount,
            RequiredItems = string.IsNullOrWhiteSpace(requiredItems) ? "Default One-Page Executive Summary" : requiredItems,
            OnePageSummary = response.Content
        });
    }
    catch (Exception ex)
    {
        return StatusCode(500, $"Error summarizing PDF with LLM: {ex.Message}");
    }
}
}