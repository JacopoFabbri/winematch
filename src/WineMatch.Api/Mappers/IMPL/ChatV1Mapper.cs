using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Blocks;
using WineMatch.Api.Models.Chat;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Mappers.IMPL;

public sealed class ChatV1Mapper : IChatV1Mapper
{
    public ChatEventResult ToEvent(ConversationEventDto item)
    {
        return new ChatEventResult(item.EventId, item.SenderUserId, item.SentAt);
    }

    public ChatDeviceResult ToDevice(ChatDeviceDto device)
    {
        return new ChatDeviceResult(device.DeviceId, device.UserId, device.SignaturePublicKey, device.CreatedAt, device.LastSeenAt);
    }

    public RegisterChatDeviceDto ToRegisterDevice(RegisterChatDeviceV1Request request)
    {
        return new RegisterChatDeviceDto(request.SignaturePublicKey);
    }

    public UploadKeyPackagesDto ToUploadKeyPackages(UploadKeyPackagesV1Request request)
    {
        return new UploadKeyPackagesDto(request.KeyPackages?.Select(ToKeyPackage).ToList());
    }

    public KeyPackageCountResult ToKeyPackageCount(KeyPackageCountDto count)
    {
        return new KeyPackageCountResult(count.Available, count.HasLastResort);
    }

    public ClaimKeyPackagesDto ToClaim(ClaimKeyPackagesV1Request request)
    {
        return new ClaimKeyPackagesDto(request.DeviceIds);
    }

    public ClaimedKeyPackageResult ToClaimed(ClaimedKeyPackageDto claimed)
    {
        return new ClaimedKeyPackageResult(claimed.DeviceId, claimed.UserId, claimed.KeyPackageId, claimed.Data);
    }

    public ChatWelcomeResult ToWelcome(ChatWelcomeDto welcome)
    {
        return new ChatWelcomeResult(welcome.Id, welcome.ConversationId, welcome.KeyPackageId, welcome.CommitSeq, welcome.CommitEpoch, welcome.Data);
    }

    public ChatResult ToChat(ConversationDto conversation, IReadOnlyDictionary<string, string> names, BlockSet blocked)
    {
        List<ChatParticipantResult> participants = [];
        foreach (var participant in conversation.Participants)
        {
            participants.Add(new ChatParticipantResult(participant.UserId, names.GetValueOrDefault(participant.UserId), participant.LastReadAt, blocked.Contains(participant.UserId)));
        }

        return new ChatResult(
            conversation.Id,
            conversation.Status,
            conversation.StartedBy,
            participants,
            conversation.CreatedAt,
            conversation.ExpiresAt,
            conversation.LastMessageAt,
            conversation.Epoch,
            conversation.Unread,
            conversation.EventId,
            conversation.Title);
    }

    public ChatMessageListResult ToMessages(ChatMessageListDto messages)
    {
        return new ChatMessageListResult(messages.Items.Select(ToMessage).ToList(), messages.HasMore);
    }

    public SendChatMessageDto ToSend(SendChatMessageV1Request request)
    {
        return new SendChatMessageDto(request.DeviceId, request.Kind, request.Epoch, request.Data, request.Welcomes?.Select(ToWelcomeUpload).ToList());
    }

    public ChatPreferencesResult ToPreferences(ChatPreferencesDto preferences)
    {
        return new ChatPreferencesResult(preferences.ReadReceipts, preferences.TypingIndicators);
    }

    public SaveChatPreferencesDto ToSavePreferences(SaveChatPreferencesV1Request request)
    {
        return new SaveChatPreferencesDto(request.ReadReceipts, request.TypingIndicators);
    }

    public ChatFileResult ToFile(ChatFileDto file)
    {
        return new ChatFileResult(file.FileId, file.Size);
    }

    private static KeyPackageUploadDto ToKeyPackage(KeyPackageV1Upload upload)
    {
        return new KeyPackageUploadDto(upload.Id, upload.Data, upload.IsLastResort);
    }

    private static ChatMessageResult ToMessage(ChatMessageDto message)
    {
        return new ChatMessageResult(message.Seq, message.Kind, message.SenderUserId, message.SenderDeviceId, message.Epoch, message.Data, message.SentAt);
    }

    private static WelcomeUploadDto ToWelcomeUpload(WelcomeV1Upload welcome)
    {
        return new WelcomeUploadDto(welcome.DeviceId, welcome.KeyPackageId, welcome.Data);
    }
}
