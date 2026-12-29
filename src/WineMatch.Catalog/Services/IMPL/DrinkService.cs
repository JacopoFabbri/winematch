using WineMatch.ServiceDefaults.Models;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Services.INT;
using WineMatch.Catalog.SubServices.INT;

namespace WineMatch.Catalog.Services.IMPL;

public sealed class DrinkService : IDrinkService
{
    private const int MaxLabelMatches = 5;

    private readonly IDrinkQuerySubService _query;
    private readonly IDrinkDraftSubService _draft;
    private readonly IDrinkProposalSubService _proposals;
    private readonly IDrinkReviewSubService _review;
    private readonly ILabelTextSubService _labelText;
    private readonly ILabelMatchSubService _labelMatch;
    private readonly TimeProvider _time;

    public DrinkService(
        IDrinkQuerySubService query,
        IDrinkDraftSubService draft,
        IDrinkProposalSubService proposals,
        IDrinkReviewSubService review,
        ILabelTextSubService labelText,
        ILabelMatchSubService labelMatch,
        TimeProvider time)
    {
        _query = query;
        _draft = draft;
        _proposals = proposals;
        _review = review;
        _labelText = labelText;
        _labelMatch = labelMatch;
        _time = time;
    }

    public Task<DrinkPage> SearchAsync(string? text, DrinkCategory? category, int? page, int? pageSize, CancellationToken ct)
    {
        return _query.SearchAsync(text, category, PageRequest.Create(page, pageSize), ct);
    }

    public Task<DrinkView> GetAsync(Guid id, CancellationToken ct)
    {
        return _query.GetAsync(id, ct);
    }

    public Task<IReadOnlyList<DrinkView>> GetManyAsync(DrinkBatchRequest request, CancellationToken ct)
    {
        return _query.GetManyAsync(request.Ids, ct);
    }

    public Task<DrinkView> ProposeAsync(ProposeDrinkRequest request, CancellationToken ct)
    {
        var draft = _draft.Validate(request);
        return _proposals.ProposeAsync(request.Id, draft, request.UserId, _time.GetUtcNow(), ct);
    }

    public async Task<LabelMatchResult> MatchLabelAsync(LabelMatchRequest request, CancellationToken ct)
    {
        var label = _labelText.Parse(request.Text, _time.GetUtcNow());
        var candidates = await _labelMatch.FindCandidatesAsync(label, request.Category, ct);
        return new LabelMatchResult(_labelMatch.Rank(label, candidates, MaxLabelMatches), label.Vintage, label.Abv);
    }

    public Task<DrinkPage> ListProposedByAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        return _proposals.ListMineAsync(userId, PageRequest.Create(page, pageSize), ct);
    }

    public Task<DrinkPage> ListPendingAsync(int? page, int? pageSize, CancellationToken ct)
    {
        return _review.ListPendingAsync(PageRequest.Create(page, pageSize), ct);
    }

    public Task<DrinkView> ReviewAsync(Guid id, ReviewDrinkRequest request, CancellationToken ct)
    {
        return _review.ReviewAsync(id, request.Decision, _time.GetUtcNow(), ct);
    }

    public Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        return _proposals.DeleteUserDataAsync(userId, ct);
    }
}
