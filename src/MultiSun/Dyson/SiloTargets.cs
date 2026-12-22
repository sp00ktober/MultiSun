using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace MultiSun.Dyson;

// Which sun each silo shoots at: its slot in the system's sun list, by planet id and silo id. Only non-zero slots are
// kept (slot 0 is the default). Reads are lock-free (worker threads), writes swap a copy.
// Saved as a sidecar of the game save: <save>.dsv.msdyson, text, one "planetId siloId slot" per line after the header.
internal static class SiloTargets
{
    public const string Header = "multisun-silo-targets 1";
    private const string Suffix = ".msdyson";

    private static volatile Dictionary<long, int> _slots = new();
    private static readonly object WriteLock = new();
    private static readonly HashSet<string> Unreadable = new(); // sidecars Load could not read

    // A change made here (the silo window); MultiSun.Nebula sends it. Not raised by SetSilently, which packets and loading use.
    public static event Action<int, int, int> Changed; // planetId, siloId, slot

    public static int Count => _slots.Count;

    // Every silo with a target, for syncing a joining peer.
    public static List<(int PlanetId, int SiloId, int Slot)> All()
    {
        var list = new List<(int, int, int)>();
        foreach (var pair in _slots)
            list.Add(((int)(pair.Key >> 32), (int)pair.Key, pair.Value));
        list.Sort();
        return list;
    }

    public static int Get(int planetId, int siloId) => _slots.TryGetValue(Key(planetId, siloId), out var slot) ? slot : 0;

    public static void Set(int planetId, int siloId, int slot)
    {
        if (SetSilently(planetId, siloId, slot))
            Changed?.Invoke(planetId, siloId, slot);
    }

    // Sets a silo's target without raising Changed; false when it already was that.
    public static bool SetSilently(int planetId, int siloId, int slot)
    {
        lock (WriteLock)
        {
            var key = Key(planetId, siloId);
            if (Get(planetId, siloId) == Math.Max(slot, 0))
                return false;
            var next = new Dictionary<long, int>(_slots);
            if (slot > 0)
                next[key] = slot;
            else
                next.Remove(key);
            _slots = next;
            return true;
        }
    }

    // Replaces the whole store (a full sync from the host) without raising Changed.
    public static void ReplaceSilently(IEnumerable<(int PlanetId, int SiloId, int Slot)> entries)
    {
        var next = new Dictionary<long, int>();
        foreach (var (planetId, siloId, slot) in entries)
            if (slot > 0)
                next[Key(planetId, siloId)] = slot;
        lock (WriteLock)
            _slots = next;
    }

    public static void Reset()
    {
        lock (WriteLock)
            _slots = new Dictionary<long, int>();
    }

    private static long Key(int planetId, int siloId) => ((long)planetId << 32) | (uint)siloId;

    public static string Format()
    {
        var text = new StringBuilder(Header).Append('\n');
        var keys = new List<long>(_slots.Keys);
        keys.Sort();
        foreach (var key in keys)
            text.Append((int)(key >> 32)).Append(' ').Append((int)key).Append(' ').Append(_slots[key]).Append('\n');
        return text.ToString();
    }

    // Reads Format's text into the store; false when the header is wrong. Bad lines are skipped and counted.
    public static bool Parse(string text, out int skipped)
    {
        skipped = 0;
        var lines = text.Split('\n');
        if (lines.Length == 0 || lines[0].Trim() != Header)
            return false;
        var next = new Dictionary<long, int>();
        for (var i = 1; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.Length == 0)
                continue;
            var fields = line.Split(' ');
            if (fields.Length == 3 && int.TryParse(fields[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var planet) &&
                int.TryParse(fields[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var silo) &&
                int.TryParse(fields[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var slot) && slot > 0)
                next[Key(planet, silo)] = slot;
            else
                skipped++;
        }
        lock (WriteLock)
            _slots = next;
        return true;
    }

    public static string PathOf(string savePath) => savePath + Suffix;

    // Follows a save that was moved: its sidecar moves along; with none, the destination's old sidecar goes, so it never pairs
    // with a newer save.
    public static void MoveSidecar(string savePath, string destinationPath)
    {
        var source = PathOf(savePath);
        var destination = PathOf(destinationPath);
        if (File.Exists(destination))
            File.Delete(destination);
        if (File.Exists(source))
            File.Move(source, destination);
    }

    public static void DeleteSidecar(string savePath)
    {
        var path = PathOf(savePath);
        if (File.Exists(path))
            File.Delete(path);
    }

    // Writes the sidecar of a save (replacing the old one), or removes it when no silo has a target. A sidecar that Load could
    // not read is never replaced or removed: it is renamed first, and the new name returned (else null).
    public static string Save(string savePath)
    {
        var path = PathOf(savePath);
        var keptAs = KeepUnreadable(path);
        WriteOrRemove(path);
        return keptAs;
    }

    private static string KeepUnreadable(string path)
    {
        lock (WriteLock)
        {
            if (!Unreadable.Remove(path) || !File.Exists(path))
                return null;
        }
        var keptAs = path + ".unreadable";
        for (var number = 2; File.Exists(keptAs); number++)
            keptAs = $"{path}.unreadable{number}";
        File.Move(path, keptAs);
        return keptAs;
    }

    private static void WriteOrRemove(string path)
    {
        if (_slots.Count == 0)
        {
            if (File.Exists(path))
                File.Delete(path);
            return;
        }
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, Format(), new UTF8Encoding(false));
        if (File.Exists(path))
            File.Delete(path);
        File.Move(temporary, path);
    }

    // Loads the sidecar of a save; the store is empty when there is none or it is unreadable (false, which the caller logs;
    // Save then keeps the file).
    public static bool Load(string savePath, out int skipped)
    {
        Reset();
        skipped = 0;
        var path = PathOf(savePath);
        if (!File.Exists(path))
            return false;
        var read = false;
        try
        {
            read = Parse(File.ReadAllText(path, Encoding.UTF8), out skipped);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        lock (WriteLock)
        {
            if (read)
                Unreadable.Remove(path);
            else
                Unreadable.Add(path);
        }
        return read;
    }
}
