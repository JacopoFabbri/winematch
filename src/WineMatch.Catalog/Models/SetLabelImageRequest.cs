namespace WineMatch.Catalog.Models;

/// <summary>
/// The gateway stored the files of a label photo under <see cref="ImageId"/>. <see cref="FromUser"/>: uploaded by the
/// proposer, so the credit and licence of an imported photo no longer apply.
/// </summary>
public sealed record SetLabelImageRequest(Guid ImageId, bool FromUser);
