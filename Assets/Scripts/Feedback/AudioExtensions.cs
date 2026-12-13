using UnityEngine;

public static class AudioExtensions
{
    // One-shot with a random pitch so repeated hits, shots and warnings do not sound machine-identical.
    public static bool PlayVaried(this AudioSource source, AudioClip clip, float minPitch, float maxPitch, float volume = 1f)
    {
        if (!source || !clip) return false;
        source.pitch = Random.Range(minPitch, maxPitch);
        source.PlayOneShot(clip, volume);
        return true;
    }
}
