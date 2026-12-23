using UnityEngine;

public static class SimpleVfx
{
    private enum ParticleKind
    {
        Circle = 0,
        Shard = 1,
        Plus = 2
    }

    private static readonly Texture2D[] cachedTextures = new Texture2D[3];
    private static readonly Material[] cachedMaterials = new Material[3];

    public static void PlayFireballExplosion(Vector3 position, float radius, SpriteRenderer refRenderer)
    {
        float scale = Mathf.Clamp(radius, 0.7f, 2.2f);

        ParticleSystem smoke = CreateBaseSystem("VFX_FireballSmoke", position, ParticleKind.Circle, refRenderer, 0, false, 0.9f);
        var sm = smoke.main;
        sm.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 0.9f);
        sm.startSpeed = new ParticleSystem.MinMaxCurve(0.35f * scale, 1.15f * scale);
        sm.startSize = new ParticleSystem.MinMaxCurve(0.4f * scale, 0.72f * scale);
        sm.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.28f, 0.25f, 0.24f, 0.72f),
            new Color(0.45f, 0.42f, 0.4f, 0.55f));
        sm.gravityModifier = -0.22f;
        sm.maxParticles = 20;

        var se = smoke.emission;
        se.rateOverTime = 0f;
        se.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)6, (short)9) });

        var sShape = smoke.shape;
        sShape.enabled = true;
        sShape.shapeType = ParticleSystemShapeType.Circle;
        sShape.radius = 0.28f * scale;
        sShape.radiusThickness = 1f;

        ApplyFade(smoke, 0f, 0.45f);
        ApplySizeCurve(smoke, 0.7f, 1.55f);
        smoke.Play();
        Object.Destroy(smoke.gameObject, 1.4f);

        ParticleSystem sparks = CreateBaseSystem("VFX_FireballSparks", position, ParticleKind.Circle, refRenderer, 1, false, 0.7f);
        var fm = sparks.main;
        fm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
        fm.startSpeed = new ParticleSystem.MinMaxCurve(1.6f * scale, 3.8f * scale);
        fm.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.27f);
        fm.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.9f, 0.3f, 1f),
            new Color(1f, 0.32f, 0.05f, 1f));
        fm.gravityModifier = 0.45f;
        fm.maxParticles = 40;

        var fe = sparks.emission;
        fe.rateOverTime = 0f;
        fe.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)22, (short)30) });

        var fShape = sparks.shape;
        fShape.enabled = true;
        fShape.shapeType = ParticleSystemShapeType.Circle;
        fShape.radius = 0.16f * scale;
        fShape.radiusThickness = 1f;

        ApplyFade(sparks, 0f, 0.55f);
        ApplySizeCurve(sparks, 1f, 0.05f);
        sparks.Play();
        Object.Destroy(sparks.gameObject, 1.1f);
    }

    public static GameObject AttachFireTrail(Transform parent, SpriteRenderer refRenderer, float scale = 1f)
    {
        ParticleSystem ps = CreateBaseSystem("VFX_FireTrail", parent.position, ParticleKind.Circle, refRenderer, -1, true, 1f);
        ps.transform.SetParent(parent, true);
        ps.transform.localPosition = Vector3.zero;

        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.45f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f * scale, 0.28f * scale);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.9f, 0.3f, 1f),
            new Color(1f, 0.32f, 0.05f, 0.95f));
        main.gravityModifier = -0.1f;
        main.maxParticles = 60;

        var emission = ps.emission;
        emission.rateOverTime = 42f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f * scale;
        shape.radiusThickness = 1f;

        ApplyFade(ps, 0f, 0.45f);
        ApplySizeCurve(ps, 1f, 0f);

        ps.Play();
        return ps.gameObject;
    }

    public static void DetachAndStop(GameObject trailObj, float destroyDelay = 0.6f)
    {
        if (trailObj == null) return;

        trailObj.transform.SetParent(null, true);
        ParticleSystem ps = trailObj.GetComponent<ParticleSystem>();
        if (ps != null)
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        Object.Destroy(trailObj, destroyDelay);
    }

    public static void PlayTowerDestroy(Vector3 position, Team team, float scale, SpriteRenderer refRenderer)
    {
        ParticleSystem dust = CreateBaseSystem("VFX_TowerDust", position, ParticleKind.Circle, refRenderer, 0, false, 1f);
        var dm = dust.main;
        dm.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 0.95f);
        dm.startSpeed = new ParticleSystem.MinMaxCurve(0.45f * scale, 1.3f * scale);
        dm.startSize = new ParticleSystem.MinMaxCurve(0.48f * scale, 0.9f * scale);
        dm.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.76f, 0.72f, 0.64f, 0.68f),
            new Color(0.55f, 0.52f, 0.48f, 0.55f));
        dm.gravityModifier = -0.1f;
        dm.maxParticles = 20;

        var de = dust.emission;
        de.rateOverTime = 0f;
        de.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)8, (short)12) });

        var dShape = dust.shape;
        dShape.enabled = true;
        dShape.shapeType = ParticleSystemShapeType.Circle;
        dShape.radius = 0.35f * scale;
        dShape.radiusThickness = 1f;

        ApplyFade(dust, 0f, 0.4f);
        ApplySizeCurve(dust, 0.65f, 1.45f);
        dust.Play();
        Object.Destroy(dust.gameObject, 1.4f);

        ParticleSystem stones = CreateBaseSystem("VFX_TowerStones", position, ParticleKind.Shard, refRenderer, 1, false, 1f);
        var stm = stones.main;
        stm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
        stm.startSpeed = new ParticleSystem.MinMaxCurve(1.8f * scale, 4.0f * scale);
        stm.startSize = new ParticleSystem.MinMaxCurve(0.14f * scale, 0.27f * scale);
        stm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        stm.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.72f, 0.69f, 0.63f, 1f),
            new Color(0.45f, 0.43f, 0.4f, 1f));
        stm.gravityModifier = 1.15f;
        stm.maxParticles = 30;

        var ste = stones.emission;
        ste.rateOverTime = 0f;
        ste.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)16, (short)24) });

        var stShape = stones.shape;
        stShape.enabled = true;
        stShape.shapeType = ParticleSystemShapeType.Circle;
        stShape.radius = 0.25f * scale;
        stShape.arc = 180f;
        stShape.rotation = Vector3.zero;
        stShape.arcMode = ParticleSystemShapeMultiModeValue.Random;

        var stRot = stones.rotationOverLifetime;
        stRot.enabled = true;
        stRot.z = new ParticleSystem.MinMaxCurve(-7f, 7f);

        ApplyFade(stones, 0f, 0.65f);
        stones.Play();
        Object.Destroy(stones.gameObject, 1.4f);

        ParticleSystem crystals = CreateBaseSystem("VFX_TowerCrystals", position + Vector3.up * (0.25f * scale), ParticleKind.Shard, refRenderer, 2, false, 1f);
        var cm = crystals.main;
        cm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.9f);
        cm.startSpeed = new ParticleSystem.MinMaxCurve(1.9f * scale, 3.8f * scale);
        cm.startSize = new ParticleSystem.MinMaxCurve(0.13f * scale, 0.24f * scale);
        cm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        cm.startColor = team == Team.Player
            ? new ParticleSystem.MinMaxGradient(new Color(0.25f, 0.9f, 1f, 1f), new Color(0.2f, 0.55f, 1f, 1f))
            : new ParticleSystem.MinMaxGradient(new Color(1f, 0.35f, 0.25f, 1f), new Color(1f, 0.65f, 0.2f, 1f));
        cm.gravityModifier = 0.9f;
        cm.maxParticles = 12;

        var ce = crystals.emission;
        ce.rateOverTime = 0f;
        ce.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)4, (short)7) });

        var cShape = crystals.shape;
        cShape.enabled = true;
        cShape.shapeType = ParticleSystemShapeType.Circle;
        cShape.radius = 0.2f * scale;
        cShape.arc = 180f;
        cShape.rotation = Vector3.zero;
        cShape.arcMode = ParticleSystemShapeMultiModeValue.Random;

        var cRot = crystals.rotationOverLifetime;
        cRot.enabled = true;
        cRot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);

        ApplyFade(crystals, 0f, 0.6f);
        crystals.Play();
        Object.Destroy(crystals.gameObject, 1.3f);
    }

    public static void PlayHealAura(Vector3 position, float radius, float duration, Color tint, SpriteRenderer refRenderer)
    {
        float safeRadius = Mathf.Max(0.5f, radius);
        float safeDuration = Mathf.Max(0.3f, duration);

        Color brightTint = Color.Lerp(tint, Color.white, 0.3f);
        Color warmTint = Color.Lerp(tint, new Color(1f, 0.95f, 0.55f, 1f), 0.35f);

        ParticleSystem plusPs = CreateBaseSystem("VFX_HealPlus", position, ParticleKind.Plus, refRenderer, 2, false, safeDuration);
        var pm = plusPs.main;
        pm.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.15f);
        pm.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0f);
        pm.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.3f);
        pm.startColor = new ParticleSystem.MinMaxGradient(brightTint, warmTint);
        pm.maxParticles = 40;

        var pe = plusPs.emission;
        pe.rateOverTime = 7f;

        var pShape = plusPs.shape;
        pShape.enabled = true;
        pShape.shapeType = ParticleSystemShapeType.Circle;
        pShape.radius = safeRadius * 0.72f;
        pShape.radiusThickness = 1f;

        var pVel = plusPs.velocityOverLifetime;
        pVel.enabled = true;
        pVel.space = ParticleSystemSimulationSpace.World;
        pVel.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        pVel.y = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
        pVel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        ApplyFade(plusPs, 0.2f, 0.65f);
        ApplySizeCurve(plusPs, 0.75f, 1.05f);
        plusPs.Play();
        Object.Destroy(plusPs.gameObject, safeDuration + 1.4f);

        ParticleSystem sparkPs = CreateBaseSystem("VFX_HealSparkles", position, ParticleKind.Circle, refRenderer, 1, false, safeDuration);
        var sm = sparkPs.main;
        sm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
        sm.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0f);
        sm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        sm.startColor = new ParticleSystem.MinMaxGradient(Color.white, warmTint);
        sm.maxParticles = 60;

        var se = sparkPs.emission;
        se.rateOverTime = 12f;

        var sShape = sparkPs.shape;
        sShape.enabled = true;
        sShape.shapeType = ParticleSystemShapeType.Circle;
        sShape.radius = safeRadius * 0.78f;
        sShape.radiusThickness = 1f;

        var sVel = sparkPs.velocityOverLifetime;
        sVel.enabled = true;
        sVel.space = ParticleSystemSimulationSpace.World;
        sVel.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
        sVel.y = new ParticleSystem.MinMaxCurve(0.55f, 1.05f);
        sVel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        ApplyFade(sparkPs, 0.15f, 0.55f);
        ApplySizeCurve(sparkPs, 1f, 0.1f);
        sparkPs.Play();
        Object.Destroy(sparkPs.gameObject, safeDuration + 1.2f);
    }

    private static ParticleSystem CreateBaseSystem(
        string name,
        Vector3 position,
        ParticleKind kind,
        SpriteRenderer refRenderer,
        int sortingOrderOffset,
        bool loop,
        float duration)
    {
        GameObject obj = new GameObject(name);
        obj.transform.position = new Vector3(position.x, position.y, 0f);

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = loop;
        main.duration = Mathf.Max(0.05f, duration);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;

        var psr = ps.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = GetMaterial(kind, refRenderer);
        psr.renderMode = ParticleSystemRenderMode.Billboard;

        if (refRenderer != null)
        {
            psr.sortingLayerID = refRenderer.sortingLayerID;
            psr.sortingOrder = Mathf.Max(refRenderer.sortingOrder + 20, 4500) + sortingOrderOffset;
        }
        else
        {
            psr.sortingOrder = 4500 + sortingOrderOffset;
        }

        return ps;
    }

    private static void ApplyFade(ParticleSystem ps, float fadeInEnd, float fadeOutStart)
    {
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient grad = new Gradient();

        if (fadeInEnd > 0f)
        {
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, fadeInEnd),
                    new GradientAlphaKey(1f, fadeOutStart),
                    new GradientAlphaKey(0f, 1f)
                });
        }
        else
        {
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.85f, fadeOutStart),
                    new GradientAlphaKey(0f, 1f)
                });
        }

        col.color = new ParticleSystem.MinMaxGradient(grad);
    }

    private static void ApplySizeCurve(ParticleSystem ps, float startScale, float endScale)
    {
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, startScale),
            new Keyframe(1f, endScale));
        sol.size = new ParticleSystem.MinMaxCurve(1f, curve);
    }

    private static Material GetMaterial(ParticleKind kind, SpriteRenderer refRenderer)
    {
        int idx = (int)kind;
        if (cachedMaterials[idx] != null) return cachedMaterials[idx];

        Shader shader = refRenderer != null && refRenderer.sharedMaterial != null
            ? refRenderer.sharedMaterial.shader
            : Shader.Find("Sprites/Default");

        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");

        Material mat = new Material(shader)
        {
            name = $"SimpleVfx_{kind}",
            mainTexture = GetTexture(kind)
        };
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", Color.white);

        cachedMaterials[idx] = mat;
        return mat;
    }

    private static Texture2D GetTexture(ParticleKind kind)
    {
        int idx = (int)kind;
        if (cachedTextures[idx] != null) return cachedTextures[idx];

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float alpha = 0f;

                if (kind == ParticleKind.Circle)
                {
                    float d = Mathf.Sqrt(u * u + v * v);
                    float t = Mathf.Clamp01(1f - d);
                    alpha = t * t;
                }
                else if (kind == ParticleKind.Shard)
                {
                    float d = Mathf.Abs(u) * 1.15f + Mathf.Abs(v) * 0.85f;
                    alpha = Mathf.Clamp01((0.78f - d) * 12f);
                }
                else if (kind == ParticleKind.Plus)
                {
                    float hBar = Mathf.Max(Mathf.Abs(u) - 0.68f, Mathf.Abs(v) - 0.2f);
                    float vBar = Mathf.Max(Mathf.Abs(v) - 0.68f, Mathf.Abs(u) - 0.2f);
                    float dist = Mathf.Min(hBar, vBar);
                    alpha = Mathf.Clamp01(1f - dist * 10f);
                }

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        cachedTextures[idx] = tex;
        return tex;
    }
}