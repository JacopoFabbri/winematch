namespace WineMatch.Api.Models.Events;

public sealed record EventCountsDto(int Going, int Maybe, int NotGoing, int Invited, int Comments);
