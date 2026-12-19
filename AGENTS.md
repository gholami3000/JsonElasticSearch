# AGENTS.md
# Project Specification: JsonElasticSearch

## 1. Project Goal

Build a complete, small, production-conscious ASP.NET Core Web Application using .NET 10.

The application allows users to:

1. Upload one JSON file.
2. Preview its structure and discover available fields.
3. Select which fields should be displayed in search results.
4. Import the JSON records into Elasticsearch.
5. Search the imported dataset instantly as the user types.
6. Support typo-tolerant (Fuzzy) search.
7. Display only the fields selected during the import process.

Elasticsearch must be the ONLY storage and search engine.

Do not use:
- Entity Framework Core
- SQL Server or any relational database
- SQLite
- Repository Pattern
- NEST Elasticsearch client
- Any alternative database or persistent storage

Use the official `Elastic.Clients.Elasticsearch` NuGet package.

Generate the complete working project, including all source files, configuration, frontend, error handling, and README documentation.

Do not leave TODOs, placeholders, or incomplete implementations.

---

## 2. Technology Stack

### Backend
- .NET 10
- ASP.NET Core Minimal Hosting (`Program.cs`)
- ASP.NET Core Controllers for API endpoints
- `Elastic.Clients.Elasticsearch` NuGet package
- Built-in dependency injection
- System.Text.Json
- Asynchronous programming
- Streaming JSON processing
- Elasticsearch Bulk API

### Frontend
- Static HTML
- Bootstrap 5.3 via CDN
- jQuery 3.x via CDN
- Custom JavaScript
- No Razor Views
- No SPA frameworks
- No React, Angular, or Vue

The default HTML element must be:

`<html lang="fa" dir="rtl" data-bs-theme="dark">`

All user-facing interface text must be in Persian (Farsi).

---

## 3. Project Structure

Use the following simple structure:

JsonElasticSearch/
│
├── Controllers/
│   ├── ImportController.cs
│   └── SearchController.cs
│
├── Models/
│   ├── DatasetDocument.cs
│   ├── ImportResult.cs
│   └── SearchResult.cs
│
├── Services/
│   ├── ElasticsearchService.cs
│   ├── JsonImportService.cs
│   └── PersianNormalizer.cs
│
├── Options/
│   └── ElasticsearchOptions.cs
│
├── wwwroot/
│   ├── index.html
│   ├── css/
│   │   └── app.css
│   └── js/
│       └── app.js
│
├── Program.cs
├── appsettings.json
├── appsettings.Development.json
├── JsonElasticSearch.csproj
└── README.md

Do not introduce unnecessary architectural layers, repositories, generic abstractions, or additional projects.

---

## 4. JSON Input Requirements

The application must support these two JSON formats.

### Format A: Root Array

```json
[
  {
    "id": 1,
    "title": "آموزش برنامه نویسی",
    "description": "آموزش سی شارپ"
  },
  {
    "id": 2,
    "title": "آموزش پایگاه داده",
    "description": "آموزش Elasticsearch"
  }
]
```

### Format B: Root Object Containing data

```json
{
  "metadata": {
    "source": "sample"
  },
  "data": [
    {
      "id": 1,
      "title": "آموزش برنامه نویسی",
      "description": "آموزش سی شارپ"
    }
  ]
}
```

For Format B, only records inside the `data` array should be imported.

The metadata must not be imported as a document.

Each record must be a JSON object.

Validate the JSON structure before starting the import.

Return meaningful Persian error messages for invalid JSON, unsupported structures, empty datasets, and invalid records.

Do not load the entire JSON file into memory.

Use streaming JSON parsing and process records incrementally.

---

## 5. Import Workflow

Import must consist of two separate stages.

### Stage 1: Preview

Endpoint:

`POST /api/import/preview`

Accept a JSON file using multipart/form-data.

Responsibilities:

1. Validate the uploaded file.
2. Read and inspect the JSON structure.
3. Identify whether the root is an array or an object containing a `data` array.
4. Extract available field paths from the records.
5. Support nested objects and arrays.
6. Return the available field paths to the frontend.
7. Do not create an Elasticsearch index.
8. Do not import any documents.

Example response:

```json
{
  "success": true,
  "fields": [
    "id",
    "title",
    "description",
    "category",
    "details.brand",
    "details.description"
  ]
}
```

For preview, inspect a bounded sample of records instead of reading the entire file into memory.

Support nested field discovery using dot notation.

The preview process must be memory-efficient.

### Stage 2: Import

Endpoint:

`POST /api/import`

Accept:
- JSON file
- Selected display fields

Use multipart/form-data.

Responsibilities:

