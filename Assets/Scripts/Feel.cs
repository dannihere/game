using System.Collections.Generic;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Pool;

[DefaultExecutionOrder(-20)]
public class Feel : MonoBehaviour
{
    public float hitStopDuration = 0.06f;
    public float hitStopScale = 0.05f;
    public float shakeForce = 0.16f;
    public float shakeGain = 0.35f;

    public bool Stopping => hitStopLeft > 0f;
    public bool HoldTime;

    GameAudio audio;
    CinemachineImpulseSource impulse;
    ParticleSystem impact;
    ParticleSystem motes;
    ObjectPool<SpriteRenderer> ghosts;
    ObjectPool<SpriteRenderer> slashes;
    ObjectPool<TextMeshPro> numbers;
    readonly List<SpriteRenderer> liveGhosts = new List<SpriteRenderer>();
    readonly List<float> ghostLeft = new List<float>();
    readonly List<SpriteRenderer> liveSlashes = new List<SpriteRenderer>();
    readonly List<float> slashLeft = new List<float>();
    readonly List<TextMeshPro> liveNumbers = new List<TextMeshPro>();
    readonly List<float> numberLeft = new List<float>();
    readonly List<Vector3> numberFrom = new List<Vector3>();
    float hitStopLeft;
    int particleSystemsAtStart;

    void Awake()
    {
        audio = GetComponent<GameAudio>();
        if (audio == null)
            audio = gameObject.AddComponent<GameAudio>();
        EnsurePools();
        BuildParticles();
        particleSystemsAtStart = FindObjectsByType<ParticleSystem>().Length;
    }

    void Start()
    {
        EnsureActors();
        EnsureImpulse();
    }

    void OnDisable()
    {
        CancelHitStop();
    }

    void Update()
    {
        if (HoldTime)
        {
            Time.timeScale = 0f;
            return;
        }

        if (hitStopLeft > 0f)
        {
            hitStopLeft -= Time.unscaledDeltaTime;
            if (hitStopLeft <= 0f)
                Time.timeScale = 1f;
        }

        Tick(liveGhosts, ghostLeft, ghosts, true);
        Tick(liveSlashes, slashLeft, slashes, false, true);
        TickNumbers();
    }

    public void HitStop()
    {
        if (HoldTime)
            return;
        hitStopLeft = hitStopDuration;
        Time.timeScale = hitStopScale;
    }

    public void CancelHitStop()
    {
        hitStopLeft = 0f;
        if (HoldTime)
        {
            Time.timeScale = 0f;
            return;
        }
        if (Time.timeScale < 0.99f)
            Time.timeScale = 1f;
    }

    public void Shake(float force)
    {
        if (impulse == null)
            return;
        impulse.GenerateImpulseWithVelocity(new Vector3(force, force * 0.65f, 0f));
    }

    public void Burst(Vector2 point)
    {
        if (impact == null)
            return;
        var emit = new ParticleSystem.EmitParams
        {
            position = point,
            applyShapeToPosition = true
        };
        impact.Emit(emit, 8);
    }

    public void Ghost(Vector2 point, Sprite sprite, Color color, Vector3 scale)
    {
        EnsurePools();
        var view = ghosts.Get();
        view.sprite = sprite;
        view.color = new Color(color.r, color.g, color.b, 0.45f);
        view.transform.position = point;
        view.transform.localScale = scale;
        liveGhosts.Add(view);
        ghostLeft.Add(0.18f);
    }

    public void Slash(Vector2 point, Vector2 direction, Sprite sprite)
    {
        ShowSlash(point, direction, sprite, new Vector3(1.9f, 1.9f, 1f), Palette.Accent, 0.28f);
        PlaySwing();
    }

    public void Mark(Vector2 point, Vector3 scale, Color color, float life, Sprite sprite)
    {
        ShowSlash(point, Vector2.right, sprite, scale, color, life);
    }

    public void PlaySwing()
    {
        if (audio != null)
            audio.Play(audio.Swing, 0.55f);
    }

    public void Number(Vector2 point, int amount, bool againstPlayer, bool crit = false)
    {
        var color = againstPlayer ? Palette.Melee : Palette.Accent;
        if (crit && !againstPlayer)
            color = Palette.Ink;
        FloatText(point, amount.ToString(), color, crit ? 8f : 5f);
    }

