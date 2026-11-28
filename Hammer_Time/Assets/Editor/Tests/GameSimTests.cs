using NUnit.Framework;

public class GameSimTests
{
    static float WinRate(float red, float yellow, int ends = 8, int games = 20000)
    {
        var random = new System.Random(7);
        System.Func<float> next = () => (float)random.NextDouble();
        int wins = 0;
        for (int g = 0; g < games; g++)
        {
            bool redHammer = g % 2 == 0;
            int r = 0, y = 0;
            for (int e = 0; e < ends || r == y; e++)
            {
                var score = GameSim.End(red, yellow, redHammer, e >= ends - 2, next);
                r += score.x;
                y += score.y;
                if (score.x > 0) redHammer = false;
                if (score.y > 0) redHammer = true;
            }
            if (r > y) wins++;
        }
        return wins / (float)games;
    }

    [Test]
    public void EqualTeamsSplitTheirGames()
    {
        Assert.That(WinRate(45, 45), Is.InRange(0.47f, 0.53f));
    }

    [Test]
    public void TheBetterTeamWinsMoreButNotAlways()
    {
        float small = WinRate(50, 45), clear = WinRate(55, 40), huge = WinRate(70, 30);
        Assert.That(small, Is.InRange(0.54f, 0.66f));
        Assert.That(clear, Is.InRange(0.68f, 0.85f));
        Assert.Greater(huge, clear);
        Assert.Less(huge, 0.995f);
        Assert.That(WinRate(40, 55), Is.InRange(0.15f, 0.32f));
    }

    [Test]
    public void LastEndsAreNeverBlanked()
    {
        var random = new System.Random(1);
        for (int i = 0; i < 500; i++)
        {
            var score = GameSim.End(40, 40, true, true, () => (float)random.NextDouble());
            Assert.AreNotEqual(score.x, score.y);
        }
    }
}
