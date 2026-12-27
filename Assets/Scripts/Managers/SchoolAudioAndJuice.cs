using UnityEngine;

public class SchoolAudioAndJuice : MonoBehaviour
{
    public static SchoolAudioAndJuice Instance { get; private set; }

    [Header("İsteğe Bağlı Özel Ses Dosyaları (Boşsa prosedürel ses çalar)")]
    public AudioClip customBellClip;
    public AudioClip customPopClip;
    public AudioClip customCashClip;
    public AudioClip customNotifyClip;
    public AudioClip customAlertClip;
    public AudioClip customClickClip;

    [Range(0f, 1f)] public float masterVolume = 0.45f;
    public bool IsMuted { get; private set; }

    private AudioSource audioSource;
    private AudioClip bellClip;
    private AudioClip popClip;
    private AudioClip cashClip;
    private AudioClip notifyClip;
    private AudioClip alertClip;
    private AudioClip clickClip;

    private float popCooldown = 0f;
    private ParticleSystem burstParticles;

    void Awake()
    {
        Instance = this;
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        BuildProceduralClips();
        BuildBurstParticlePool();
    }

    void Update()
    {
        if (popCooldown > 0f)
            popCooldown -= Time.unscaledDeltaTime;
    }

    public void ToggleMute()
    {
        IsMuted = !IsMuted;
    }

    void PlayClip(AudioClip custom, AudioClip fallback, float volMult = 1f)
    {
        if (IsMuted || audioSource == null) return;
        AudioClip clip = custom != null ? custom : fallback;
        if (clip != null)
            audioSource.PlayOneShot(clip, masterVolume * volMult);
    }

    public void PlaySchoolBell()       => PlayClip(customBellClip, bellClip, 0.85f);
    public void PlayCashRegister()     => PlayClip(customCashClip, cashClip, 0.72f);
    public void PlayNotificationPing() => PlayClip(customNotifyClip, notifyClip, 0.65f);
    public void PlayAlertTone()        => PlayClip(customAlertClip, alertClip, 0.72f);
    public void PlayUIClick()          => PlayClip(customClickClip, clickClip, 0.35f);

    public void PlayWastePop()
    {
        if (popCooldown > 0f) return;
        popCooldown = 0.06f;
        PlayClip(customPopClip, popClip, 0.55f);
    }

    public void SpawnPickupBurst(Vector3 worldPos, Color color)
    {
        if (burstParticles == null) return;
        var emitParams = new ParticleSystem.EmitParams
        {
            position = worldPos + Vector3.up * 0.2f,
            startColor = color,
            startSize = 0.20f,
            startLifetime = 0.42f,
            applyShapeToPosition = true
        };
        burstParticles.Emit(emitParams, 7);
    }

    void BuildBurstParticlePool()
    {
        GameObject obj = new GameObject("PickupBurstParticles");
        obj.transform.SetParent(transform);
        burstParticles = obj.AddComponent<ParticleSystem>();
        burstParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = burstParticles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 3.6f);
        main.gravityModifier = 0.9f;
        main.maxParticles = 128;

        var emission = burstParticles.emission;
        emission.enabled = false;

        var shape = burstParticles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.18f;

        var sizeOverLife = burstParticles.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var rend = obj.GetComponent<ParticleSystemRenderer>();
        rend.material = CreateUrpParticleMaterial(Color.white);
    }

    public static Material CreateUrpParticleMaterial(Color tint)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
        Material mat = new Material(sh);
        mat.color = tint;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        return mat;
    }

    void BuildProceduralClips()
    {
        bellClip = CreateTwoToneChime("Proc_Bell", 659.25f, 523.25f, 0.95f, 0.35f);
        popClip = CreateSweepTone("Proc_Pop", 320f, 680f, 0.09f, 0.32f);
        cashClip = CreateTwoToneChime("Proc_Cash", 987.77f, 1318.51f, 0.24f, 0.28f);
        notifyClip = CreateTwoToneChime("Proc_Notify", 587.33f, 880f, 0.19f, 0.22f);
        alertClip = CreateDoublePulse("Proc_Alert", 440f, 349.23f, 0.28f, 0.25f);
        clickClip = CreateSweepTone("Proc_Click", 520f, 420f, 0.035f, 0.20f);
    }

    AudioClip CreateTwoToneChime(string clipName, float f1, float f2, float duration, float amp)
    {
        const int sr = 44100;
        int samples = Mathf.Max(1, Mathf.RoundToInt(sr * duration));
        float[] data = new float[samples];
        int split = samples / 2;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / sr;
            float localT = (i < split) ? (float)i / split : (float)(i - split) / (samples - split);
            float env = Mathf.Sin(Mathf.Min(1f, localT * 18f) * Mathf.PI * 0.5f) * Mathf.Exp(-localT * 3.8f);
            float freq = (i < split) ? f1 : f2;
            float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.8f + Mathf.Sin(4f * Mathf.PI * freq * t) * 0.2f;
            data[i] = wave * env * amp;
        }

        AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip CreateSweepTone(string clipName, float fStart, float fEnd, float duration, float amp)
    {
        const int sr = 44100;
        int samples = Mathf.Max(1, Mathf.RoundToInt(sr * duration));
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float u = (float)i / samples;
            float freq = Mathf.Lerp(fStart, fEnd, u);
            phase += 2f * Mathf.PI * freq / sr;
            float env = Mathf.Sin(u * Mathf.PI);
            data[i] = Mathf.Sin(phase) * env * amp;
        }

        AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip CreateDoublePulse(string clipName, float f1, float f2, float duration, float amp)
    {
        const int sr = 44100;
        int samples = Mathf.Max(1, Mathf.RoundToInt(sr * duration));
        float[] data = new float[samples];
        int mid = samples / 2;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / sr;
            float localU = (i < mid) ? (float)i / mid : (float)(i - mid) / (samples - mid);
            float env = (localU < 0.78f) ? Mathf.Sin((localU / 0.78f) * Mathf.PI) : 0f;
            float freq = (i < mid) ? f1 : f2;
            data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * amp;
        }

        AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }
}
