using WineMatch.Api.Models.Blocks;
using WineMatch.Api.Models.Chat;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Mappers.INT;

/// <summary>Between the Chat service models and the public v1 DTOs.</summary>
public interface IChatV1Mapper
{
    ChatEventResult ToEvent(ConversationEventDto item);

    ChatDeviceResult ToDevice(ChatDeviceDto device);

    RegisterChatDeviceDto ToRegisterDevice(RegisterChatDeviceV1Request request);

    UploadKeyPackagesDto ToUploadKeyPackages(UploadKeyPackagesV1Request request);

    KeyPackageCountResult ToKeyPackageCount(KeyPackageCountDto count);

    ClaimKeyPackagesDto ToClaim(ClaimKeyPackagesV1Request request);

    ClaimedKeyPackageResult ToClaimed(ClaimedKeyPackageDto claimed);

    ChatWelcomeResult ToWelcome(ChatWelcomeDto welcome);

    /// <summary>
    /// <paramref name="names"/>: display name per user id; a missing one is a deleted profile.
    /// <paramref name="blocked"/>: the users kept away from the viewer.
    /// </summary>
    ChatResult ToChat(ConversationDto conversation, IReadOnlyDictionary<string, string> names, BlockSet blocked);

    ChatMessageListResult ToMessages(ChatMessageListDto messages);

    SendChatMessageDto ToSend(SendChatMessageV1Request request);

    ChatPreferencesResult ToPreferences(ChatPreferencesDto preferences);

    SaveChatPreferencesDto ToSavePreferences(SaveChatPreferencesV1Request request);

    ChatFileResult ToFile(ChatFileDto file);
}
