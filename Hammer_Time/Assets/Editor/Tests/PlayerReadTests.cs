using NUnit.Framework;
using UnityEngine;

/// <summary>The player's read of the ice.</summary>
public class PlayerReadTests
{
    [Test]
    public void NotesSurviveBeingStored()
    {
        var note = new PlayerRead.Note { speed = 1.16f, curl = 0.62f, visit = 4 };
        Assert.IsTrue(PlayerRead.TryUnpack(PlayerRead.Pack(note), out var back));
        Assert.AreEqual(note.speed, back.speed, 1e-4f);
        Assert.AreEqual(note.curl, back.curl, 1e-4f);
        Assert.AreEqual(note.visit, back.visit);
    }

    [Test]
    public void NothingStoredIsNoNotes()
    {
        Assert.IsFalse(PlayerRead.TryUnpack("", out _));
        Assert.IsFalse(PlayerRead.TryUnpack("fast;curly", out _));
    }

    [Test]
    public void ALineOnAnotherReadEndsSomewhereElse()
    {
        var real = RockPhysicsProfile.Arcade().WithIce(1.15f, 1.35f);
        var read = RockPhysicsProfile.Arcade().WithIce(1f, 1f);
        Vector2 throwIt = new Vector2(0f, 8.5f);
        var simulator = new TrajectorySimulator(0f, 0f) { Ice = read };
        var guessed = simulator.SimulateTrajectory(new Vector2(0f, -25f), throwIt, true);
        simulator.Ice = real;
        var actual = simulator.SimulateTrajectory(new Vector2(0f, -25f), throwIt, true);
        Assert.Greater(actual[actual.Count - 1].y - guessed[guessed.Count - 1].y, 2f);   // the faster sheet carries it further
    }

    [Test]
    public void TheIceButtonIsOfferedWheneverTheSheetIsQuiet()
    {
        Assert.IsTrue(IceReadPanel.Offered(GameState.REDTURN, false, false));
        Assert.IsTrue(IceReadPanel.Offered(GameState.YELLOWTURN, false, false));
        Assert.IsTrue(IceReadPanel.Offered(GameState.CHECKSCORE, false, false), "after a shot");
        Assert.IsFalse(IceReadPanel.Offered(GameState.CHECKSCORE, false, true), "rocks still moving");
        Assert.IsFalse(IceReadPanel.Offered(GameState.REDTURN, true, false), "rock in hand");
        Assert.IsFalse(IceReadPanel.Offered(GameState.SCORE, false, false));
        Assert.IsFalse(IceReadPanel.Offered(GameState.END, false, false));
    }

    [Test]
    public void IceWordsAndPips()
    {
        Assert.AreEqual(0, IceKnowledge.Pips(false, false, 0));
        Assert.AreEqual(1, IceKnowledge.Pips(true, false, 0));
        Assert.AreEqual(4, IceKnowledge.Pips(true, true, 2));
        Assert.AreEqual(0, TrainingCatalog.IceReadPips(new[] { 0, 0, 1 }));
        Assert.AreEqual(1, TrainingCatalog.IceReadPips(new[] { 0, 0, 3 }));
        Assert.AreEqual(2, TrainingCatalog.IceReadPips(new[] { 0, 0, 4 }));
        Assert.AreEqual(IceKnowledge.Step.ThrowStone, IceKnowledge.Next(false, true, 2));
        Assert.AreEqual(IceKnowledge.Step.FinishEvent, IceKnowledge.Next(true, false, 0));
        Assert.AreEqual(IceKnowledge.Step.FirstTraining, IceKnowledge.Next(true, true, 0));
        Assert.AreEqual(IceKnowledge.Step.SecondTraining, IceKnowledge.Next(true, true, 1));
        Assert.AreEqual(IceKnowledge.Step.Nothing, IceKnowledge.Next(true, true, 2));
        Assert.AreEqual(0f, TeamRead.Share(75f, 105f));   // a new career's team
        Assert.AreEqual(TeamRead.Most, TeamRead.Share(300f, 320f), 0.001f);
        Assert.AreEqual(TeamRead.Most / 2f, TeamRead.Share(200f, 190f), 0.001f);
        Assert.AreEqual("", IceReadout.Number(14.3f, 2, "s"));
        Assert.AreEqual("~14.5s", IceReadout.Number(14.3f, 3, "s"));
        Assert.AreEqual("14.3s", IceReadout.Number(14.3f, 4, "s"));
        var bands = new IceBands();
        Assert.AreEqual("Heavy", bands.SpeedWord(13.44f));
        Assert.AreEqual("Normal", bands.SpeedWord(13.46f));   // shown as 13.5
        Assert.AreEqual("Normal", bands.SpeedWord(14.9f));
        Assert.AreEqual("Fast", bands.SpeedWord(15f));
        Assert.AreEqual("Fast", bands.SpeedWord(16f));
        Assert.AreEqual("Very Keen", bands.SpeedWord(16.1f));
        Assert.AreEqual("Straight", bands.CurlWord(2.4f));
        Assert.AreEqual("Normal Curl", bands.CurlWord(2.5f));
        Assert.AreEqual("Normal Curl", bands.CurlWord(3.9f));
        Assert.AreEqual("Some Swing", bands.CurlWord(4f));
        Assert.AreEqual("Some Swing", bands.CurlWord(5.5f));
        Assert.AreEqual("Swingy", bands.CurlWord(5.6f));
    }

    [Test]
    public void ThePracticeBoardSaysWhereTheRockFinished()
    {
        var line = new Vector2(0f, 6.5f);
        Assert.AreEqual("finished on your line", PracticeStones.Finish(line, line + new Vector2(0.1f, -0.1f), false));
        Assert.AreEqual("4 ft long, 2 ft left", PracticeStones.Finish(line, line + new Vector2(-0.5f, 1f), false));
        Assert.AreEqual("2 ft short", PracticeStones.Finish(line, line + new Vector2(0f, -0.5f), false));
        StringAssert.Contains("your line did not", PracticeStones.Finish(line, line, true));
        Assert.AreEqual("ran through, as your line did", PracticeStones.Finish(new Vector2(0f, ReadGrade.BackOfHouseY), line, true));
    }
}
