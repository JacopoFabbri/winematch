using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Messaging;
using RabbitMQ.Client;

namespace WineMatch.ServiceDefaults.Tests.Messaging;

public sealed class MessageConsumerPolicyTests
{
    private sealed record Ping(string Value);

    [Fact]
    public void ApplicationError_KeepsItsCode()
    {
        var code = MessageConsumer<Ping>.ToErrorCode(new WineMatchException("SOME_CODE", "m", 409));

        Assert.Equal("SOME_CODE", code);
    }

    [Fact]
    public void UnexpectedError_GetsGenericCode() =>
        Assert.Equal(ErrorCodes.MessageProcessingFailed, MessageConsumer<Ping>.ToErrorCode(new InvalidOperationException()));

    [Theory]
    [InlineData(400, false)]
    [InlineData(404, false)]
    [InlineData(499, false)]
    [InlineData(500, true)]
    [InlineData(503, true)]
    public void OnlyNonClientErrors_AreRetried(int status, bool retried) =>
        Assert.Equal(retried, MessageConsumer<Ping>.IsRetryable(new WineMatchException("C", "m", status)));

    [Fact]
    public void TechnicalError_IsRetried() =>
        Assert.True(MessageConsumer<Ping>.IsRetryable(new TimeoutException()));

    [Fact]
    public void MissingAttemptHeader_IsFirstAttempt() =>
        Assert.Equal(1, MessageConsumer<Ping>.ReadAttempt(new BasicProperties()));

    [Theory]
    [InlineData(3)]
    [InlineData(3L)]
    public void AttemptHeader_IsReadWhateverIntegerType(object value)
    {
        var properties = new BasicProperties { Headers = new Dictionary<string, object?> { [MessageConsumer<Ping>.AttemptHeader] = value } };

        Assert.Equal(3, MessageConsumer<Ping>.ReadAttempt(properties));
    }
}
