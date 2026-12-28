using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.V1;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.SubServices.IMPL;

public sealed class PostUploadReaderSubService : IPostUploadReaderSubService
{
    private const string PostPart = "post";
    private const string PhotoPart = "photo";
    private const int MaxJsonBytes = 64 * 1024;
    private const int MaxBoundaryLength = 200;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<PostUpload> ReadAsync(string? contentType, Stream body, CancellationToken ct)
    {
        if (!MediaTypeHeaderValue.TryParse(contentType, out var media)
            || !string.Equals(media.MediaType.Value, "multipart/form-data", StringComparison.OrdinalIgnoreCase)
            || HeaderUtilities.RemoveQuotes(media.Boundary).Value is not { Length: > 0 and <= MaxBoundaryLength } boundary)
        {
            throw Problem(FieldProblem.Create(PostPart, FieldErrorCodes.InvalidFormat));
        }

        var reader = new MultipartReader(boundary, body);
        CreatePostV1Request? post = null;
        byte[]? photo = null;
        var postUnreadable = false;
        while (await reader.ReadNextSectionAsync(ct) is { } section)
        {
            if (!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var disposition))
            {
                continue;
            }

            var name = HeaderUtilities.RemoveQuotes(disposition.Name).Value;
            if (name == PostPart)
            {
                post = await ReadPostAsync(section.Body, ct);
                postUnreadable = post is null;
            }
            else if (name == PhotoPart)
            {
                photo = await ReadPhotoAsync(section.Body, ct);
            }
        }

        var problems = new List<FieldProblem>();
        if (post is null)
        {
            problems.Add(FieldProblem.Create(PostPart, postUnreadable ? FieldErrorCodes.InvalidFormat : FieldErrorCodes.Required));
        }

        if (photo is null or { Length: 0 })
        {
            problems.Add(FieldProblem.Create(PhotoPart, FieldErrorCodes.Required));
        }

        if (problems.Count > 0)
        {
            throw Problem([.. problems]);
        }

        return new PostUpload(post!, photo!);
    }

    private static async Task<CreatePostV1Request?> ReadPostAsync(Stream section, CancellationToken ct)
    {
        var limited = new LimitedReadStream(section, MaxJsonBytes, ErrorCodes.ValidationFailed);
        try
        {
            return await JsonSerializer.DeserializeAsync<CreatePostV1Request>(limited, Json, ct);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static async Task<byte[]> ReadPhotoAsync(Stream section, CancellationToken ct)
    {
        var limited = new LimitedReadStream(section, PhotoLimits.MaxBytes, ErrorCodes.PhotoTooLarge);
        using var buffer = new MemoryStream();
        await limited.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }

    private static WineMatchException Problem(params FieldProblem[] problems)
    {
        return new WineMatchException(
            ErrorCodes.ValidationFailed,
            "The post upload is not valid.",
            extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems.ToList() });
    }
}
