using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 複数のパートの音源を、同じ時刻にぴったりそろえて鳴らす。
/// 止めたり鳴らし直したりするとずれるので、パートの出し入れは音量で行う。
/// </summary>
public class StemPlayer
{
    readonly List<AudioSource> sources = new List<AudioSource>();
    public double StartDsp { get; private set; }
    public float Length { get; private set; }

    public StemPlayer(GameObject host, IList<AudioClip> clips, float volume)
    {
        foreach (var c in clips)
        {
            if (c == null) continue;
            var a = host.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 0f;
            a.hideFlags = HideFlags.HideInInspector;
            a.clip = c;
            a.volume = volume;
            sources.Add(a);
            Length = Mathf.Max(Length, c.length);
        }
    }

    public int Count => sources.Count;

    /// <summary>delay 秒後に、全部のパートを同時に鳴らし始める</summary>
    public void Play(double delay = 0.3)
    {
        StartDsp = AudioSettings.dspTime + delay;
        foreach (var a in sources)
        {
            a.Stop();
            a.timeSamples = 0;
            a.PlayScheduled(StartDsp);
        }
    }

    public void Stop()
    {
        foreach (var a in sources) a.Stop();
    }

    public void SetVolume(int i, float v)
    {
        if (i >= 0 && i < sources.Count) sources[i].volume = v;
    }

    /// <summary>鳴り始めてからの秒数（まだなら負）</summary>
    public double Time => AudioSettings.dspTime - StartDsp;
}
