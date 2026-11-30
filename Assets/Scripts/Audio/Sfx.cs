using System.Collections.Generic;
using FMODUnity;
using UnityEngine;

// every one-shot goes through here, so a rewind can play it back reversed
public static class Sfx
{
    public static readonly SoundLog Log = new();

    private const string Direction = "Direction";

    public static void Play(EventReference sound, Vector3 at)
    {
        if (sound.IsNull || CharacterTime.World == TimeState.Rewinding) return;
        RuntimeManager.PlayOneShot(sound, at);
        Log.Add(new PlayedSound { sound = sound, at = at, time = Rewind.Now });
    }

    public static void PlayAny(EventReference[] sounds, Vector3 at)
    {
        if (sounds != null && sounds.Length > 0) Play(sounds[Random.Range(0, sounds.Length)], at);
    }

    // only events with a Direction parameter (Forward/Reverse) have reversed instruments
    public static void PlayReversed(EventReference sound, Vector3 at)
    {
        if (RuntimeManager.StudioSystem.getEventByID(sound.Guid, out var description) != FMOD.RESULT.OK
            || description.getParameterDescriptionByName(Direction, out _) != FMOD.RESULT.OK) return;
        description.createInstance(out var instance);
        instance.set3DAttributes(at.To3DAttributes());
        instance.setParameterByNameWithLabel(Direction, "Reverse");
        instance.start();
        instance.release();
    }
}

public struct PlayedSound
{
    public EventReference sound;
    public Vector3 at;
    public float time; // Rewind.Now
}

public class SoundLog : IRewindable
{
    private readonly List<PlayedSound> m_Played = new();

    public void Add(PlayedSound played) => m_Played.Add(played);

    public void Record(float time) { } // filled by Sfx.Play

    public void Restore(float time)
    {
        // TODO
    }

    public void Cut(float time) => m_Played.RemoveAll(played => played.time > time);
}
