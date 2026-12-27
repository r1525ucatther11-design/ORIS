using System.Collections.ObjectModel;
using DotAndGame.Services;
using DotAndGame.Shared;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly TcpGameClient _client = new();
    private readonly DotAndGame.Services.AudioService _audio = new();
    private Player? _me;
    private string _phase = "Лобби";
    private int _round;
    private string? _activePlayerId;
    private bool _speakingTimerActive;
    private bool _openedCardThisTurn;
    private Player? _pendingVoteTarget;

    public ObservableCollection<Player> Players { get; } = new();
    public ObservableCollection<CharacterCard> MyCards { get; } = new();
    public ObservableCollection<string> ChatMessages { get; } = new();

    public MainPage()
    {
        InitializeComponent();

        MyCardsCollectionView.ItemsSource = MyCards;
        ChatCollectionView.ItemsSource = ChatMessages;

        _client.MessageReceived += OnMessageReceived;
    }

    private Player? FindMe()
    {
        string name = UserNameEntry.Text?.Trim() ?? string.Empty;
        string email = EmailEntry.Text?.Trim() ?? string.Empty;
        return Players.FirstOrDefault(p =>
            (!string.IsNullOrWhiteSpace(name) && string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) ||
            (!string.IsNullOrWhiteSpace(email) && string.Equals(p.Email, email, StringComparison.OrdinalIgnoreCase)));
    }

    private async void ConnectButton_Clicked(object? sender, EventArgs e)
    {
        string name = UserNameEntry.Text?.Trim() ?? string.Empty;
        string email = EmailEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlertAsync("Ошибка", "Введите имя", "ОК");
            return;
        }

        try
        {
            await _client.ConnectAsync("127.0.0.1", 8888, name, email);
            ApplyMusic(0);
            LoginLayout.IsVisible = false;
            GameLayout.IsVisible = true;
            MenuBg.IsVisible = false;
            TableBg.IsVisible = true;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Ошибка подключения", ex.Message, "ОК");
        }
    }

    private async void StartGameButton_Clicked(object? sender, EventArgs e)
    {
        if (_me is null || !_me.IsLeader) { await DisplayAlertAsync("Ошибка", "Только лидер может начать", "ОК"); return; }
        await _client.SendStartGameAsync();
    }

    private async void SelectCatastropheButton_Clicked(object? sender, EventArgs e)
    {
        if (_me is null || !_me.IsLeader) { await DisplayAlertAsync("Ошибка", "Только лидер", "ОК"); return; }
        await _client.SendSelectCatastropheAsync();
    }

    private async void StartNextRoundButton_Clicked(object? sender, EventArgs e)
    {
        if (_me is null || !_me.IsLeader) { await DisplayAlertAsync("Ошибка", "Только лидер", "ОК"); return; }
        await _client.SendStartNextRoundAsync();
    }

    private async void SkipTurnButton_Clicked(object? sender, EventArgs e)
    {
        await _client.SendSkipTurnAsync();
    }

    private async void SkipStudyButton_Clicked(object? sender, EventArgs e)
    {
        await _client.SendSkipStudyAsync();
    }

    private async void SkipDiscussionButton_Clicked(object? sender, EventArgs e)
    {
        await _client.SendSkipDiscussionAsync();
    }

    private async void TransferLeaderButton_Clicked(object? sender, EventArgs e)
    {
        if (_me is null || !_me.IsLeader) { await DisplayAlertAsync("Ошибка", "Только лидер", "ОК"); return; }
        if (LeaderPicker.SelectedItem is not Player target) return;
        await _client.SendTransferLeaderAsync(target.Id);
    }

    private async void StudyButton_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button btn || btn.BindingContext is not CharacterCard card) return;

        string msg =
            $"Тип: {card.Type}\n" +
            $"Значение: {card.Value}\n\n" +
            $"Описание:\n{card.Description}\n\n" +
            $"Сильные стороны:\n{card.Strengths}\n\n" +
            $"Слабые стороны:\n{card.Weaknesses}";

        await DisplayAlertAsync("Изучение карты", msg, "ОК");
    }

    private async void RevealButton_Clicked(object? sender, EventArgs e)
    {
        if (sender is not Button btn || btn.BindingContext is not CharacterCard card) return;

        if (_me is null)
        {
            await DisplayAlertAsync("Ошибка", "Игрок не найден в списке. Перезайдите.", "ОК");
            return;
        }

        bool isMyTurn = _activePlayerId == _me.Id;
        if (_phase != "Говорит" || !isMyTurn)
        {
            await DisplayAlertAsync("Открыть карту", "Открыть карту вы можете только в свой ход.", "ОК");
            return;
        }

        if (_round == 1 && card.Type != "Суперсила")
        {
            await DisplayAlertAsync("Раунд 1", "В первом раунде можно открыть только Суперсилу.", "ОК");
            return;
        }

        if (_openedCardThisTurn)
        {
            await DisplayAlertAsync("Ход", "Вы уже открыли карту в этом ходу.", "ОК");
            return;
        }

        await _client.SendRevealCardAsync(card.Type);
    }


    private async void SendChatButton_Clicked(object? sender, EventArgs e)
    {
        if (!ChatEntry.IsEnabled)
        {
            string msg = GetChatBlockReason();
            await DisplayAlertAsync("Чат", msg, "ОК");
            return;
        }

        string text = ChatEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text)) return;

        try
        {
            await _client.SendChatAsync(text);
            ChatEntry.Text = string.Empty;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Ошибка", ex.Message, "ОК");
        }
    }

    private string GetChatBlockReason()
    {
        if (_phase == "Говорит")
        {
            bool isMyTurn = _me != null && _activePlayerId == _me.Id;
            if (!isMyTurn) return "Сейчас ход другого игрока.";
            if (!_openedCardThisTurn)
                return _round == 1
                    ? "Сначала откройте карту Суперсилу, затем пишите в чат."
                    : $"Сначала откройте любую {_round}-ю карту, затем пишите в чат.";
        }
        if (_phase == "ФиналГолосование") return "Во время голосования чат недоступен.";
        if (_phase == "Отсчёт") return "Подождите окончания отсчёта.";
        return "Сейчас писать в чат нельзя.";
    }


    private void ApplyMusic(int index)
    {
        int n = (index % 3) + 1;
        _audio.PlayMusic($"music{n}.mp3", 0.3f);
    }

    private void PlaySound(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        _audio.PlaySfx($"{name}.mp3", 0.35f);
    }

    private async void ChangeMusicButton_Clicked(object? sender, EventArgs e)
    {
        await _client.SendChangeMusicAsync();
    }

    private void UpdatePlayersUi()
    {
        var list = Players.ToList();
        var slots = new[]
        {
            (TL_Avatar, TL_Name, TL_Crown),
            (TR_Avatar, TR_Name, TR_Crown),
            (BL_Avatar, BL_Name, BL_Crown),
            (BR_Avatar, BR_Name, BR_Crown)
        };

        var borders = new[] { TL_NameBorder, TR_NameBorder, BL_NameBorder, BR_NameBorder };

        for (int i = 0; i < slots.Length; i++)
        {
            var (av, nm, cr) = slots[i];
            var border = borders[i];
            if (i < list.Count)
            {
                av.IsVisible = true;
                string label = list[i].Name + (list[i].IsAlive ? "" : " (изгнан)");
                bool isMe = _me != null && list[i].Id == _me.Id;
                nm.Text = isMe ? "★ " + label : label;
                cr.Text = list[i].IsLeader ? "Лидер" : "";
                if (border != null)
                {
                    border.Stroke = isMe ? Color.FromArgb("#2ECC71") : Colors.Transparent;
                    border.BackgroundColor = isMe ? Color.FromArgb("#332ECC71") : Colors.Transparent;
                }
            }
            else
            {
                av.IsVisible = false;
                nm.Text = "";
                cr.Text = "";
                if (border != null)
                {
                    border.Stroke = Colors.Transparent;
                    border.BackgroundColor = Colors.Transparent;
                }
            }
        }

        LeaderPicker.ItemsSource = list;
    }

    private void UpdateButtonsUi()
    {
        bool isLeader = _me?.IsLeader == true;
        bool isMyTurn = _me != null && _activePlayerId == _me.Id;
        bool isAlive = _me?.IsAlive == true;

        StartGameButton.IsVisible = isLeader && _phase == "Лобби" && Players.Count >= 4;
        ChangeMusicButton.IsVisible = isLeader;
        SelectCatastropheButton.IsVisible = isLeader && _phase == "ВыборКатастрофы";
        StartNextRoundButton.IsVisible = isLeader && _phase == "ОжиданиеЛидера";
        StartNextRoundButton.Text = _round >= 5 ? "Начать финал" : $"Начать {_round + 1}-й раунд";

        SkipTurnButton.IsVisible = _phase == "Говорит" && isMyTurn && _openedCardThisTurn;
        SkipStudyButton.IsVisible = _phase == "Изучение";
        SkipDiscussionButton.IsVisible = _phase == "Обсуждение" || _phase == "ФиналОбсуждение" || _phase == "Спор";

        LeaderPicker.IsVisible = isLeader && (_phase == "Лобби" || _phase == "ОжиданиеЛидера");
        TransferLeaderButton.IsVisible = isLeader && (_phase == "Лобби" || _phase == "ОжиданиеЛидера");


        bool showTimer = _phase == "Изучение" || _phase == "Обсуждение" ||
                         _phase == "ФиналОбсуждение" || _phase == "Спор" ||
                         _phase == "ФиналГолосование" ||
                         (_phase == "Говорит" && _speakingTimerActive);
        TimerLabel.IsVisible = showTimer;

        UpdateChatAccessUi();
    }

    private void UpdateChatAccessUi()
    {
        bool canWrite = true;
        string hint = "";

        if (_phase == "Говорит")
        {
            bool isMyTurn = _me != null && _activePlayerId == _me.Id;
            if (!isMyTurn)
            {
                canWrite = false;
                hint = "Сейчас ход другого игрока.";
            }
            else if (!_openedCardThisTurn)
            {
                canWrite = false;
                hint = _round == 1
                    ? "Сначала откройте карту Суперсилу, затем пишите в чат."
                    : $"Откройте любую {_round}-ю карту, затем пишите в чат.";
            }
        }
        else if (_phase == "ФиналГолосование")
        {
            canWrite = false;
            hint = "Во время голосования чат недоступен.";
        }
        else if (_phase == "Отсчёт")
        {
            canWrite = false;
            hint = "Подождите окончания отсчёта.";
        }

        ChatEntry.IsEnabled = canWrite;
        ChatEntry.Placeholder = canWrite ? "Сообщение..." : "Чат недоступен";
        SendChatButton.IsEnabled = canWrite;
        ChatHintLabel.IsVisible = !canWrite;
        ChatHintLabel.Text = hint;
    }

    private void ScrollChatToEnd()
    {
        if (ChatMessages.Count == 0) return;
        var last = ChatMessages[ChatMessages.Count - 1];
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await Task.Delay(50);
            try { ChatCollectionView.ScrollTo(last, position: ScrollToPosition.End, animate: false); }
            catch { }
        });
    }

    private async Task FlashMyNameAsync()
    {
        if (_me is null) return;
        var list = Players.ToList();
        int idx = list.FindIndex(p => p.Id == _me.Id);
        Border? border = idx switch
        {
            0 => TL_NameBorder,
            1 => TR_NameBorder,
            2 => BL_NameBorder,
            3 => BR_NameBorder,
            _ => null
        };
        if (border is null) return;

        for (int i = 0; i < 3; i++)
        {
            border.Opacity = 0.3;
            await Task.Delay(150);
            border.Opacity = 1;
            await Task.Delay(150);
        }
    }

    private async Task AnimateCountdownAsync()
    {
        CountdownLabel.Scale = 0.5;
        CountdownLabel.Opacity = 0;
        await Task.WhenAll(
            CountdownLabel.ScaleToAsync(1.2, 200, Easing.CubicOut),
            CountdownLabel.FadeToAsync(1, 200));
        await CountdownLabel.ScaleToAsync(1.0, 150, Easing.CubicIn);
    }

    private async Task AnimateEliminationAsync(string playerId)
    {
        var list = Players.ToList();
        int idx = list.FindIndex(p => p.Id == playerId);
        Image? avatar = idx switch
        {
            0 => TL_Avatar,
            1 => TR_Avatar,
            2 => BL_Avatar,
            3 => BR_Avatar,
            _ => null
        };
        if (avatar is null) return;

        await Task.WhenAll(
            avatar.FadeToAsync(0, 500, Easing.CubicIn),
            avatar.ScaleToAsync(0.5, 500, Easing.CubicIn));
    }

    private async void ShowVoteOverlay(string title, string subtitle, IEnumerable<Player> candidates)
    {
        VoteTitleLabel.Text = title;
        VoteCandidatesLayout.Clear();
        VoteConfirmLayout.IsVisible = false;
        VoteCandidatesLayout.IsVisible = true;

        var images = new[] { "ava1.png", "ava2.png", "ava3.png", "ava4.png" };
        var list = candidates.Where(p => _me == null || p.Id != _me.Id).ToList();

        int i = 0;
        foreach (var p in list)
        {
            var idx = Players.ToList().FindIndex(x => x.Id == p.Id);
            var imgFile = idx >= 0 ? images[idx % images.Length] : images[0];

            var img = new Image
            {
                Source = imgFile,
                WidthRequest = 120,
                HeightRequest = 120,
                Aspect = Aspect.AspectFill
            };
            var nameLabel = new Label
            {
                Text = p.Name,
                FontSize = 18,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#FFD700"),
                HorizontalOptions = LayoutOptions.Center,
                FontFamily = "Courier New"
            };
            var btn = new Button
            {
                Text = "ГОЛОСОВАТЬ",
                BackgroundColor = Color.FromArgb("#FFD700"),
                TextColor = Color.FromArgb("#111111"),
                FontAttributes = FontAttributes.Bold,
                FontFamily = "Courier New",
                CornerRadius = 10,
                HeightRequest = 44,
                WidthRequest = 180
            };
            var target = p;
            btn.Clicked += (_, _) =>
            {
                _pendingVoteTarget = target;
                VoteConfirmLabel.Text = $"Точно голосовать за {target.Name}?";
                VoteCandidatesLayout.IsVisible = false;
                VoteConfirmLayout.IsVisible = true;
            };

            var card = new VerticalStackLayout
            {
                Spacing = 8,
                HorizontalOptions = LayoutOptions.Center,
                Opacity = 0,
                Scale = 0.8
            };
            card.Add(img);
            card.Add(nameLabel);
            card.Add(btn);
            VoteCandidatesLayout.Add(card);

            _ = card.FadeToAsync(1, 250, Easing.CubicOut);
            _ = card.ScaleToAsync(1.0, 250, Easing.CubicOut);
            i++;
        }

        VoteOverlay.Opacity = 0;
        VoteOverlay.IsVisible = true;
        await VoteOverlay.FadeToAsync(1, 350, Easing.CubicOut);
    }

    private void VoteConfirmYes_Clicked(object? sender, EventArgs e)
    {
        if (_pendingVoteTarget is null) return;
        _ = _client.SendVoteAsync(_pendingVoteTarget.Id);
        VoteConfirmLayout.IsVisible = false;
        VoteOverlay.IsVisible = false;
        _pendingVoteTarget = null;
    }

    private void VoteConfirmNo_Clicked(object? sender, EventArgs e)
    {
        VoteConfirmLayout.IsVisible = false;
        VoteCandidatesLayout.IsVisible = true;
        _pendingVoteTarget = null;
    }

    private void FinalExit_Clicked(object? sender, EventArgs e)
    {
        Application.Current?.Quit();
    }

    private void OnMessageReceived(GameMessage message)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (message.Round > 0)
            {
                _round = message.Round;
                RoundLabel.Text = _round >= 6 ? "ФИНАЛ" : $"РАУНД {_round}";
                UpdateButtonsUi();
            }

            switch (message.Type)
            {
                case "Players":
                    Players.Clear();
                    foreach (var pl in message.Players ?? []) Players.Add(pl);
                    _me = FindMe();
                    UpdatePlayersUi();
                    _ = FlashMyNameAsync();
                    if (_phase == "Лобби")
                    {
                        RoundLabel.Text = Players.Count < 4
                            ? $"Ожидание игроков ({Players.Count}/4)"
                            : "Лидер скоро начнёт игру...";
                    }
                    UpdateButtonsUi();
                    break;

                case "JoinDenied":
                    await DisplayAlertAsync("Вход", message.Text ?? "Комната переполнена", "ОК");
                    LoginLayout.IsVisible = true;
                    GameLayout.IsVisible = false;
                    MenuBg.IsVisible = true;
                    TableBg.IsVisible = false;
                    _client.Dispose();
                    break;

                case "StartGame":
                    Players.Clear();
                    foreach (var pl in message.Players ?? []) Players.Add(pl);
                    _me = FindMe();
                    _round = message.Round > 0 ? message.Round : 1;
                    _phase = "ВыборКатастрофы";
                    MyCards.Clear();
                    if (_me != null)
                        foreach (var c in _me.Cards) MyCards.Add(c);
                    RoundLabel.Text = $"РАУНД {_round}";
                    CatastropheLabel.Text = "Лидер выбирает катастрофу...";
                    BunkerLabel.IsVisible = false;
                    ThreatLabel.IsVisible = false;
                    ActivePlayerLabel.Text = "";
                    DiscussionBanner.IsVisible = false;
                    TimerLabel.IsVisible = false;
                    CountdownLabel.IsVisible = false;
                    UpdatePlayersUi();
                    _ = FlashMyNameAsync();
                    UpdateButtonsUi();
                    break;

                case "CatastropheSelected":
                    CatastropheLabel.Text = $"Катастрофа: {message.CatastropheText}";
                    break;

                case "Countdown":
                    if (message.CountdownValue == 5) PlaySound("countdown");
                    CountdownLabel.IsVisible = message.CountdownValue > 0;
                    CountdownLabel.Text = message.CountdownValue > 0 ? message.CountdownValue.ToString() : "";
                    if (message.CountdownValue > 0)
                        _ = AnimateCountdownAsync();
                    break;

                case "PhaseChanged":
                    _phase = ToRussianPhase(message.Phase);
                    if (message.Round > 0) _round = message.Round;
                    if (_phase != "Обсуждение" && _phase != "ФиналОбсуждение" && _phase != "Спор")
                        DiscussionBanner.IsVisible = false;
                    if (_phase != "Говорит")
                        _openedCardThisTurn = false;

                    if (_phase == "Изучение")
                    {
                        CountdownLabel.IsVisible = false;
                        TimerLabel.IsVisible = true;
                        TimerLabel.Text = (message.SecondsLeft > 0 ? message.SecondsLeft : 120).ToString();
                        SkipStudyButton.Text = $"Скипнуть изучение (0/{message.TotalPlayers})";
                    }
                    else if (_phase == "Голосование" || _phase == "ФиналГолосование")
                    {
                        TimerLabel.IsVisible = true;
                        TimerLabel.Text = (message.SecondsLeft > 0 ? message.SecondsLeft : 60).ToString();
                        DiscussionBanner.IsVisible = true;
                        DiscussionBanner.Text = "ФИНАЛЬНОЕ ГОЛОСОВАНИЕ (1 минута)";
                        var alive = Players.Where(p => p.IsAlive).ToList();
                        ShowVoteOverlay("ВЫБЕРИТЕ, КТО НЕ ДОСТОИН ОСТАТЬСЯ В БУНКЕРЕ", "", alive);
                    }
                    else if (_phase == "Обсуждение")
                    {
                        TimerLabel.IsVisible = true;
                        TimerLabel.Text = (message.SecondsLeft > 0 ? message.SecondsLeft : 60).ToString();
                        SkipDiscussionButton.Text = $"Скипнуть обсуждение (0/{message.TotalPlayers})";
                        DiscussionBanner.IsVisible = true;
                        DiscussionBanner.Text = "Обсуждение (1 минута) — все могут писать в чат";
                        ActivePlayerLabel.Text = "";
                    }
                    else if (_phase == "ФиналОбсуждение")
                    {
                        TimerLabel.IsVisible = true;
                        TimerLabel.Text = (message.SecondsLeft > 0 ? message.SecondsLeft : 300).ToString();
                        SkipDiscussionButton.Text = $"Скипнуть обсуждение (0/{message.TotalPlayers})";
                        RoundLabel.Text = "ФИНАЛ";
                        ActivePlayerLabel.Text = "";
                        DiscussionBanner.IsVisible = true;
                        DiscussionBanner.Text = "НАЧАЛСЯ ФИНАЛ! 5 минут на обсуждение — кто не достоин остаться в бункере?";
                    }
                    else if (_phase == "Спор")
                    {
                        TimerLabel.IsVisible = true;
                        TimerLabel.Text = (message.SecondsLeft > 0 ? message.SecondsLeft : 120).ToString();
                        SkipDiscussionButton.Text = $"Скипнуть спор (0/{message.TotalPlayers})";
                        ActivePlayerLabel.Text = "";
                        DiscussionBanner.IsVisible = true;
                        DiscussionBanner.Text = "НИЧЬЯ! Кандидаты спорят 2 минуты";
                    }
                    else if (_phase == "ОжиданиеЛидера")
                    {
                        TimerLabel.IsVisible = false;
                        ActivePlayerLabel.Text = $"Раунд {_round} завершён. Ожидание лидера...";
                    }
                    else if (_phase == "Отсчёт")
                    {
                        TimerLabel.IsVisible = false;
                        ActivePlayerLabel.Text = $"Раунд {_round} — приготовьтесь";
                    }
                    else if (_phase == "Говорит")
                    {
                        TimerLabel.IsVisible = false;
                    }
                    UpdateButtonsUi();
                    break;

                case "TurnChanged":
                    _activePlayerId = message.ActivePlayerId;
                    _phase = "Говорит";
                    _speakingTimerActive = false;
                    _openedCardThisTurn = false;
                    var active = Players.FirstOrDefault(p => p.Id == message.ActivePlayerId);
                    if (active != null)
                    {
                        string hint = _round == 1
                            ? $"Ходит {active.Name} — обязательно открой Суперсилу"
                            : $"Ходит {active.Name} — открой {_round}-ю карту на свой выбор";
                        ActivePlayerLabel.Text = hint;
                    }
                    TimerLabel.IsVisible = false;
                    UpdateButtonsUi();
                    _ = FlashMyNameAsync();
                    break;

                case "TurnTimerStarted":
                    _speakingTimerActive = true;
                    TimerLabel.IsVisible = true;
                    TimerLabel.Text = (message.SecondsLeft > 0 ? message.SecondsLeft : 60).ToString();
                    UpdateButtonsUi();
                    break;

                case "Timer":
                    if (_phase == "Изучение" || _phase == "Обсуждение" ||
                        _phase == "ФиналОбсуждение" || _phase == "Спор" ||
                        _phase == "ФиналГолосование" || _speakingTimerActive)
                        TimerLabel.Text = message.SecondsLeft.ToString("00");
                    break;

                case "BunkerPair":
                    if (!string.IsNullOrWhiteSpace(message.BunkerText))
                    {
                        BunkerLabel.IsVisible = true;
                        BunkerLabel.Text = $"Бункер: {message.BunkerText}";
                    }
                    if (!string.IsNullOrWhiteSpace(message.ThreatText))
                    {
                        ThreatLabel.IsVisible = true;
                        ThreatLabel.Text = $"Угроза: {message.ThreatText}";
                    }
                    break;

                case "SkipStudyVotes":
                    SkipStudyButton.Text = $"Скипнуть изучение ({message.SkipVotesCount}/{message.TotalPlayers})";
                    break;

                case "SkipDiscussionVotes":
                    SkipDiscussionButton.Text = $"Скипнуть обсуждение ({message.SkipVotesCount}/{message.TotalPlayers})";
                    break;

                case "CardRevealed":
                    PlaySound("card_flip");
                    if (_me != null && message.PlayerId == _me.Id)
                    {
                        _openedCardThisTurn = true;
                        UpdateChatAccessUi();
                        UpdateButtonsUi();
                    }
                    var target = Players.FirstOrDefault(x => x.Id == message.PlayerId);
                    if (target != null)
                    {
                        var card = target.Cards.FirstOrDefault(c => c.Type == message.CardType);
                        if (card != null)
                        {
                            card.IsRevealed = true;
                            card.Value = message.Value ?? card.Value;
                        }
                    }
                    if (_me != null)
                    {
                        MyCards.Clear();
                        foreach (var c in _me.Cards) MyCards.Add(c);
                    }
                    UpdatePlayersUi();
                    break;

                case "TieBreak":
                    ChatMessages.Add("[ЛОГ] НИЧЬЯ!");
                    ScrollChatToEnd();
                    break;

                case "VoteResult":
                    Players.Clear();
                    foreach (var pl in message.Players ?? []) Players.Add(pl);
                    _me = FindMe();
                    UpdatePlayersUi();
                    var elim = Players.FirstOrDefault(x => x.Id == message.EliminatedPlayerId);
                    if (elim != null)
                    {
                        _ = AnimateEliminationAsync(elim.Id);
                        ChatMessages.Add($"[ЛОГ] {elim.Name} изгнан");
                        ScrollChatToEnd();
                    }
                    break;

                case "RoundChanged":
                    _round = message.Round;
                    RoundLabel.Text = _round >= 6 ? "ФИНАЛ" : $"РАУНД {_round}";
                    if (message.Players != null)
                    {
                        Players.Clear();
                        foreach (var pl in message.Players) Players.Add(pl);
                        _me = FindMe();
                        UpdatePlayersUi();
                    }
                    if (_phase != "ОжиданиеЛидера" || message.Round > 1)
                    {
                        _phase = "Отсчёт";
                        ActivePlayerLabel.Text = $"Раунд {_round} — приготовьтесь";
                        TimerLabel.IsVisible = false;
                    }
                    UpdateButtonsUi();
                    break;

                case "MusicChanged":
                    ApplyMusic(message.MusicIndex);
                    break;

                case "Sound":
                    PlaySound(message.Text ?? "");
                    break;

                case "ChatMessage":
                    ChatMessages.Add(message.Name == "LOG"
                        ? $"[ЛОГ] {message.Text}"
                        : $"{message.Name}: {message.Text}");
                    ScrollChatToEnd();
                    break;

                case "ChatDenied":
                    await DisplayAlertAsync("Чат", message.Text ?? "Сейчас не ваша очередь", "ОК");
                    break;

                case "GameOver":
                    string winners = string.Join(", ", message.Winners ?? []);
                    var elimGO = Players.FirstOrDefault(x => x.Id == message.EliminatedPlayerId);
                    string elimName = elimGO?.Name ?? "?";
                    VoteOverlay.IsVisible = false;
                    ChatCollectionView.IsVisible = true;
                    ChatEntry.IsVisible = true;
                    SendChatButton.IsVisible = true;
                    FinalWinnersLabel.Text = $"В бункере: {winners}";
                    FinalEliminatedLabel.Text = $"Изгнан: {elimName}";
                    FinalOverlay.Opacity = 0;
                    FinalOverlay.IsVisible = true;
                    _ = FinalOverlay.FadeToAsync(1, 350, Easing.CubicOut);
                    _phase = "Финал";
                    ActivePlayerLabel.Text = $"Победители: {winners}";
                    TimerLabel.IsVisible = false;
                    DiscussionBanner.IsVisible = false;
                    UpdateButtonsUi();
                    break;

                case "Disconnected":
                    await DisplayAlertAsync("Соединение", "Соединение с сервером прервано.", "ОК");
                    break;
            }
        });
    }

    private static string ToRussianPhase(string? phase) => phase switch
    {
        "Lobby" => "Лобби",
        "CatastropheSelect" => "ВыборКатастрофы",
        "Countdown" => "Отсчёт",
        "CardsReview" => "Изучение",
        "Speaking" => "Говорит",
        "Discussion" => "Обсуждение",
        "AwaitLeaderNextRound" => "ОжиданиеЛидера",
        "FinalDiscussion" => "ФиналОбсуждение",
        "FinalVoting" => "ФиналГолосование",
        "TieBreakDiscussion" => "Спор",
        "GameOver" => "Финал",
        _ => phase ?? "Лобби"
    };
}
