using Microsoft.AspNetCore.Http;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.SubServices;

/// <summary>
/// Reads a request body up to a limit and counts the bytes: a body without (or with a false) Content-Length is
/// stopped at the limit with <c>&lt;CODE&gt;</c> 413 instead of filling the storage.
/// </summary>
public sealed class LimitedReadStream : Stream
{
    private readonly Stream _inner;
    private readonly long _limit;
    private readonly string _errorCode;

    public long BytesRead { get; private set; }

    public override bool CanRead
    {
        get
        {
            return true;
        }
    }

    public override bool CanSeek
    {
        get
        {
            return false;
        }
    }

    public override bool CanWrite
    {
        get
        {
            return false;
        }
    }

    public override long Length
    {
        get
        {
            throw new NotSupportedException();
        }
    }

    public override long Position
    {
        get
        {
            return BytesRead;
        }

        set
        {
            throw new NotSupportedException();
        }
    }

    public LimitedReadStream(Stream inner, long limit, string errorCode)
    {
        _inner = inner;
        _limit = limit;
        _errorCode = errorCode;
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        return Count(_inner.Read(buffer, offset, count));
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        return Count(await _inner.ReadAsync(buffer, cancellationToken));
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        return ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        throw new NotSupportedException();
    }

    public override void SetLength(long value)
    {
        throw new NotSupportedException();
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        throw new NotSupportedException();
    }

    private int Count(int read)
    {
        BytesRead += read;
        if (BytesRead > _limit)
        {
            throw new WineMatchException(_errorCode, $"The body is larger than {_limit} bytes.", StatusCodes.Status413PayloadTooLarge);
        }

        return read;
    }
}
