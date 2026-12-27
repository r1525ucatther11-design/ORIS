using System.Collections.ObjectModel;
using DotAndGame.Graphics;
using DotAndGame.Services;
using DotAndGame.Shared;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly TcpGameClient _client = new();
    private readonly GameFieldDrawable _field = new();

    public ObservableCollection<Player> Players { get; } = new();

    public MainPage()
    {
        InitializeComponent();

        PlayersCollectionView.ItemsSource = Players;
        GameGraphicsView.Drawable = _field;

        _client.MessageReceived += OnMessageReceived;
    }

    private async void ConnectButton_Clicked(object sender, EventArgs e)
    {
        string name = UserNameEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            await DisplayAlert("Ошибка", "Введите имя", "ОК");
            return;
        }

        try
        {
            await _client.ConnectAsync("127.0.0.1", 8888, name);

            LoginLayout.IsVisible = false;
            GameLayout.IsVisible = true;
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка подключения", ex.Message, "ОК");
        }
    }

    private async void GameGraphicsView_StartInteraction(object sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0) return;

        PointF touch = e.Touches[0];

        if (GameGraphicsView.Width <= 0 || GameGraphicsView.Height <= 0) return;

        float x = (float)(touch.X / GameGraphicsView.Width);
        float y = (float)(touch.Y / GameGraphicsView.Height);

        if (x < 0 || x > 1 || y < 0 || y > 1) return;

        try
        {
            await _client.SendPointAsync(x, y);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", ex.Message, "ОК");
        }
    }

    private void OnMessageReceived(GameMessage message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            switch (message.Type)
            {
                case "GameState":
                    Players.Clear();
                    foreach (var p in message.Players ?? []) Players.Add(p);
                    _field.Points.Clear();
                    foreach (var pt in message.Points ?? []) _field.Points.Add(pt);
                    GameGraphicsView.Invalidate();
                    break;

                case "Players":
                    Players.Clear();
                    foreach (var p in message.Players ?? []) Players.Add(p);
                    break;

                case "PointAdded":
                    _field.Points.Add(new GamePoint
                    {
                        X = message.X,
                        Y = message.Y,
                        PlayerId = message.PlayerId!,
                        Color = message.Color ?? "#000000"
                    });
                    GameGraphicsView.Invalidate();
                    break;

                case "Disconnected":
                    DisplayAlert("Соединение", "Соединение с сервером прервано.", "ОК");
                    break;
            }
        });
    }
}
