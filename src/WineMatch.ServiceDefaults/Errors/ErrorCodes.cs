namespace WineMatch.ServiceDefaults.Errors;

/// <summary>
/// Stable error codes shared with the frontend (see docs/ERRORI_UI.md).
/// A code never changes meaning: a new situation needs a new code.
/// </summary>
public static class ErrorCodes
{
    public const string InternalError = "INTERNAL_ERROR";
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Unauthenticated = "UNAUTHENTICATED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string Conflict = "CONFLICT";
    public const string RateLimited = "RATE_LIMITED";
    public const string ServiceUnavailable = "SERVICE_UNAVAILABLE";
    public const string CsrfHeaderMissing = "CSRF_HEADER_MISSING";
    public const string LoginFailed = "LOGIN_FAILED";

    /// <summary>The login could not start: Keycloak does not answer (e.g. it is restarting).</summary>
    public const string LoginUnavailable = "LOGIN_UNAVAILABLE";

    /// <summary>Authenticated account without the WineMatch role: the age check (18+) is not done yet.</summary>
    public const string AccountNoAccess = "ACCOUNT_NO_ACCESS";

    /// <summary>An admin suspended the account: only logout, data export and account deletion still work.</summary>
    public const string AccountSuspended = "ACCOUNT_SUSPENDED";

    /// <summary>An admin cannot suspend their own account.</summary>
    public const string SuspendSelf = "SUSPEND_SELF";

    /// <summary>No drink with that id, or (for a user) a drink still pending or rejected that is not theirs.</summary>
    public const string DrinkNotFound = "DRINK_NOT_FOUND";

    /// <summary>The drink was already approved or rejected by another admin.</summary>
    public const string DrinkNotPending = "DRINK_NOT_PENDING";

    /// <summary>The category of a drink in a card or a post does not change: they store it.</summary>
    public const string DrinkCategoryInUse = "DRINK_CATEGORY_IN_USE";

    /// <summary>
    /// Only listed drinks enter a taste card or a post: approved, or imported and complete. A drink proposed by a
    /// user waits for the admin review.
    /// </summary>
    public const string DrinkNotApproved = "DRINK_NOT_APPROVED";

    /// <summary>The drink has no stored label photo with that id (replaced, or never stored).</summary>
    public const string DrinkLabelNotFound = "DRINK_LABEL_NOT_FOUND";

    /// <summary>Import of an open source (run record and log only): the source did not answer.</summary>
    public const string ImportSourceUnavailable = "IMPORT_SOURCE_UNAVAILABLE";

    /// <summary>Import of an open source: its answer could not be read.</summary>
    public const string ImportSourceInvalid = "IMPORT_SOURCE_INVALID";

    /// <summary>Import of an open source: any other failure.</summary>
    public const string ImportFailed = "IMPORT_FAILED";

    /// <summary>The user has not created the profile yet (name, birth date, city).</summary>
    public const string ProfileNotFound = "PROFILE_NOT_FOUND";

    /// <summary>The drink is not in the user's taste card.</summary>
    public const string TasteEntryNotFound = "TASTE_ENTRY_NOT_FOUND";

    /// <summary>The drink is already in the user's taste card.</summary>
    public const string TasteEntryExists = "TASTE_ENTRY_EXISTS";

    /// <summary>The vintage is not in the drink of the taste card.</summary>
    public const string VintageNotFound = "VINTAGE_NOT_FOUND";

    /// <summary>The city search (OpenStreetMap) did not answer.</summary>
    public const string PlaceSearchUnavailable = "PLACE_SEARCH_UNAVAILABLE";

    /// <summary>A message failed every attempt and went to the dead-letter queue (log only, never shown).</summary>
    public const string MessageProcessingFailed = "MESSAGE_PROCESSING_FAILED";

    /// <summary>A user cannot like their own taste card.</summary>
    public const string CannotLikeSelf = "CANNOT_LIKE_SELF";

    /// <summary>A user cannot start a chat with themselves.</summary>
    public const string ChatSelf = "CHAT_SELF";

    /// <summary>No chat with that id among the user's chats (also when the user is not a participant, or it expired).</summary>
    public const string ConversationNotFound = "CONVERSATION_NOT_FOUND";

    /// <summary>No chat device with that id among the user's devices.</summary>
    public const string DeviceNotFound = "DEVICE_NOT_FOUND";

    /// <summary>The user has registered the most chat devices allowed: an old one must be removed first.</summary>
    public const string DeviceLimitReached = "DEVICE_LIMIT_REACHED";