    public void FloatText(Vector2 point, string content, Color color, float size)
    {
        EnsurePools();
        var text = numbers.Get();
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.transform.position = point + Vector2.up * 0.45f;
        liveNumbers.Add(text);
        numberLeft.Add(0f);
        numberFrom.Add(text.transform.position);
    }

    void ShowSlash(Vector2 point, Vector2 direction, Sprite sprite, Vector3 scale, Color color, float life)
    {
        EnsurePools();
        var view = slashes.Get();
        view.sprite = sprite;
        view.color = color;
        view.transform.position = point;
        view.transform.right = direction.sqrMagnitude > 0.0001f ? (Vector3)direction : Vector3.right;
        view.transform.localScale = scale;
        liveSlashes.Add(view);
        slashLeft.Add(life);
    }

    public int ParticleSystemCount => FindObjectsByType<ParticleSystem>().Length;
    public int ParticleSystemsAtStart => particleSystemsAtStart;
    public int ImpactCount => impact != null ? impact.particleCount : 0;
    public int MoteCount => motes != null ? motes.particleCount : 0;

    public void PlayHurt()
    {
        if (audio != null)
            audio.Play(audio.Hurt, 0.9f);
    }

    public void PlayHit()
    {
        if (audio != null)
            audio.Play(audio.Hit, 0.85f);
    }

    public void PlayDeath()
    {
        if (audio != null)
            audio.Play(audio.Death, 0.9f);
    }

    public void PlayDodge()
    {
        if (audio != null)
            audio.Play(audio.Dodge, 0.6f);
    }

    public void PrepareActors()
    {
        EnsureActors();
    }

    void EnsureActors()
    {
        foreach (var health in FindObjectsByType<Health>())
        {
            if (health.GetComponent<Knockback>() == null)
                health.gameObject.AddComponent<Knockback>();

            var visual = health.GetComponentInChildren<SpriteRenderer>();
            var host = visual != null ? visual.gameObject : health.gameObject;
            if (host.GetComponent<BodyLook>() == null)
            {
                var look = host.AddComponent<BodyLook>();
                look.sprite = visual;
            }

            if (health.GetComponent<CombatFeedback>() == null)
                health.gameObject.AddComponent<CombatFeedback>();
        }
    }

    void EnsureImpulse()
    {
        impulse = GetComponent<CinemachineImpulseSource>();
        if (impulse == null)
            impulse = gameObject.AddComponent<CinemachineImpulseSource>();

        var definition = impulse.ImpulseDefinition;
        definition.ImpulseChannel = 1;
        definition.ImpulseDuration = 0.12f;
        definition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
        definition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
        definition.DissipationDistance = 40f;
        impulse.DefaultVelocity = new Vector3(shakeForce, shakeForce * 0.65f, 0f);

        var vcam = FindAnyObjectByType<CinemachineCamera>();
        if (vcam == null)
            return;
        var listener = vcam.GetComponent<CinemachineImpulseListener>();
        if (listener == null)
            listener = vcam.gameObject.AddComponent<CinemachineImpulseListener>();
        listener.ChannelMask = 1;
        listener.Gain = shakeGain;
        listener.Use2DDistance = true;
    }

    void EnsurePools()
    {
        if (ghosts != null && slashes != null && numbers != null)
            return;
        if (ghosts == null)
            ghosts = PoolSprite("Ghost", 8, 11);
        if (slashes == null)
            slashes = PoolSprite("Slash", 16, 4);
        if (numbers == null)
            numbers = BuildNumbers();
    }

    void BuildPools()
    {
        EnsurePools();
    }

    ObjectPool<TextMeshPro> BuildNumbers()
    {
        var font = FontForNumbers();
        return new ObjectPool<TextMeshPro>(
            () =>
            {
                var go = new GameObject("DamageNumber");
                go.SetActive(false);
                var text = go.AddComponent<TextMeshPro>();
                text.font = font;
                text.fontSize = 5f;
                text.alignment = TextAlignmentOptions.Center;
                text.rectTransform.sizeDelta = new Vector2(2f, 1f);
                text.GetComponent<Renderer>().sortingOrder = 30;
                return text;
            },
            text => text.gameObject.SetActive(true),
            text => text.gameObject.SetActive(false),
            text => Destroy(text.gameObject),
            false,
            8,
            16);
    }

