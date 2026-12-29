namespace WineMatch.Api.Models.Catalog;

/// <summary><see cref="FromUser"/>: uploaded by a person, so the credit of an imported photo no longer applies.</summary>
public sealed record CatalogSetLabelImageRequest(Guid ImageId, bool FromUser);
