namespace WineMatch.Chat.Models;

/// <summary>The MLS welcome for a device added by a commit, with the key package it was made for.</summary>
public sealed record WelcomeUpload(Guid DeviceId, Guid KeyPackageId, byte[]? Data);