1. Validate the JSON file again.
2. Validate the selected fields against the discovered JSON structure.
3. Generate a unique, valid Elasticsearch index name.
4. Create the Elasticsearch index.
5. Define the Elasticsearch mapping.
6. Stream JSON records.
7. Generate `searchContent` for each record.
8. Normalize only `searchContent`.
9. Preserve original JSON fields.
10. Store the selected display fields alongside the original record.
11. Import records using Elasticsearch Bulk API.
12. Return the import summary.

Do not keep all records in memory.

Use configurable Bulk batch sizes.

Handle partial Bulk API failures correctly.

If import fails, delete the newly created incomplete index.

Do not delete the currently active dataset until the new import has completed successfully.

After successful import:
- Set the newly imported index as the active dataset.
- Delete the previously active index.
- Return the number of successfully imported records.

The application must never report a successful import if some records failed.

If deletion of the previous index fails after a successful new import, report the cleanup problem without losing access to the new active dataset.

---

## 6. Elasticsearch Document Structure

Use a document structure similar to:

```json
{
  "id": "unique-document-id",
  "originalData": {
    "id": 125,
    "title": "محصول",
    "details": {
      "brand": "سامسونگ",
      "description": "گوشی موبایل"
    }
  },
  "searchContent": "محصول سامسونگ گوشی موبایل",
  "displayData": {
    "id": 125,
    "title": "محصول",
    "details.brand": "سامسونگ"
  }
}
```

Requirements:

- `originalData` must preserve the original JSON record.
- `searchContent` must be generated automatically.
- `displayData` must contain only the fields selected by the user.
- Nested selected fields must be supported.
- The original JSON must never be modified.
- The normalized search text must not replace the original field values.

Use appropriate Elasticsearch mappings.

Use:
- `searchContent` as a searchable text field.
- `originalData` as a non-indexed object where practical.
- `displayData` as a non-indexed object where practical.
- `id` as the document identifier.

Avoid unnecessary indexing of original JSON fields.

Preserve the original JSON structure in `originalData`.

For display fields, preserve a predictable representation that the frontend can render dynamically.

---

## 7. Search Content Generation

Implement recursive extraction of text values from the JSON document.

Example input:

```json
{
  "id": 125,
  "title": "محصول",
  "details": {
    "brand": "سامسونگ",
    "description": "گوشی موبایل"
  },
  "tags": [
    "موبایل",
    "الکترونیک"
  ],
  "price": 25000000,
  "active": true
}
```

Generated searchContent:

```text
محصول سامسونگ گوشی موبایل موبایل الکترونیک
```

Rules:

1. Extract all string values.
2. Recursively inspect nested objects.
3. Recursively inspect arrays.
4. Ignore property names.
5. Ignore numeric values.
6. Ignore Boolean values.
7. Ignore null values.
8. Remove unnecessary whitespace.
9. Join extracted strings with a single space.
10. Normalize the final text using PersianNormalizer.

Do not include JSON property names in searchContent.

Do not include generated searchContent inside originalData.

---

## 8. Persian Text Normalization

Implement a dedicated PersianNormalizer service.

Normalization must be applied ONLY to searchContent and search queries.

At minimum:

- Replace Arabic Yeh `ي` with Persian Yeh `ی`.
- Replace Arabic Kaf `ك` with Persian Kaf `ک`.
- Remove unnecessary whitespace.
- Normalize repeated spaces.
- Trim the final string.

Do not modify originalData or displayData.

The same normalization logic must be used for imported searchContent and user search queries.

Keep normalization deterministic and consistent.

---

## 9. Elasticsearch Index Management

Use one separate Elasticsearch index per imported dataset.

Example:

```text
dataset_20261219_001
dataset_20261219_002
```

Requirements:

- Generate valid lowercase index names.
- Ensure unique index names.
- Create the index before importing.
- Define mappings explicitly.
- Use Bulk API for importing documents.
- Support configurable batch size.
- Handle Elasticsearch connection errors.
- Handle partial bulk failures.
- Delete incomplete indexes after failed imports.
- Maintain only one active dataset.
- Delete the previous active index only after the new import succeeds.

No dataset history UI is required.

The active index name may be kept in application memory because only one active dataset is required and persistent metadata storage is prohibited.

Clearly document that restarting the application resets active dataset tracking and explain the implications.

Ensure import operations are coordinated so concurrent imports cannot accidentally delete the wrong active index.

---

## 10. Search API

Endpoint:

`GET /api/search?q=search-term&page=1&pageSize=20`

Requirements:

1. Search only in the active Elasticsearch index.
2. Normalize the incoming search query.
3. Search only the `searchContent` field.
4. Do not search inside originalData.
5. Return only `displayData` for each matching record.
6. Return pagination information.
7. Return total matching records.
8. Support empty queries gracefully.
9. Return an appropriate response if no dataset is active.
10. Sort results by Elasticsearch relevance score.
11. Support Fuzzy Search.

Use Elasticsearch query DSL through `Elastic.Clients.Elasticsearch`.

Do not perform in-memory filtering.

The search must execute inside Elasticsearch.

### Example response

```json
{
  "success": true,
  "total": 2,
  "page": 1,
  "pageSize": 20,
  "items": [
    {
      "id": "document-id",
      "displayData": {
        "id": 125,
        "title": "محصول"
      }
    }
  ]
}
```

---

## 11. Fuzzy Search Requirements

Implement typo-tolerant search using Elasticsearch Fuzzy Match queries.

The search strategy must combine regular Match queries and Fuzzy Match queries.

### Search strategy

Use a bool query with `should` clauses.

The first clause must perform a regular Match query.

The second clause must perform a Fuzzy Match query.

Set:

`minimum_should_match = 1`

### Regular Match

- Search in `searchContent`.
- Give regular matches a higher relevance boost.
- Prioritize exact and normal text matches.

### Fuzzy Match

Configure:

- `fuzziness: AUTO`
- `prefix_length: 1`
- `max_expansions: 50`
- A lower boost than the regular Match query.

### Short query handling

Avoid fuzzy matching for very short search terms.

For example:
- Terms shorter than 3 characters should use regular matching only.
- Terms with sufficient length can use both regular and fuzzy matching.

### Additional requirements

1. Apply Persian normalization before executing the query.
2. Preserve pagination.
3. Preserve relevance-based sorting.
4. Keep all search execution inside Elasticsearch.
5. Do not implement Levenshtein distance or fuzzy matching in application memory.
6. Make query boosts configurable where practical.
7. Avoid unnecessarily expensive fuzzy searches.
8. Use the correct query API for the selected `Elastic.Clients.Elasticsearch` package version.

### Expected behavior

| Search query | Indexed text | Expected behavior |
|---|---|---|
| سامسونگ | سامسونگ | Exact match |
| سامسونک | سامسونگ | Fuzzy match |
| الکترونیک | الکترونیک | Exact match |
| پروگرامینگ | پروگرامینگ | Exact match |
| برنامه نویسی | برنامه‌نویسی | Depends on normalization and analyzer configuration |

Important:

Fuzzy Search is not a replacement for Persian language analysis.

Do not claim that fuzzy matching automatically handles:
- Persian stemming
- Synonyms
- Half-space variations
- Semantic similarity
- Different word forms

Keep the initial implementation simple and document these limitations.

---

## 12. Frontend Requirements

Create a clean, responsive, dark-themed Persian RTL interface.

The application must contain the following sections.

### Section A: JSON Upload

- File input accepting `.json`.
- Upload and preview button.
- Display selected filename.
- Display file size.
- Display validation errors in Persian.

### Section B: Display Field Selection

After successful preview:

- Display discovered field paths.
- Allow selecting multiple fields using checkboxes.
- Allow selecting all fields.
- Allow clearing all selections.
- Require at least one selected display field.
- Show the selected field count.

### Section C: Import

- Start Import button.
- Loading indicator.
- Disable duplicate submissions.
- Display import progress if available.
- Display total imported documents.
- Display active dataset information.
- Display errors in Persian.

Do not invent import progress percentages if the backend cannot provide accurate progress.

### Section D: Live Search

After successful import:

- Display a search input.
- Trigger search while the user types.
- Use jQuery Ajax.
- Implement a configurable debounce delay (default 400 milliseconds).
- Avoid sending duplicate queries.
- Cancel or ignore outdated requests.
- Support pagination.
- Display result count.
- Display results dynamically.

Render result fields dynamically based on `displayData`.

Do not hardcode dataset-specific field names.

All dynamic text must be rendered safely to prevent XSS.

Use Persian labels and RTL layout throughout.

### UI Requirements

- Dark theme by default.
- Bootstrap 5.3.
- Responsive design.
- Clean spacing and typography.
- Clear loading and empty states.
- Persian error messages.
- No unnecessary dashboard or analytics sections.

The application should be a single-page interface, not a multi-page website.

---

## 13. API Design

Implement these endpoints:

| Method | Endpoint | Purpose |
|---|---|---|
| POST | /api/import/preview | Preview JSON and discover fields |
| POST | /api/import | Import JSON |
| GET | /api/search | Search active dataset |
| GET | /api/import/status | Return active dataset status |

