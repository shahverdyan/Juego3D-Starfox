using UnityEngine;

// Pure rules of the Warden's attacks, kept out of the MonoBehaviour so they can be tested without a scene.
// The fan is a wall of 3 fixed rows (covering the ship's ±2.5 flight height, so a vertical move cannot
// dodge it) of 11 slots from x = -5 to +5, with a 3-slot gap through every row that moves 2 slots between
// volleys: always inside the ship's ±4 flight box and always reachable from the last one.
public static class BossPattern
{
    public const int Slots = 11, GapWidth = 3, MinGapStart = 1, MaxGapStart = 7, GapStep = 2;
    const float FuryWarnScale = 0.75f;
    public static readonly float[] RowsY = { -1.8f, 0f, 1.8f };

    public static float SlotX(int slot) => -5f + slot;

    // Centre the gap on the player, then push it towards the middle so the first volley forces a move.
    public static int FirstGapStart(float playerX)
    {
        int centred = Mathf.RoundToInt(playerX) + 5 - 1;
        int shift = playerX >= 0f ? -GapStep : GapStep;
        return Mathf.Clamp(centred + shift, MinGapStart, MaxGapStart);
    }

    public static int NextGapStart(int previous, ref int direction)
    {
        if (direction == 0) direction = 1;
        int next = previous + GapStep * direction;
        if (next < MinGapStart || next > MaxGapStart)
        {
            direction = -direction;
            next = previous + GapStep * direction;
        }
        return Mathf.Clamp(next, MinGapStart, MaxGapStart);
    }

    // Death blasts alternate a crown light and a plate: light 0, left plate, the opposite light, right plate…
    public static (bool plate, int index) BlastPoint(int blast, int lights)
    {
        int round = blast / 2;
        if (blast % 2 == 1) return (true, round % 2);
        return (false, lights <= 0 ? 0 : round * Mathf.Max(1, lights / 2) % lights);
    }

    public static bool InGap(int slot, int gapStart) => slot >= gapStart && slot < gapStart + GapWidth;

    public static float WarnTime(float baseWarn, bool fury) => fury ? baseWarn * FuryWarnScale : baseWarn;
    public static int FanVolleys(bool fury) => fury ? 3 : 2;
    public static int BurstShots(bool fury) => fury ? 7 : 5;
}
