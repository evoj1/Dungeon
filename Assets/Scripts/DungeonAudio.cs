using UnityEngine;

// Small offline sound bank. All clips are generated once, independent of frame rate.
public sealed class DungeonAudio : MonoBehaviour
{
    AudioSource jet, effects;
    AudioClip hit, hot, bell, lost, victory;
    int previousHP = 100;
    bool wasHot;
    const int Rate = 24000;

    void Awake()
    {
        jet = gameObject.AddComponent<AudioSource>();
        effects = gameObject.AddComponent<AudioSource>();
        jet.loop = true;
        jet.volume = .34f;
        jet.clip = Tone(1, 0, 0, 1, true);
        hit = Tone(.19f,145,44,.48f);
        hot = Tone(.4f,850,265,.17f);
        bell = Tone(.45f,494,494,0);
        victory = Tone(1.7f,392,392,0,false,true);
        lost = Tone(1.25f,220,73,.05f);
    }

    static AudioClip Tone(float seconds, float low, float high, float noise, bool loop = false, bool chord = false)
    {
        var random = new System.Random(704);
        var data = new float[(int)(Rate * seconds)];
        float wave = 0, wind = 0;
        for (int i = 0; i < data.Length; ++i)
        {
            float t = (float)i / Rate, u = t / seconds;
            wave += 2 * Mathf.PI * Mathf.Lerp(low, high, u) / Rate;
            wind = Mathf.Lerp(wind,(float)random.NextDouble()*2-1,.17f);
            float note = Mathf.Sin(wave) + .28f*Mathf.Sin(2.003f*wave);
            if (chord) note = (note + Mathf.Sin(wave*1.25f) + Mathf.Sin(wave*1.5f))*.48f;
            float env = loop ? 1f : Mathf.Min(1,t*120) * Mathf.Pow(1-u,2);
            data[i] = env * (note*.18f + wind*noise*.95f);
        }
        var audio = AudioClip.Create("Dungeon", data.Length,1,Rate,false);
        audio.SetData(data,0);
        return audio;
    }

    public void StateChanged(GameSession.Phase mode)
    {
        jet.Stop();
        effects.Stop();
        if (mode == GameSession.Phase.Battle) effects.PlayOneShot(bell,.45f);
        if (mode == GameSession.Phase.Victory) effects.PlayOneShot(victory);
        if (mode == GameSession.Phase.Defeat) effects.PlayOneShot(lost);
    }

    public void Combat(bool firing, int hp, bool overheated)
    {
        if (firing && !jet.isPlaying) jet.Play();
        if (!firing && jet.isPlaying) jet.Stop();
        if (hp < previousHP) effects.PlayOneShot(hit);
        if (overheated && !wasHot) effects.PlayOneShot(hot);
        wasHot = overheated;
        previousHP = hp;
    }
}
