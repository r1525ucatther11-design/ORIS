using DotAndGame.Server;

namespace DotAndGame.Server.UnitTests;

[TestClass]
public class GameStateTests
{
    private static List<DotAndGame.Shared.Player> AddFour(GameState state)
    {
        var list = new List<DotAndGame.Shared.Player>();
        for (int i = 0; i < 4; i++)
        {
            var (p, _) = state.AddPlayer($"Player{i}", $"p{i}@example.com");
            list.Add(p);
        }
        return list;
    }

    [TestMethod]
    public void AddPlayer_ValidPlayer_Added()
    {
        var state = new GameState();
        var (player, players) = state.AddPlayer("Alex", "alex@example.com");
        Assert.IsNotNull(player);
        Assert.HasCount(1, players);
        Assert.AreEqual("Alex", player.Name);
    }

    [TestMethod]
    public void StartGame_SevenCards()
    {
        var state = new GameState();
        AddFour(state);
        state.StartGame();
        var players = state.GetPlayers();
        foreach (var p in players)
            Assert.HasCount(7, p.Cards);
    }

    [TestMethod]
    public void CanStartGame_FourPlayers_True()
    {
        var state = new GameState();
        AddFour(state);
        Assert.IsTrue(state.CanStartGame());
    }

    [TestMethod]
    public void StartGame_PhaseCatastropheSelect()
    {
        var state = new GameState();
        AddFour(state);
        state.StartGame();
        Assert.AreEqual(GamePhase.CatastropheSelect, state.Phase);
        Assert.AreEqual(0, state.SecondsLeft);
    }

    [TestMethod]
    public void SelectCatastrophe_GoesToCountdown()
    {
        var state = new GameState();
        AddFour(state);
        state.StartGame();
        var c = state.SelectCatastrophe("cat1");
        Assert.IsNotNull(c);
        Assert.AreEqual(GamePhase.Countdown, state.Phase);
        Assert.AreEqual(3, state.CountdownValue);
    }

    [TestMethod]
    public void Countdown_ThreeTicks_GoesToCardsReview()
    {
        var state = new GameState();
        AddFour(state);
        state.StartGame();
        state.SelectCatastrophe("cat1");
        Assert.IsFalse(state.TickCountdown());
        Assert.IsFalse(state.TickCountdown());
        Assert.IsTrue(state.TickCountdown());
        Assert.AreEqual(GamePhase.CardsReview, state.Phase);
        Assert.AreEqual(60, state.SecondsLeft);
    }

    [TestMethod]
    public void RevealCard_InCardsReview_OnlySuperpower()
    {
        var state = new GameState();
        var players = AddFour(state);
        state.StartGame();
        state.SelectCatastrophe("cat1");
        state.TickCountdown(); state.TickCountdown(); state.TickCountdown();

        var (_, prof) = state.RevealCard(players[0].Id, "Profession");
        Assert.IsNull(prof);

        var (_, super) = state.RevealCard(players[0].Id, "Superpower");
        Assert.IsNotNull(super);
        Assert.IsTrue(super.IsRevealed);
    }

    [TestMethod]
    public void Vote_AllAlive_EliminatesOne()
    {
        var state = new GameState();
        var players = AddFour(state);
        state.StartGame();
        state.SelectCatastrophe("cat1");
        state.TickCountdown(); state.TickCountdown(); state.TickCountdown();
        state.BeginSpeaking();
        state.BeginDiscussion(120);
        state.BeginVoting(60);

        state.Vote(players[0].Id, players[1].Id);
        state.Vote(players[1].Id, players[2].Id);
        state.Vote(players[2].Id, players[1].Id);
        var (elim, _, gameOver, _) = state.Vote(players[3].Id, players[1].Id);

        Assert.AreEqual(players[1].Id, elim);
        Assert.IsFalse(gameOver);
    }

    [TestMethod]
    public void Vote_TwoRemain_GameOver()
    {
        var state = new GameState();
        var players = AddFour(state);
        state.StartGame();
        state.SelectCatastrophe("cat1");
        state.TickCountdown(); state.TickCountdown(); state.TickCountdown();
        state.BeginSpeaking();
        state.BeginDiscussion(120);
        state.BeginVoting(60);

        state.Vote(players[0].Id, players[1].Id);
        state.Vote(players[1].Id, players[1].Id);
        state.Vote(players[2].Id, players[1].Id);
        state.Vote(players[3].Id, players[1].Id);
        // осталось 3

        state.BeginVoting(60);
        state.Vote(players[0].Id, players[2].Id);
        state.Vote(players[2].Id, players[0].Id);
        var (elim, _, gameOver, winners) = state.Vote(players[3].Id, players[2].Id);

        Assert.IsNotNull(elim);
        Assert.IsTrue(gameOver);
        Assert.IsNotNull(winners);
        Assert.HasCount(2, winners);
    }

    [TestMethod]
    public void CanWriteChat_Speaking_OnlyActive()
    {
        var state = new GameState();
        var players = AddFour(state);
        state.StartGame();
        state.SelectCatastrophe("cat1");
        state.TickCountdown(); state.TickCountdown(); state.TickCountdown();
        state.BeginSpeaking();

        var active = state.ActivePlayerId;
        Assert.IsNotNull(active);
        Assert.IsTrue(state.CanWriteChat(active!));
        foreach (var p in players.Where(p => p.Id != active))
            Assert.IsFalse(state.CanWriteChat(p.Id));
    }

    [TestMethod]
    public void SkipDiscussion_AllAlive_Completes()
    {
        var state = new GameState();
        var players = AddFour(state);
        state.StartGame();
        state.SelectCatastrophe("cat1");
        state.TickCountdown(); state.TickCountdown(); state.TickCountdown();
        state.BeginSpeaking();
        state.BeginDiscussion(120);

        foreach (var p in players)
            state.AddSkipDiscussionVote(p.Id);

        Assert.IsTrue(state.AllAliveSkippedDiscussion());
    }

    [TestMethod]
    public void BunkerPairs_FiveFixedPairs()
    {
        var state = new GameState();
        AddFour(state);
        state.StartGame();

        var pairs = new List<(string, string)>();
        for (int i = 0; i < 5; i++)
        {
            var p = state.NextBunkerPair();
            Assert.IsNotNull(p);
            pairs.Add(p!.Value);
        }
        Assert.HasCount(5, pairs);
        Assert.AreEqual(4, state.BunkerPairIndex);
    }
}