    /// <summary>The MLS message is for an older epoch of the chat: the device syncs and tries again (never shown).</summary>
    public const string ChatEpochConflict = "CHAT_EPOCH_CONFLICT";

    /// <summary>No file with that id in the chat.</summary>
    public const string ChatFileNotFound = "CHAT_FILE_NOT_FOUND";

    /// <summary>The encrypted file is larger than allowed.</summary>
    public const string ChatFileTooLarge = "CHAT_FILE_TOO_LARGE";

    /// <summary>The file storage does not answer.</summary>
    public const string StorageUnavailable = "STORAGE_UNAVAILABLE";

    /// <summary>No push subscription can be saved: the server has no push keys (never expected in production).</summary>
    public const string PushUnavailable = "PUSH_UNAVAILABLE";

    /// <summary>A user cannot follow themselves.</summary>
    public const string FollowSelf = "FOLLOW_SELF";

    /// <summary>The admin API of the identity provider is disabled or unreachable (account deletion, age check).</summary>
    public const string IdentityUnavailable = "IDENTITY_UNAVAILABLE";

    /// <summary>The user has not made the 18+ self-declaration yet.</summary>
    public const string AgeDeclarationNotFound = "AGE_DECLARATION_NOT_FOUND";

    /// <summary>A user cannot report their own content.</summary>
    public const string ReportSelf = "REPORT_SELF";

    /// <summary>No report with that id.</summary>
    public const string ReportNotFound = "REPORT_NOT_FOUND";

    /// <summary>Another admin reviewed the report first.</summary>
    public const string ReportAlreadyReviewed = "REPORT_ALREADY_REVIEWED";

    /// <summary>The content of a report cannot be removed automatically (a profile or a chat): the admin acts by hand.</summary>
    public const string ReportRemovalUnsupported = "REPORT_REMOVAL_UNSUPPORTED";

    /// <summary>A user cannot block themselves.</summary>
    public const string BlockSelf = "BLOCK_SELF";

    /// <summary>No pending follow request from that user.</summary>
    public const string FollowRequestNotFound = "FOLLOW_REQUEST_NOT_FOUND";

    /// <summary>No personal photo with that id in the profile.</summary>
    public const string ProfilePhotoNotFound = "PROFILE_PHOTO_NOT_FOUND";

    /// <summary>The profile already has the most personal photos allowed.</summary>
    public const string ProfilePhotoLimitReached = "PROFILE_PHOTO_LIMIT_REACHED";

    /// <summary>The uploaded file is not an accepted image (format, corrupted, too many pixels).</summary>
    public const string PhotoInvalid = "PHOTO_INVALID";

    /// <summary>The uploaded image is larger than allowed.</summary>
    public const string PhotoTooLarge = "PHOTO_TOO_LARGE";

    /// <summary>No post with that id that the user can see.</summary>
    public const string PostNotFound = "POST_NOT_FOUND";

    /// <summary>The posts of a profile are only for its accepted followers.</summary>
    public const string PostsPrivate = "POSTS_PRIVATE";

    /// <summary>No comment with that id on the post, or not removable by the user.</summary>
    public const string CommentNotFound = "COMMENT_NOT_FOUND";

    /// <summary>No event with that id that the user can see (or change).</summary>
    public const string EventNotFound = "EVENT_NOT_FOUND";

    /// <summary>The event already has the maximum number of photos.</summary>
    public const string EventPhotoLimitReached = "EVENT_PHOTO_LIMIT_REACHED";

    /// <summary>The last photo of an event cannot be deleted.</summary>
    public const string EventPhotoRequired = "EVENT_PHOTO_REQUIRED";

    /// <summary>The event is private and its organizer does not let this user invite others.</summary>
    public const string EventInviteForbidden = "EVENT_INVITE_FORBIDDEN";

    /// <summary>The organizer did not turn on the answers for this event.</summary>
    public const string EventAnswersDisabled = "EVENT_ANSWERS_DISABLED";

    /// <summary>The guest list of the event is not visible to this user.</summary>
    public const string EventGuestsPrivate = "EVENT_GUESTS_PRIVATE";

    /// <summary>The organizer opens the group chat of an event whose option is off.</summary>
    public const string EventGroupChatDisabled = "EVENT_GROUP_CHAT_DISABLED";

    /// <summary>Events are imported only from the links of the allowed sites (Instagram, Facebook).</summary>
    public const string EventImportHostNotAllowed = "EVENT_IMPORT_HOST_NOT_ALLOWED";
}
