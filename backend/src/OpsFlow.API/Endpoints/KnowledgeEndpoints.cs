using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Models;
using OpsFlow.Application.Common.Security;
using OpsFlow.Application.Features.Knowledge.DTOs;
using OpsFlow.Domain.Entities;

namespace OpsFlow.API.Endpoints;

public static class KnowledgeEndpoints
{
    private const long MaxDocumentBytes = 10 * 1024 * 1024;
    private static readonly string[] AllowedExtensions = [".txt", ".md", ".pdf", ".json", ".csv", ".log"];
    private static readonly string[] TextExtractExtensions = [".txt", ".md", ".json", ".csv", ".log"];

    public static RouteGroupBuilder MapKnowledgeEndpoints(this RouteGroupBuilder apiV1)
    {
        var group = apiV1.MapGroup("/knowledge").WithTags("Knowledge Base");

        group.MapGet("/articles", async (
            string? q,
            string? category,
            string? status,
            IApplicationDbContext db,
            ICacheService cache,
            ICurrentTenantService currentTenant,
            CancellationToken ct) =>
        {
            var scope = $"kb:{currentTenant.OrganizationId}";
            var key = $"{q?.Trim() ?? ""}|{category?.Trim() ?? ""}|{status?.Trim() ?? ""}";

            var items = await cache.GetOrCreateAsync(scope, key, async innerCt =>
            {
                var query = db.KnowledgeArticles.AsNoTracking();

                if (!string.IsNullOrWhiteSpace(category))
                {
                    query = query.Where(a => a.Category == category);
                }

                if (!string.IsNullOrWhiteSpace(status))
                {
                    query = query.Where(a => a.Status == status);
                }

                if (!string.IsNullOrWhiteSpace(q))
                {
                    var term = q.Trim();
                    query = query.Where(a =>
                        a.Title.Contains(term) ||
                        a.ContentMarkdown.Contains(term) ||
                        (a.Tags != null && a.Tags.Contains(term)));
                }

                return await query
                    .OrderByDescending(a => a.PublishedAtUtc ?? a.CreatedAt)
                    .Take(100)
                    .Select(a => new
                    {
                        a.Id,
                        a.Title,
                        a.Slug,
                        a.Category,
                        a.Tags,
                        a.ContentMarkdown,
                        a.Status,
                        a.ViewCount,
                        a.HelpfulCount,
                        a.PublishedAtUtc,
                        a.CreatedAt,
                        Documents = a.Documents
                            .Where(d => !d.IsDeleted)
                            .Select(d => new { d.Id, d.FileName, d.ContentType, d.SizeBytes, d.Status })
                            .ToList()
                    })
                    .ToListAsync(innerCt);
            }, TimeSpan.FromMinutes(3), ct);

            return Results.Ok(items);
        })
        .RequireAuthorization(Permissions.KnowledgeRead);

        group.MapGet("/articles/{id:guid}", async (
            Guid id,
            IApplicationDbContext db,
            HttpContext http,
            CancellationToken ct) =>
        {
            var article = await db.KnowledgeArticles
                .Include(a => a.Documents)
                .FirstOrDefaultAsync(a => a.Id == id, ct);

            if (article is null) return ErrorResult("Article not found.", "ARTICLE_NOT_FOUND", 404, http);

            article.ViewCount++;
            await db.SaveChangesAsync(ct);

            return Results.Ok(new
            {
                article.Id,
                article.Title,
                article.Slug,
                article.Category,
                article.Tags,
                article.ContentMarkdown,
                article.Status,
                article.ViewCount,
                article.HelpfulCount,
                article.PublishedAtUtc,
                Documents = article.Documents
                    .Where(d => !d.IsDeleted)
                    .Select(d => new { d.Id, d.FileName, d.ContentType, d.SizeBytes, d.Status })
                    .ToList()
            });
        })
        .RequireAuthorization(Permissions.KnowledgeRead);

        group.MapPost("/articles", async (
            SaveKnowledgeArticleRequest request,
            IValidator<SaveKnowledgeArticleRequest> validator,
            IApplicationDbContext db,
            ICacheService cache,
            ICurrentTenantService currentTenant,
            IDateTimeProvider clock,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
            {
                var msg = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage).Distinct());
                return ErrorResult(msg, "VALIDATION_ERROR", 400, http);
            }

            var orgId = currentTenant.OrganizationId!.Value;
            var actorId = GetActorId(principal);
            var slug = ToSlug(request.Title);

            var article = new KnowledgeArticle
            {
                OrganizationId = orgId,
                Title = request.Title.Trim(),
                Slug = slug,
                Category = request.Category.Trim(),
                Tags = request.Tags?.Trim(),
                ContentMarkdown = request.ContentMarkdown,
                Status = request.Publish ? "Published" : "Draft",
                AuthorUserId = actorId,
                PublishedAtUtc = request.Publish ? clock.UtcNow : null
            };

            db.KnowledgeArticles.Add(article);
            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = orgId,
                ActorUserId = actorId,
                Action = "KnowledgeArticleCreated",
                EntityType = nameof(KnowledgeArticle),
                EntityId = article.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            await cache.InvalidateScopeAsync($"kb:{orgId}", ct);
            return Results.Created($"/api/v1/knowledge/articles/{article.Id}", new
            {
                article.Id,
                article.Title,
                article.Slug,
                article.Category,
                article.Status
            });
        })
        .RequireAuthorization(Permissions.KnowledgeManage);

        group.MapPut("/articles/{id:guid}", async (
            Guid id,
            SaveKnowledgeArticleRequest request,
            IValidator<SaveKnowledgeArticleRequest> validator,
            IApplicationDbContext db,
            IDateTimeProvider clock,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
            {
                var msg = string.Join(" ", validation.Errors.Select(e => e.ErrorMessage).Distinct());
                return ErrorResult(msg, "VALIDATION_ERROR", 400, http);
            }

            var article = await db.KnowledgeArticles.FirstOrDefaultAsync(a => a.Id == id, ct);
            if (article is null) return ErrorResult("Article not found.", "ARTICLE_NOT_FOUND", 404, http);

            article.Title = request.Title.Trim();
            article.Slug = ToSlug(request.Title);
            article.Category = request.Category.Trim();
            article.Tags = request.Tags?.Trim();
            article.ContentMarkdown = request.ContentMarkdown;
            if (request.Publish && article.Status != "Published")
            {
                article.Status = "Published";
                article.PublishedAtUtc = clock.UtcNow;
            }

            db.AuditLogs.Add(new AuditLog
            {
                OrganizationId = article.OrganizationId,
                ActorUserId = GetActorId(principal),
                Action = "KnowledgeArticleUpdated",
                EntityType = nameof(KnowledgeArticle),
                EntityId = article.Id.ToString(),
                TraceId = GetTraceId(http)
            });

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { article.Id, article.Title, article.Status });
        })
        .RequireAuthorization(Permissions.KnowledgeManage);

        group.MapPost("/articles/{id:guid}/publish", async (
            Guid id,
            IApplicationDbContext db,
            ICacheService cache,
            IDateTimeProvider clock,
            HttpContext http,
            CancellationToken ct) =>
        {
            var article = await db.KnowledgeArticles.FirstOrDefaultAsync(a => a.Id == id, ct);
            if (article is null) return ErrorResult("Article not found.", "ARTICLE_NOT_FOUND", 404, http);

            article.Status = "Published";
            article.PublishedAtUtc ??= clock.UtcNow;
            await db.SaveChangesAsync(ct);
            await cache.InvalidateScopeAsync($"kb:{article.OrganizationId}", ct);

            return Results.Ok(new { article.Id, article.Status, article.PublishedAtUtc });
        })
        .RequireAuthorization(Permissions.KnowledgeManage);

        group.MapPost("/articles/{id:guid}/helpful", async (
            Guid id,
            IApplicationDbContext db,
            ICacheService cache,
            HttpContext http,
            CancellationToken ct) =>
        {
            var article = await db.KnowledgeArticles.FirstOrDefaultAsync(a => a.Id == id, ct);
            if (article is null) return ErrorResult("Article not found.", "ARTICLE_NOT_FOUND", 404, http);

            article.HelpfulCount++;
            await db.SaveChangesAsync(ct);
            await cache.InvalidateScopeAsync($"kb:{article.OrganizationId}", ct);

            return Results.Ok(new { article.Id, article.HelpfulCount });
        })
        .RequireAuthorization(Permissions.KnowledgeRead);

        group.MapGet("/documents", async (IApplicationDbContext db, CancellationToken ct) =>
        {
            var docs = await db.KnowledgeDocuments
                .AsNoTracking()
                .OrderByDescending(d => d.CreatedAt)
                .Take(100)
                .Select(d => new
                {
                    d.Id,
                    d.KnowledgeArticleId,
                    d.FileName,
                    d.ContentType,
                    d.SizeBytes,
                    d.Status,
                    d.CreatedAt
                })
                .ToListAsync(ct);

            return Results.Ok(docs);
        })
        .RequireAuthorization(Permissions.KnowledgeRead);

        group.MapPost("/documents", async (
            IFormFile file,
            Guid? articleId,
            IApplicationDbContext db,
            IFileStorageService storage,
            ICurrentTenantService currentTenant,
            ClaimsPrincipal principal,
            HttpContext http,
            CancellationToken ct) =>
        {
            if (file.Length <= 0 || file.Length > MaxDocumentBytes)
            {
                return ErrorResult("File size must be between 1 byte and 10 MB.", "INVALID_FILE_SIZE", 400, http);
            }

            var safeName = Path.GetFileName(file.FileName);
            var ext = Path.GetExtension(safeName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
            {
                return ErrorResult("Unsupported file type.", "UNSUPPORTED_FILE_TYPE", 400, http);
            }

            var orgId = currentTenant.OrganizationId!.Value;
            if (articleId.HasValue)
            {
                var exists = await db.KnowledgeArticles.AnyAsync(a => a.Id == articleId.Value, ct);
                if (!exists) return ErrorResult("Article not found.", "ARTICLE_NOT_FOUND", 404, http);
            }

            string? extractedText = null;
            await using var memoryStream = new MemoryStream();
            await file.CopyToAsync(memoryStream, ct);
            memoryStream.Position = 0;

            if (TextExtractExtensions.Contains(ext))
            {
                using var reader = new StreamReader(memoryStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
                extractedText = await reader.ReadToEndAsync(ct);
                memoryStream.Position = 0;
            }

            var storageKey = await storage.SaveAsync(orgId, safeName, memoryStream, ct);

            var doc = new KnowledgeDocument
            {
                OrganizationId = orgId,
                KnowledgeArticleId = articleId,
                FileName = safeName,
                ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
                SizeBytes = file.Length,
                StorageKey = storageKey,
                ExtractedText = extractedText,
                UploadedByUserId = GetActorId(principal),
                Status = string.IsNullOrWhiteSpace(extractedText) ? "Uploaded" : "Indexed"
            };

            db.KnowledgeDocuments.Add(doc);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/v1/knowledge/documents/{doc.Id}", new
            {
                doc.Id,
                doc.FileName,
                doc.ContentType,
                doc.SizeBytes,
                doc.Status
            });
        })
        .DisableAntiforgery()
        .RequireAuthorization(Permissions.KnowledgeManage);

        group.MapGet("/documents/{id:guid}/download", async (
            Guid id,
            IApplicationDbContext db,
            IFileStorageService storage,
            HttpContext http,
            CancellationToken ct) =>
        {
            var doc = await db.KnowledgeDocuments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, ct);
            if (doc is null) return ErrorResult("Document not found.", "DOCUMENT_NOT_FOUND", 404, http);

            var stream = await storage.OpenReadAsync(doc.StorageKey, ct);
            if (stream is null) return ErrorResult("File not found in storage.", "FILE_NOT_FOUND", 404, http);

            return Results.File(stream, doc.ContentType, doc.FileName);
        })
        .RequireAuthorization(Permissions.KnowledgeRead);

        return apiV1;
    }

    private static string ToSlug(string title)
    {
        var chars = title.Trim().ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '-')
            .ToArray();
        var collapsed = string.Join('-', new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
        return string.IsNullOrWhiteSpace(collapsed) ? $"article-{Guid.NewGuid():N}"[..16] : collapsed;
    }

    private static Guid? GetActorId(ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    private static string GetTraceId(HttpContext http) =>
        Activity.Current?.Id ?? http.TraceIdentifier;

    private static IResult ErrorResult(string message, string code, int statusCode, HttpContext http) =>
        Results.Json(new ApiErrorResponse(false, message, code, GetTraceId(http)), statusCode: statusCode);
}
