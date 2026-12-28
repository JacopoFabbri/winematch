using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using WineMatch.Infra.Storage.INT;

namespace WineMatch.Infra.Storage.IMPL;

/// <summary>
/// Files in an S3-compatible bucket. A stream of known length is sent with one request; a stream of unknown
/// length goes through a hand-written multipart upload with a single buffer of one part, aborted on failure
/// (the SDK would size the parts for the theoretical maximum and keep them in memory).
/// </summary>
public sealed class S3FileStorage : IFileStorage
{
    private readonly string _bucket;

    private readonly IAmazonS3 _s3;
    private readonly S3StorageOptions _options;

    public S3FileStorage(IAmazonS3 s3, S3StorageOptions options)
    {
        _s3 = s3;
        _options = options;
        _bucket = options.Bucket!;
    }

    public async Task PutAsync(string key, Stream content, string contentType, CancellationToken ct)
    {
        StorageKey.Validate(key);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        try
        {
            if (content.CanSeek)
            {
                await PutSingleAsync(key, content, contentType, ct);
                return;
            }

            await PutUnknownLengthAsync(key, content, contentType, ct);
        }
        catch (Exception ex) when (IsStorageFailure(ex))
        {
            throw new FileStorageUnavailableException($"Cannot write '{key}' to the bucket.", ex);
        }
    }

    public async Task<StoredFile?> OpenReadAsync(string key, CancellationToken ct)
    {
        StorageKey.Validate(key);
        try
        {
            var response = await _s3.GetObjectAsync(_bucket, key, ct);
            return new StoredFile(response.ResponseStream, response.Headers.ContentType, response.ContentLength);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (Exception ex) when (IsStorageFailure(ex))
        {
            throw new FileStorageUnavailableException($"Cannot read '{key}' from the bucket.", ex);
        }
    }

    public async Task DeleteAsync(string key, CancellationToken ct)
    {
        StorageKey.Validate(key);
        try
        {
            await _s3.DeleteObjectAsync(_bucket, key, ct);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            // Already gone.
        }
        catch (Exception ex) when (IsStorageFailure(ex))
        {
            throw new FileStorageUnavailableException($"Cannot delete '{key}' from the bucket.", ex);
        }
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken ct)
    {
        StorageKey.Validate(key);
        try
        {
            await _s3.GetObjectMetadataAsync(_bucket, key, ct);
            return true;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
        catch (Exception ex) when (IsStorageFailure(ex))
        {
            throw new FileStorageUnavailableException($"Cannot check '{key}' in the bucket.", ex);
        }
    }

    private Task<PutObjectResponse> PutSingleAsync(string key, Stream content, string contentType, CancellationToken ct)
    {
        return _s3.PutObjectAsync(
            new PutObjectRequest
            {
                BucketName = _bucket,
                Key = key,
                InputStream = content,
                ContentType = contentType,
                AutoCloseStream = false,
            },
            ct);
    }

    private async Task PutUnknownLengthAsync(string key, Stream content, string contentType, CancellationToken ct)
    {
        var buffer = new byte[_options.PartSizeBytes];
        var read = await FillAsync(content, buffer, ct);
        if (read < buffer.Length)
        {
            // It all fits in one part: a single request, no multipart.
            using var whole = new MemoryStream(buffer, 0, read, writable: false);
            await PutSingleAsync(key, whole, contentType, ct);
            return;
        }

        var upload = await _s3.InitiateMultipartUploadAsync(
            new InitiateMultipartUploadRequest { BucketName = _bucket, Key = key, ContentType = contentType }, ct);
        try
        {
            List<PartETag> parts = [];
            while (read > 0)
            {
                parts.Add(await UploadPartAsync(key, upload.UploadId, parts.Count + 1, buffer, read, ct));
                read = await FillAsync(content, buffer, ct);
            }

            await _s3.CompleteMultipartUploadAsync(
                new CompleteMultipartUploadRequest { BucketName = _bucket, Key = key, UploadId = upload.UploadId, PartETags = parts },
                ct);
        }
        catch
        {
            // Not the caller's token: the abort must run also when the upload was cancelled.
            await _s3.AbortMultipartUploadAsync(_bucket, key, upload.UploadId, CancellationToken.None);
            throw;
        }
    }

    private async Task<PartETag> UploadPartAsync(string key, string uploadId, int number, byte[] buffer, int length, CancellationToken ct)
    {
        using var part = new MemoryStream(buffer, 0, length, writable: false);
        var response = await _s3.UploadPartAsync(
            new UploadPartRequest
            {
                BucketName = _bucket,
                Key = key,
                UploadId = uploadId,
                PartNumber = number,
                InputStream = part,
                PartSize = length,
            },
            ct);
        return new PartETag(number, response.ETag);
    }

    /// <summary>Reads until the buffer is full or the stream ends; returns the bytes read.</summary>
    private static async Task<int> FillAsync(Stream content, byte[] buffer, CancellationToken ct)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var read = await content.ReadAsync(buffer.AsMemory(total), ct);
            if (read == 0)
            {
                break;
            }

            total += read;
        }

        return total;
    }

    private static bool IsStorageFailure(Exception ex)
    {
        return ex is AmazonServiceException or AmazonClientException or HttpRequestException;
    }
}
