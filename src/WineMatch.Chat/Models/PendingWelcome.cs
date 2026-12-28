namespace WineMatch.Chat.Models;

/// <summary>An MLS welcome waiting for its device, deleted when the device acknowledges it.</summary>
public sealed record PendingWelcome
{
    public required Guid Id { get; init; }

    public required Guid ConversationId { get; init; }

    public required Guid DeviceId { get; init; }

    public required Guid KeyPackageId { get; init; }

    /// <summary>The commit that added the device: the device reads the chat from the next message.</summary>
    public required long CommitSeq { get; init; }

    /// <summary>
    /// The server epoch the commit was sent at. The joining device maps it to the MLS epoch of the group: after a
    /// reset (a new group in a chat that already had one) the two counters differ.
    /// </summary>
    public required long CommitEpoch { get; init; }

    public required byte[] Data { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public static PendingWelcome Create(Guid conversationId, long commitSeq, long commitEpoch, WelcomeUpload upload, DateTimeOffset now)
    {
        return new() { Id = Guid.CreateVersion7(now), ConversationId = conversationId, DeviceId = upload.DeviceId, KeyPackageId = upload.KeyPackageId, CommitSeq = commitSeq, CommitEpoch = commitEpoch, Data = upload.Data ?? [], CreatedAt = now };
    }

    public static WelcomeView ToView(PendingWelcome welcome)
    {
        return new WelcomeView(welcome.Id, welcome.ConversationId, welcome.KeyPackageId, welcome.CommitSeq, welcome.CommitEpoch, welcome.Data);
    }
}
