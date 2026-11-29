using System;
using System.Collections.Generic;
using UnityEngine;

// something that keeps its own history, for Rewind
public interface IRewindable
{
    void Record(float time);
    void Restore(float time);
    void Cut(float time);
}

// one value over time, stored only when it changes
public class Track<T> where T : IEquatable<T>
{
    private readonly List<float> m_Times = new();
    private readonly List<T> m_Values = new();

    public bool Empty => m_Values.Count == 0;

    public void Record(float time, T value)
    {
        int last = m_Values.Count - 1;
        if (last >= 0 && m_Values[last].Equals(value)) return;
        if (last >= 0 && m_Times[last] >= time) m_Values[last] = value;
        else
        {
            m_Times.Add(time);
            m_Values.Add(value);
        }
    }

    // the last value at or before time
    public T At(float time) => m_Values[Mathf.Max(0, History.Before(m_Times, time))];

    public void Cut(float time) => History.Cut(m_Times, m_Values, time);
}

// a position over time, blended between samples. a still stretch keeps only its first and last sample, so it doesn't slide
public class Motion
{
    private readonly List<float> m_Times = new();
    private readonly List<Vector3> m_Positions = new();

    public bool Empty => m_Positions.Count == 0;

    public void Record(float time, Vector3 position)
    {
        int last = m_Positions.Count - 1;
        if (last >= 0 && m_Times[last] >= time) m_Positions[last] = position;
        else if (last >= 1 && m_Positions[last] == position && m_Positions[last - 1] == position) m_Times[last] = time;
        else
        {
            m_Times.Add(time);
            m_Positions.Add(position);
        }
    }

    public Vector3 At(float time)
    {
        // TODO(human)
        return m_Positions[Mathf.Max(0, History.Before(m_Times, time))];
    }

    public void Cut(float time) => History.Cut(m_Times, m_Positions, time);
}

public static class History
{
    // the last sample at or before time, -1 when they're all later
    public static int Before(List<float> times, float time)
    {
        int i = times.BinarySearch(time);
        return i >= 0 ? i : ~i - 1;
    }

    // play goes on from time, so what came after never happened
    public static void Cut<T>(List<float> times, List<T> values, float time)
    {
        int from = Before(times, time) + 1;
        times.RemoveRange(from, times.Count - from);
        values.RemoveRange(from, values.Count - from);
    }
}
