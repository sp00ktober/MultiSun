using System.Collections;
using UnityEngine;

namespace MultiSun.NebulaProbe;

// Launches a sail every few seconds of the host's game time, so that some are in flight whenever a client joins: an ejector
// reaches its sun only part of the day.
internal static class SailStream
{
    private const long Interval = 180; // ticks

    private static GameData _game; // a stream ends with its game
    private static int _slot, _orbit;
    private static long _next;

    internal static string Start(int slot, int orbit)
    {
        (_game, _slot, _orbit, _next) = (GameMain.data, slot, orbit, GameMain.gameTick);
        return $"a sail to sun {slot} every {Interval} ticks";
    }

    internal static string Stop()
    {
        _game = null;
        return "no more sails";
    }

    // Between the game's ticks; its clock stands still while a client loads.
    internal static IEnumerator Run()
    {
        while (true)
        {
            yield return new WaitForFixedUpdate();
            if (_game != null && _game == GameMain.data && GameMain.gameTick >= _next)
            {
                _next = GameMain.gameTick + Interval;
                SailBullets.Launch(_slot, _orbit, 1);
            }
        }
    }
}