The status endpoint should return:

- Whether a dataset is active.
- Active index name.
- Imported document count.

Do not add unnecessary APIs.

Use appropriate HTTP status codes and consistent JSON response structures.

---

## 14. Configuration

Use appsettings.json for Elasticsearch configuration.

Example:

```json
{
  "Elasticsearch": {
    "Url": "http://localhost:9200",
    "Username": "",
    "Password": "",
    "BulkBatchSize": 500,
    "MaxFileSizeMB": 200,
    "SearchDebounceMs": 400,
    "DefaultPageSize": 20,
    "MaxPageSize": 100,
    "RegularMatchBoost": 3.0,
    "FuzzyMatchBoost": 1.0,
    "FuzzyPrefixLength": 1,
    "FuzzyMaxExpansions": 50,
    "EnableFuzzySearch": true,
    "MinimumFuzzyTermLength": 3
  }
}
```

Use strongly typed ElasticsearchOptions.

Register dependencies using built-in dependency injection.

Support Elasticsearch authentication when credentials are configured.

Do not hardcode credentials.

Validate configuration at application startup.

Do not expose passwords or credentials in logs or API responses.

---

## 15. Error Handling and Validation

Implement proper validation and meaningful Persian error messages.

Handle at least:

- Missing file.
- Invalid file extension.
- File exceeding maximum configured size.
- Invalid JSON syntax.
- Unsupported JSON structure.
- Empty dataset.
- Invalid record types.
- Missing selected fields.
- Elasticsearch unavailable.
- Index creation failure.
- Bulk import failure.
- Search request failure.
- No active dataset.
- Concurrent import attempts.

Use appropriate HTTP status codes.

Log technical exceptions using ILogger.

Do not expose stack traces or sensitive Elasticsearch credentials to the frontend.

Use CancellationToken where appropriate.

---

## 16. Program.cs

Use ASP.NET Core Minimal Hosting.

Configure:

- Controllers
- Static files
- Default file serving
- Dependency injection
- Elasticsearch client
- Options binding
- Error handling
- Logging

The application must serve `wwwroot/index.html` at the root URL.

Do not use Razor or MVC views.

---

## 17. README.md

Write a complete Persian README containing:

1. Project introduction.
2. Architecture overview.
3. Requirements.
4. .NET 10 installation.
5. Elasticsearch installation and startup.
6. Configuration instructions.
7. Running the application.
8. API documentation with examples.
9. JSON input format examples.
10. Import workflow.
11. Search workflow.
12. Fuzzy Search behavior and limitations.
13. Elasticsearch index management.
14. Error handling.
15. Limitations and assumptions.

Include exact commands required to run the application.

---

## 18. Code Quality Requirements

- Use async/await throughout I/O operations.
- Use CancellationToken where appropriate.
- Follow standard C# naming conventions.
- Keep services focused and simple.
- Avoid unnecessary abstractions.
- Use dependency injection.
- Use structured logging.
- Add XML documentation to important public methods where useful.
- Ensure correct resource disposal.
- Avoid loading large files entirely into memory.
- Avoid deprecated Elasticsearch clients.
- Ensure compatibility with .NET 10 and the selected Elastic.Clients.Elasticsearch version.
- Do not invent APIs or methods that do not exist in the selected NuGet package version.
- Verify Elasticsearch API calls against the actual installed package version.
- Ensure all files compile together.

---

## 19. Final Deliverables

Generate every file required by the project.

The final output must include:

- Complete .NET 10 project.
- All controllers.
- All models.
- All services.
- Complete frontend HTML.
- Complete CSS.
- Complete JavaScript.
- Configuration files.
- Full Persian README.
- Working Elasticsearch integration.
- Fuzzy Search implementation.

Do not stop after generating the project structure.

Do not provide pseudocode.

Do not leave placeholder implementations.

The project must be buildable and runnable after Elasticsearch is configured and running.

---

## 20. Build and Verification

After generating all files:

1. Restore NuGet packages.
2. Run `dotnet build`.
3. Fix all compilation errors.
4. Verify Elasticsearch client compatibility.
5. Verify all API routes.
6. Verify JSON preview functionality.
7. Verify streaming import.
8. Verify Bulk API handling.
9. Verify Persian normalization.
10. Verify regular search.
11. Verify fuzzy search.
12. Verify dynamic display fields.
13. Verify frontend Ajax interactions.
14. Verify error handling.

Do not claim a feature is tested if it has not actually been tested.

At the end, provide:

1. Final project tree.
2. NuGet dependencies and versions.
3. Build command.
4. Run command.
5. Any important implementation assumptions.
6. Any remaining limitations.