using DotAndGame.Server;

namespace DotAndGame.Server.UnitTests;

[TestClass]
public class GameStateTests
{
    [TestMethod]
    public void AddPlayer_FirstPlayer_GetsFirstColor()
    {
        var state = new GameState();
        var (player, _, _) = state.AddPlayer("Alex");

        Assert.AreEqual("#E74C3C", player.Color);
    }

    [TestMethod]
    public void AddPlayer_TwoPlayers_DifferentColors()
    {
        var state = new GameState();
        var (p1, _, _) = state.AddPlayer("Alex");
        var (p2, _, _) = state.AddPlayer("Maria");

        Assert.AreNotEqual(p1.Color, p2.Color);
    }

    [TestMethod]
    public void AddPoint_PlayerGetsPointWithColor()
    {
        var state = new GameState();
        var (player, _, _) = state.AddPlayer("Alex");
        var point = state.AddPoint(player.Id, 0.5f, 0.5f);

        Assert.AreEqual(player.Color, point.Color);
        Assert.AreEqual(player.Id, point.PlayerId);
    }

    [TestMethod]
    public void RemovePlayer_LastPlayer_ClearsPoints()
    {
        var state = new GameState();
        var (player, _, _) = state.AddPlayer("Alex");
        state.AddPoint(player.Id, 0.5f, 0.5f);

        state.RemovePlayer(player.Id);

        Assert.AreEqual(0, state.GetPoints().Count);
    }

    [TestMethod]
    public void RemovePlayer_OtherPlayersExist_KeepsPoints()
    {
        var state = new GameState();
        var (p1, _, _) = state.AddPlayer("Alex");
        var (p2, _, _) = state.AddPlayer("Maria");
        state.AddPoint(p1.Id, 0.5f, 0.5f);

        state.RemovePlayer(p1.Id);

        Assert.AreEqual(1, state.GetPoints().Count);
        Assert.AreEqual(1, state.GetPlayers().Count);
    }
}
