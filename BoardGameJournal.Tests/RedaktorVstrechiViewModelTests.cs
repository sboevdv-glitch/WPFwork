using BoardGameJournal.Servisy;
using BoardGameJournal.ModeliEkranov;

namespace BoardGameJournal.Tests;

public class RedaktorVstrechiViewModelTests : IDisposable
{
    private readonly TestovayaBaza _database;
    private readonly KategoriiService _categories;
    private readonly IgryService _games;
    private readonly IgrokiService _players;
    private readonly VstrechiService _sessions;
    private readonly FeikovyiDialogiService _dialogs = new();

    public RedaktorVstrechiViewModelTests()
    {
        _database = new TestovayaBaza();
        _categories = new KategoriiService(_database.Factory);
        _games = new IgryService(_database.Factory);
        _players = new IgrokiService(_database.Factory);
        _sessions = new VstrechiService(_database.Factory);
    }

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task Initialize_LoadsGamesPlayersAndDefaultSelection()
    {
        await SeedAsync();
        var viewModel = CreateViewModel();

        await viewModel.InitializeAsync();

        Assert.False(viewModel.HasError);
        Assert.Single(viewModel.Games);
        Assert.Equal(3, viewModel.AvailablePlayers.Count);
        Assert.NotNull(viewModel.SelectedGame);
        Assert.Contains("2", viewModel.RangeHint);
        Assert.Contains("4", viewModel.RangeHint);
        Assert.Contains("В составе: 0", viewModel.ParticipantsHint);
    }

    [Fact]
    public async Task AddParticipant_MovesPlayerFromOptionsToComposition()
    {
        await SeedAsync();
        var viewModel = CreateViewModel();
        await viewModel.InitializeAsync();

        var player = viewModel.AvailablePlayers.First();
        viewModel.SelectedAvailablePlayer = player;

        Assert.True(viewModel.AddParticipantCommand.CanExecute(null));
        viewModel.AddParticipantCommand.Execute(null);

        var participant = Assert.Single(viewModel.Participants);
        Assert.Equal(player.Id, participant.PlayerId);
        Assert.Null(viewModel.SelectedAvailablePlayer);
        Assert.DoesNotContain(viewModel.AvailablePlayers, p => p.Id == player.Id);
    }

    [Fact]
    public async Task Save_WithValidComposition_PersistsSessionAndCallsCallback()
    {
        var seed = await SeedAsync();
        var saved = false;
        var viewModel = CreateViewModel(onSaved: () => { saved = true; return Task.CompletedTask; });
        await viewModel.InitializeAsync();

        while (viewModel.Participants.Count < viewModel.SelectedGame!.MinPlayers)
        {
            viewModel.SelectedAvailablePlayer = viewModel.AvailablePlayers.First();
            viewModel.AddParticipantCommand.Execute(null);
        }

        viewModel.DurationText = "45";
        viewModel.Notes = "Партия из ViewModel-теста";

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.True(saved);
        Assert.False(viewModel.HasError);

        var history = await _sessions.GetHistoryAsync(new FiltrVstrech());
        var session = Assert.Single(history);
        Assert.Equal(seed.GameId, session.GameId);
        Assert.Equal(2, session.ParticipantCount);
        Assert.Equal(45, session.DurationMinutes);
        Assert.Equal("Партия из ViewModel-теста", session.Notes);
    }

    [Fact]
    public async Task Save_WithTooFewParticipants_ShowsValidationErrorAndWritesNothing()
    {
        await SeedAsync();
        var saved = false;
        var viewModel = CreateViewModel(onSaved: () => { saved = true; return Task.CompletedTask; });
        await viewModel.InitializeAsync();

        viewModel.SelectedAvailablePlayer = viewModel.AvailablePlayers.First();
        viewModel.AddParticipantCommand.Execute(null);

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.False(saved);
        Assert.True(viewModel.HasError);
        Assert.Contains("не меньше", viewModel.ErrorMessage);

        var history = await _sessions.GetHistoryAsync(new FiltrVstrech());
        Assert.Empty(history);
    }

    [Fact]
    public async Task Save_WithInvalidTime_ShowsError()
    {
        await SeedAsync();
        var viewModel = CreateViewModel();
        await viewModel.InitializeAsync();

        while (viewModel.Participants.Count < viewModel.SelectedGame!.MinPlayers)
        {
            viewModel.SelectedAvailablePlayer = viewModel.AvailablePlayers.First();
            viewModel.AddParticipantCommand.Execute(null);
        }

        viewModel.TimeText = "25:99";

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasError);
        Assert.Contains("ЧЧ:ММ", viewModel.ErrorMessage);
    }

    private RedaktorVstrechiViewModel CreateViewModel(
        int? sessionId = null,
        int? preselectedGameId = null,
        Func<Task>? onSaved = null,
        Func<Task>? onCancel = null)
    {
        return new RedaktorVstrechiViewModel(
            _sessions,
            _games,
            _players,
            _dialogs,
            sessionId,
            preselectedGameId,
            onSaved ?? (() => Task.CompletedTask),
            onCancel ?? (() => Task.CompletedTask));
    }

    private async Task<NachalnyeDannye> SeedAsync()
    {
        var categoryId = await _categories.CreateAsync("Стратегии");
        var gameId = await _games.SaveAsync(new ZaprosSohraneniyaIgry(
            null,
            categoryId,
            "Каркассон",
            2,
            4,
            45,
            "Учебная игра"));

        var annaId = await _players.SaveAsync(new ZaprosSohraneniyaIgroka(null, "Анна", "anna"));
        var borisId = await _players.SaveAsync(new ZaprosSohraneniyaIgroka(null, "Борис", "boris"));
        var viktorId = await _players.SaveAsync(new ZaprosSohraneniyaIgroka(null, "Виктор", "viktor"));

        return new NachalnyeDannye(categoryId, gameId, annaId, borisId, viktorId);
    }

    private sealed record NachalnyeDannye(int CategoryId, int GameId, int AnnaId, int BorisId, int ViktorId);

    private sealed class FeikovyiDialogiService : IDialogiService
    {
        public bool ConfirmResult { get; set; } = true;

        public List<string> InfoMessages { get; } = new();

        public List<string> ErrorMessages { get; } = new();

        public bool Confirm(string title, string message) => ConfirmResult;

        public void ShowInfo(string title, string message) => InfoMessages.Add(message);

        public void ShowError(string title, string message) => ErrorMessages.Add(message);
    }
}
