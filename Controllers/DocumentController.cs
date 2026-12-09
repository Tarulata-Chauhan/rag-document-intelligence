using System.Text;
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

    public DocumentController(IChatCompletionService chatCompletionService, IConfiguration configuration)
    {
        _chatCompletionService = chatCompletionService;
        _configuration = configuration;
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
        var extractedText = new StringBuilder();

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

        var chatHistory = new ChatHistory();
        chatHistory.AddSystemMessage(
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
                RequiredItems = string.IsNullOrWhiteSpace(requiredItems)
                    ? "Default One-Page Executive Summary"
                    : requiredItems.Trim(),
                OnePageSummary = response.Content
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Error summarizing PDF with LLM: {ex.Message}");
        }
    }
}
