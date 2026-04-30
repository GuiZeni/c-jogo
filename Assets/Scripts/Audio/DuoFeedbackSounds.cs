using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class DuoFeedbackSounds : MonoBehaviour
{
    AudioSource _src;
    AudioClip _correct;
    AudioClip _wrong;

    void Awake()
    {
        _src = GetComponent<AudioSource>();
        _src.playOnAwake = false;
        _correct = BuildCorrectClip();
        _wrong = BuildWrongClip();
    }

    public void PlayCorrect() => _src.PlayOneShot(_correct);

    public void PlayWrong() => _src.PlayOneShot(_wrong);

    static float ExpRamp(float v0, float v1, float t, float t0, float t1)
    {
        if (t <= t0) return v0;
        if (t >= t1) return v1;
        var u = (t - t0) / (t1 - t0);
        return v0 * Mathf.Pow(v1 / v0, u);
    }

    static AudioClip BuildCorrectClip()
    {
        const int sr = 44100;
        const float len = 0.4f;
        var n = (int)(sr * len);
        var data = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float f = t < 0.08f
                ? ExpRamp(523.25f, 659.25f, t, 0f, 0.08f)
                : t < 0.18f
                    ? ExpRamp(659.25f, 783.99f, t, 0.08f, 0.18f)
                    : 783.99f;
            phase += 2f * Mathf.PI * f / sr;
            float env = t < 0.02f ? Mathf.Lerp(0f, 0.2f, t / 0.02f)
                : Mathf.Max(0.0001f, 0.2f * Mathf.Exp(-6.5f * (t - 0.02f)));
            data[i] = Mathf.Sin(phase) * env;
        }

        var clip = AudioClip.Create("duo_correct", n, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip BuildWrongClip()
    {
        const int sr = 44100;
        const float len = 0.28f;
        var n = (int)(sr * len);
        var data = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float f = ExpRamp(180f, 120f, t, 0f, 0.12f);
            phase += 2f * Mathf.PI * f / sr;
            float tri = 2f * Mathf.Abs(2f * (phase / (2f * Mathf.PI) - Mathf.Floor(phase / (2f * Mathf.PI) + 0.5f))) - 1f;
            float env = t < 0.02f ? Mathf.Lerp(0f, 0.22f, t / 0.02f)
                : Mathf.Max(0.0001f, 0.22f * Mathf.Exp(-9f * (t - 0.02f)));
            data[i] = tri * env;
        }

        var clip = AudioClip.Create("duo_wrong", n, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }
}
