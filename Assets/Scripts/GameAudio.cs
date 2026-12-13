using UnityEngine;

public class GameAudio : MonoBehaviour
{
    public float sfxGain = 1f;
    public float musicGain = 1f;

    public AudioClip Swing { get; private set; }
    public AudioClip Hit { get; private set; }
    public AudioClip Hurt { get; private set; }
    public AudioClip Death { get; private set; }
    public AudioClip Dodge { get; private set; }
    public AudioClip Click { get; private set; }
    public AudioClip Sting { get; private set; }
    public AudioClip Pickup { get; private set; }

    AudioSource sfx;
    AudioSource bed;
    const float BedBase = 0.18f;

    void Awake()
    {
        Swing = Sweep(0.07f, 620f, 160f, 0.35f, true);
        Hit = Tick();
        Hurt = Sweep(0.12f, 150f, 90f, 0.55f, false);
        Death = Sweep(0.22f, 420f, 70f, 0.5f, false);
        Dodge = Sweep(0.09f, 880f, 1320f, 0.35f, false);
        Click = NoiseBurst(0.02f);
        Sting = Triad();
        Pickup = Sweep(0.05f, 700f, 1200f, 0.32f, false);

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;

        bed = gameObject.AddComponent<AudioSource>();
        bed.clip = BrownBed(4f);
        bed.loop = true;
        bed.playOnAwake = false;
        bed.spatialBlend = 0f;
        musicGain = MetaSave.Music;
        sfxGain = MetaSave.Sfx;
        ApplyMusic();
        bed.Play();
    }

    public void SetSfxGain(float value)
    {
        sfxGain = Mathf.Clamp01(value);
    }

    public void SetMusicGain(float value)
    {
        musicGain = value;
        ApplyMusic();
    }

    public void Play(AudioClip clip, float volume = 0.8f)
    {
        if (clip == null || sfx == null)
            return;
        sfx.pitch = Random.Range(0.92f, 1.08f);
        sfx.PlayOneShot(clip, volume * sfxGain);
    }

    public bool BedPlaying => bed != null && bed.isPlaying;
    public float BedVolume => bed != null ? bed.volume : 0f;

    void ApplyMusic()
    {
        if (bed != null)
            bed.volume = BedBase * musicGain;
    }

    static float Edge(float time, float length)
    {
        const float fade = 0.005f;
        return Mathf.Min(Mathf.Clamp01(time / fade), Mathf.Clamp01((length - time) / fade));
    }

    static float Hash(int i)
    {
        var x = Mathf.Sin(i * 12.9898f) * 43758.5453f;
        return (x - Mathf.Floor(x)) * 2f - 1f;
    }

    static AudioClip Clip(string name, float[] data, int rate)
    {
        var clip = AudioClip.Create(name, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Sweep(float length, float from, float to, float amplitude, bool addNoise)
    {
        const int rate = 44100;
        var count = Mathf.CeilToInt(rate * length);
        var data = new float[count];
        var phase = 0f;
        for (var i = 0; i < count; i++)
        {
            var time = i / (float)rate;
            var hz = Mathf.Lerp(from, to, time / length);
            phase += hz / rate;
            var sample = Mathf.Sin(phase * Mathf.PI * 2f);
            if (addNoise)
                sample = sample * 0.65f + Hash(i) * 0.35f;
            data[i] = sample * amplitude * Edge(time, length);
        }

        return Clip("sweep", data, rate);
    }

    static AudioClip Tick()
    {
        const int rate = 44100;
        const float length = 0.045f;
        var count = Mathf.CeilToInt(rate * length);
        var data = new float[count];
        for (var i = 0; i < count; i++)
        {
            var time = i / (float)rate;
            var decay = Mathf.Exp(-time * 48f);
            data[i] = Hash(i) * decay * 0.7f * Edge(time, length);
        }

        return Clip("tick", data, rate);
    }

    static AudioClip NoiseBurst(float length)
    {
        const int rate = 44100;
        var count = Mathf.CeilToInt(rate * length);
        var data = new float[count];
        for (var i = 0; i < count; i++)
        {
            var time = i / (float)rate;
            data[i] = Hash(i + 3) * 0.45f * Edge(time, length);
        }

        return Clip("click", data, rate);
    }

    static AudioClip Triad()
    {
        const int rate = 44100;
        float[] notes = { 523f, 659f, 784f };
        const float note = 0.12f;
        var count = Mathf.CeilToInt(rate * (note * notes.Length));
        var data = new float[count];
        for (var n = 0; n < notes.Length; n++)
        {
            var start = Mathf.FloorToInt(rate * note * n * 0.82f);
            var samples = Mathf.CeilToInt(rate * note);
            var phase = 0f;
            for (var i = 0; i < samples && start + i < count; i++)
            {
                var time = i / (float)rate;
                phase += notes[n] / rate;
                data[start + i] += Mathf.Sin(phase * Mathf.PI * 2f) * 0.28f * Edge(time, note);
            }
        }

        return Clip("sting", data, rate);
    }

    static AudioClip BrownBed(float length)
    {
        const int rate = 22050;
        var count = Mathf.CeilToInt(rate * length);
        var data = new float[count];
        var brown = 0f;
        const float fade = 0.02f;
        for (var i = 0; i < count; i++)
        {
            brown = Mathf.Clamp(brown + Hash(i) * 0.04f, -1f, 1f);
            var time = i / (float)rate;
            var loopFade = Mathf.Min(Mathf.Clamp01(time / fade), Mathf.Clamp01((length - time) / fade));
            data[i] = brown * 0.35f * loopFade;
        }

        return Clip("bed", data, rate);
    }
}
