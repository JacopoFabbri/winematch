using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.V1;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.SubServices.IMPL;

public sealed class EventUploadReaderSubService : IEventUploadReaderSubService
{
    private const string EventPart = "event";
    private const string PhotoPart = "photo";
    private const int MaxJsonBytes = 64 * 1024;
    private const int MaxBoundaryLength = 200;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<EventUpload> ReadAsync(string? contentType, Stream body, CancellationToken ct)
    {
        if (!MediaTypeHeaderValue.TryParse(contentType, out var media)
            || !string.Equals(media.MediaType.Value, "multipart/form-data", StringComparison.OrdinalIgnoreCase)
            || HeaderUtilities.RemoveQuotes(media.Boundary).Value is not { Length: > 0 and <= MaxBoundaryLength } boundary)
        {
            throw Problem(FieldProblem.Create(EventPart, FieldErrorCodes.InvalidFormat));
        }

        var reader = new MultipartReader(boundary, body);
        SaveEventV1Request? fields = null;
        var unreadable = false;
        var photos = new List<byte[]>();
        while (await reader.ReadNextSectionAsync(ct) is { } section)
        {
            if (!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var disposition))
            {
                continue;
            }

            var name = HeaderUtilities.RemoveQuotes(disposition.Name).Value;
            if (name == EventPart)
            {
                fields = await ReadFieldsAsync(section.Body, ct);
                unreadable = fields is null;
            }
            else if (name == PhotoPart)
            {
                if (photos.Count == EventUploadReaderLimits.MaxPhotos)
                {
                    throw Problem(FieldProblem.Create("photos", FieldErrorCodes.TooLong));
                }

                var photo = await ReadPhotoAsync(section.Body, ct);
                if (photo.Length > 0)
                {
                    photos.Add(photo);
                }
            }
        }

        var problems = new List<FieldProblem>();
        if (fields is null)
        {
            problems.Add(FieldProblem.Create(EventPart, unreadable ? FieldErrorCodes.InvalidFormat : FieldErrorCodes.Required));
        }

        if (photos.Count == 0)
        {
            problems.Add(FieldProblem.Create("photos", FieldErrorCodes.Required));
        }

        if (problems.Count > 0)
        {
            throw Problem([.. problems]);
        }

        return new EventUpload(fields!, photos);
    }

    private static async Task<SaveEventV1Request?> ReadFieldsAsync(Stream section, CancellationToken ct)
    {
        var limited = new LimitedReadStream(section, MaxJsonBytes, ErrorCodes.ValidationFailed);
        try
        {
            return await JsonSerializer.DeserializeAsync<SaveEventV1Request>(limited, Json, ct);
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
            "The event upload is not valid.",
            extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems.ToList() });
    }
}
