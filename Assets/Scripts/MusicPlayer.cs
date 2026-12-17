using UnityEngine;

// Looping music on the camera. The fight with Warden has its own track, and everything else (menu, route, results)
// shares the level theme, which pauses during the fight and then goes on from the same point.
// It reads the run's state every frame, so death, Esc, victory and the 0-3 keys need no extra calls.
public sealed class MusicPlayer : MonoBehaviour
{
    [SerializeField] RunController run;
    [SerializeField] AudioSource level, boss;
    [Tooltip("Second voice with the level theme. It covers the end of the track while it starts again.")]
    [SerializeField] AudioSource levelTail;
    [SerializeField, Range(0f, 1f)] float levelVolume = 0.4f;
    [SerializeField, Range(0f, 1f)] float bossVolume = 0.4f;
    [Tooltip("Seconds to change between the level and the boss theme.")]
    [SerializeField, Min(0.01f)] float fadeTime = 1f;
    [Tooltip("Second where the level theme starts again. The track dies away after it, too quiet for the last stretches.")]
    [SerializeField, Min(1f)] float levelEnd = 208f;
    [SerializeField, Min(0.01f)] float loopFade = 3f;

    float fight;       // 0 = level theme, 1 = boss theme
    float restart = 1; // progress of the level theme's new lap over the old one

    void OnEnable() => Apply();

    void Update() => Step(Time.unscaledDeltaTime, run.Current == RunController.State.Boss);

    public void Step(float dt, bool fighting)
    {
        StepFight(dt, fighting ? 1f : 0f);
        if (fight < 1f) StepLoop(dt);
        Apply();
    }

    void StepFight(float dt, float target)
    {
        if (fight == target) return;
        // Each fight starts its theme from the beginning. A track that is still fading out just comes back.
        if (fight == 0f) boss.Play();
        if (fight == 1f) level.UnPause();
        fight = Mathf.MoveTowards(fight, target, dt / fadeTime);
        if (fight == 0f) boss.Stop();
        if (fight < 1f) return;
        level.Pause();
        levelTail.Stop();
        restart = 1f;
    }

    void StepLoop(float dt)
    {
        if (restart == 1f)
        {
            if (level.time < levelEnd) return;
            (level, levelTail) = (levelTail, level);
            level.Play();
            restart = 0f;
        }
        restart = Mathf.MoveTowards(restart, 1f, dt / loopFade);
        if (restart == 1f) levelTail.Stop();
    }

    // Equal-power curves: the music keeps its loudness halfway through a fade.
    void Apply()
    {
        float theme = levelVolume * Mathf.Cos(fight * Mathf.PI * 0.5f);
        level.volume = theme * Mathf.Sin(restart * Mathf.PI * 0.5f);
        levelTail.volume = theme * Mathf.Cos(restart * Mathf.PI * 0.5f);
        boss.volume = bossVolume * Mathf.Sin(fight * Mathf.PI * 0.5f);
    }
}
