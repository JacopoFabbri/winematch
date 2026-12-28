using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Models.Photos;

/// <summary>The two parts of a new post: the fields (JSON) and the photo bytes.</summary>
public sealed record PostUpload(CreatePostV1Request Post, byte[] Photo);
