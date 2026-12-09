# RAG Document Intelligence API

An enterprise-grade Retrieval-Augmented Generation (RAG) Web API built with **.NET 8** and **Microsoft Semantic Kernel**.

This project demonstrates how to securely integrate Large Language Models (LLMs)—both cloud (**OpenAI**) and local (**Ollama**)—with proprietary unstructured data (PDFs) to create an intelligent, grounded document assistant. It solves the common enterprise problem of AI hallucination by strictly restricting the model to answer queries and generate summaries based exclusively on the uploaded document context.

## Architecture & Flow

1. **Ingestion:** Upload a PDF document via the REST API (`multipart/form-data`).

2. **Parsing:** Extracts multi-page text synchronously while preserving layout semantics using `UglyToad.PdfPig`.

3. **Configurable LLM Orchestration:** `Program.cs` reads `LLMConnection` (`"openai"` or `"localllm"`) to register either OpenAI or a local Ollama OpenAI-compatible endpoint (`http://localhost:11434/v1`) with an extended 5-minute `HttpClient` / `NetworkTimeout` for local inference stability.

4. **Grounded Generation & Summarization:** Microsoft Semantic Kernel orchestrates strict prompt grounding—forcing the model to rely only on the provided document, safely reject out-of-scope questions, or produce targeted one-page executive summaries.

## Tech Stack

* **Framework:** .NET 8 ASP.NET Core Web API

* **AI Orchestration:** Microsoft Semantic Kernel

* **LLM Providers (Switchable):**

  * **Cloud:** OpenAI (`gpt-4o-mini`)

  * **Local:** Ollama (`llama3.2:3b`, `llama3.2:1b`, or `qwen3:8b`) via OpenAI-compatible API

* **Document Parsing:** `UglyToad.PdfPig`

* **API Documentation:** Swagger / OpenAPI (served at root in Development)

* **Containerization:** Docker (`Dockerfile` included)

## Getting Started

### Prerequisites

* [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

* **For Cloud Mode (`openai`):** An active OpenAI API Key

* **For Local Mode (`localllm`):** [Ollama](https://ollama.com/) installed locally with a pulled model (e.g., `ollama pull llama3.2:3b`)

### Installation & Configuration

1. **Clone the repository:**

   ```
   git clone https://github.com/Tarulata-Chauhan/rag-document-intelligence.git
   cd rag-document-intelligence
   
   ```

2. **Restore dependencies:**

   ```
   dotnet restore
   
   ```

3. **Choose your LLM provider:**
   In `appsettings.json` (or `appsettings.Development.json`), set `"LLMConnection"` to `"localllm"` or `"openai"`:

   ```
   {
     "LLMConnection": "localllm",
     "OpenAI": {
       "ApiKey": "YOUR_OPENAI_API_KEY_HERE",
       "ModelId": "gpt-4o-mini"
     },
     "LocalLLM": {
       "ModelId": "llama3.2:3b",
       "Endpoint": "http://localhost:11434/v1"
     }
   }
   
   ```

4. **Configure secrets securely (when using OpenAI):**
   Store your real OpenAI key outside source control using `dotnet user-secrets` (or an untracked `appsettings.Development.json`):

   ```
   dotnet user-secrets init
   dotnet user-secrets set "OpenAI:ApiKey" "sk-your-actual-api-key"
   
   ```

5. **Run the application:**

   ```
   dotnet run --environment Development
   
   ```

   Open **`http://localhost:5000`** in your browser to access the interactive Swagger UI.

## 🔌 API Endpoints

### `POST /api/Document/upload`

Uploads a PDF file, extracts its text across all pages, and stores the document context in memory for querying.

* **Payload:** `multipart/form-data` (`file`)

* **Response:** Document metadata including page/character count and a text preview.

### `POST /api/Document/chat`

Submits a question against the uploaded document. The configured LLM evaluates the query strictly against the document context.

* **Payload:** `application/json` (string query)

* **Response:** A grounded AI-generated answer, or a safe rejection if the information is not present in the document.

### `POST /api/Document/summarize`

Generates a concise, one-page structured summary from a multi-page PDF, with optional targeted section extraction.

* **Payload:** `multipart/form-data` (`file`, optional `requiredItems` such as `"Pricing, SLA Uptime Credits"`)

* **Response:** JSON containing the active `provider`, `fileName`, `pagesProcessed`, `requiredItems`, and `onePageSummary`.

## Roadmap / Future Enhancements

* \[ \] **SQL Server Response Caching & Token Auditing:** Add Dapper + SQL Server (`CachedDocumentQueries` and `AiAuditLogs`) with deterministic SHA-256 request hashing, latency/token tracking, and `xUnit` test coverage.

* \[ \] **Vector Database Integration:** Replace in-memory context with Qdrant or PostgreSQL (`pgvector`) for multi-document semantic search.

* \[ \] **Token-Aware Chunking:** Implement overlapping text chunking with page-level metadata for large enterprise documents.

* \[ \] **Authentication & Authorization:** Secure endpoints with JWT Bearer tokens and role-based document isolation.

## License

This project is licensed under the terms of the `LICENSE` file in this repository.
