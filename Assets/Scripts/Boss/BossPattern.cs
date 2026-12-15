using System;
using System.Linq;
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

    // Which crown light fires each shot of the wall. Every light takes the same share, in order around the crown, so
    // the whole wall is seen leaving the boss and paths do not cross. Positions are relative to the boss's centre.
    public static int[] ShareLights(Vector2[] targets, Vector2[] lights)
    {
        var result = new int[targets.Length];
        if (targets.Length == 0 || lights.Length == 0) return result;
        int[] shots = Enumerable.Range(0, targets.Length).OrderBy(i => Mathf.Atan2(targets[i].y, targets[i].x)).ToArray();
        int[] around = Enumerable.Range(0, lights.Length).OrderBy(i => Mathf.Atan2(lights[i].y, lights[i].x)).ToArray();
        int share = (targets.Length + lights.Length - 1) / lights.Length;
        float best = float.PositiveInfinity;
        var trial = new int[targets.Length];
        // The crown spins: try every way of turning the shares and keep the one with the shortest paths.
        for (int turn = 0; turn < share * lights.Length; turn++)
        {
            float cost = 0f;
            for (int k = 0; k < shots.Length; k++)
            {
                int light = around[(k + turn) / share % lights.Length];
                trial[shots[k]] = light;
                cost += (targets[shots[k]] - lights[light]).sqrMagnitude;
            }
            if (cost >= best) continue;
            best = cost;
            Array.Copy(trial, result, trial.Length);
        }
        return result;
    }

    // ---------- Death ----------

    public const float Collapse = 0.8f; // fraction of the dying time when the blasts are over and the core draws breath

    // Blasts jump around the crown. With 8 lights each one is visited once.
    public static int BlastLight(int blast, int lights) => lights <= 0 ? 0 : blast * 3 % lights;

    // Moment of each blast as a fraction of the dying time: closer and closer, all before the collapse.
    public static float BlastTime(int blast, int blasts) =>
        Collapse * (1f - Mathf.Pow(1f - (float)blast / Mathf.Max(1, blasts), 1.5f));

    public static bool InGap(int slot, int gapStart) => slot >= gapStart && slot < gapStart + GapWidth;

    public static float WarnTime(float baseWarn, bool fury) => fury ? baseWarn * FuryWarnScale : baseWarn;
    public static int FanVolleys(bool fury) => fury ? 3 : 2;
    public static int BurstShots(bool fury) => fury ? 7 : 5;
}
