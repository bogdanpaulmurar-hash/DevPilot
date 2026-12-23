using DevPilot.Models;

namespace DevPilot.Core.Rehab;

/// <summary>
/// A rehab break shows a few exercises of a bigger pool (all desk exercises of the sheet). When a break is finished or
/// skipped, its rule moves on to the next ones, so the breaks do not repeat the same three every time.
/// </summary>
public static class RehabRotation
{
    /// <summary>The next <paramref name="count"/> ids of the pool after the last one of <paramref name="current"/>, wrapping round.</summary>
    public static List<string> Next(IReadOnlyList<string> pool, IReadOnlyList<string> current, int count)
    {
        if (pool.Count == 0) return [];
        count = Math.Clamp(count, 1, pool.Count);
        var inPool = current.Where(pool.Contains).ToList();
        int start = inPool.Count == 0 ? 0 : (IndexOf(pool, inPool[^1]) + 1) % pool.Count;
        return Enumerable.Range(0, count).Select(i => pool[(start + i) % pool.Count]).ToList();
    }

    private static int IndexOf(IReadOnlyList<string> pool, string id)
    {
        for (int i = 0; i < pool.Count; i++) if (pool[i] == id) return i;
        return -1;
    }

    /// <summary>True when the rule shows only pool exercises and the pool has more of them than the rule.</summary>
    public static bool Applies(BreakRule rule, IReadOnlyList<string> pool) =>
        rule.ExerciseIds.Count > 0 && pool.Count > rule.ExerciseIds.Count && rule.ExerciseIds.All(pool.Contains);

    /// <summary>Moves the rule on to the next exercises; false when it does not apply.</summary>
    public static bool Rotate(BreakRule rule, RehabSettings rehab, IReadOnlyList<string>? pool = null)
    {
        pool ??= rehab.DeskPool;
        // the rule belongs to the rehab pool even when some of its exercises were switched off since
        if (rule.ExerciseIds.Count == 0 || pool.Count <= rule.ExerciseIds.Count || !rule.ExerciseIds.All(rehab.DeskPool.Contains)) return false;
        rule.ExerciseIds = Next(pool, rule.ExerciseIds, rule.ExerciseIds.Count);
        return true;
    }
}