    ObjectPool<SpriteRenderer> PoolSprite(string name, int order, int capacity)
    {
        return new ObjectPool<SpriteRenderer>(
            () =>
            {
                var go = new GameObject(name);
                go.SetActive(false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sortingOrder = order;
                return renderer;
            },
            renderer => renderer.gameObject.SetActive(true),
            renderer => renderer.gameObject.SetActive(false),
            renderer => Destroy(renderer.gameObject),
            false,
            capacity,
            capacity * 2);
    }

    static TMP_FontAsset FontForNumbers()
    {
        var os = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "SimHei", "Arial" },
            48);
        return TMP_FontAsset.CreateFontAsset(os);
    }

    void BuildParticles()
    {
        var shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        var material = shader != null ? new Material(shader) : null;

        impact = MakeSystem("Impact", material, false);
        var impactMain = impact.main;
        impactMain.startLifetime = 0.4f;
        impactMain.startSpeed = 2.2f;
        impactMain.startSize = 0.12f;
        impactMain.startColor = Palette.Accent;
        impactMain.simulationSpace = ParticleSystemSimulationSpace.World;
        impactMain.maxParticles = 48;
        var impactColor = impact.colorOverLifetime;
        impactColor.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Palette.Accent, 0f), new GradientColorKey(Palette.Accent, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        impactColor.color = gradient;
        var impactSize = impact.sizeOverLifetime;
        impactSize.enabled = true;
        impactSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        var impactRenderer = impact.GetComponent<ParticleSystemRenderer>();
        impactRenderer.sortingOrder = 18;
        if (impactRenderer.material != null)
            impactRenderer.material.mainTexture = PixelArt.Soft().texture;

        motes = MakeSystem("Motes", material, true);
        var moteMain = motes.main;
        moteMain.startLifetime = 3.2f;
        moteMain.startSpeed = 0.12f;
        moteMain.startSize = 0.09f;
        var moteColor = Palette.Ink;
        moteColor.a = 0.35f;
        moteMain.startColor = moteColor;
        moteMain.simulationSpace = ParticleSystemSimulationSpace.World;
        moteMain.maxParticles = 24;
        var moteShape = motes.shape;
        moteShape.shapeType = ParticleSystemShapeType.Box;
        moteShape.scale = new Vector3(16f, 9f, 0.1f);
        var moteEmission = motes.emission;
        moteEmission.rateOverTime = 4f;
        var moteRenderer = motes.GetComponent<ParticleSystemRenderer>();
        moteRenderer.sortingOrder = 3;
        if (moteRenderer.material != null)
            moteRenderer.material.mainTexture = PixelArt.Soft().texture;
        motes.Play();
    }

    ParticleSystem MakeSystem(string name, Material material, bool loop)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var system = go.AddComponent<ParticleSystem>();
        var main = system.main;
        main.loop = loop;
        main.playOnAwake = false;
        main.gravityModifier = 0f;
        var emission = system.emission;
        emission.rateOverTime = 0f;
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        if (material != null)
            renderer.material = material;
        return system;
    }

    void Tick(List<SpriteRenderer> views, List<float> left, ObjectPool<SpriteRenderer> pool, bool fade, bool slashFade = false)
    {
        for (var i = views.Count - 1; i >= 0; i--)
        {
            left[i] -= Time.deltaTime;
            if (views[i] != null && (fade || slashFade))
            {
                var color = views[i].color;
                color.a = fade
                    ? Mathf.Clamp01(left[i] / 0.18f) * 0.45f
                    : Mathf.Clamp01(left[i] / 0.28f);
                views[i].color = color;
            }

            if (left[i] > 0f)
                continue;
            pool.Release(views[i]);
            views.RemoveAt(i);
            left.RemoveAt(i);
        }
    }

    void TickNumbers()
    {
        const float life = 0.6f;
        for (var i = liveNumbers.Count - 1; i >= 0; i--)
        {
            numberLeft[i] += Time.deltaTime;
            var t = Mathf.Clamp01(numberLeft[i] / life);
            var text = liveNumbers[i];
            text.transform.position = numberFrom[i] + Vector3.up * (0.8f * Ease.OutCubic(t));
            var color = text.color;
            color.a = 1f - t;
            text.color = color;
            if (t < 1f)
                continue;
            numbers.Release(text);
            liveNumbers.RemoveAt(i);
            numberLeft.RemoveAt(i);
            numberFrom.RemoveAt(i);
        }
    }
}
