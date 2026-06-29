using UnityEngine;

public class MachineGlowEffect : MonoBehaviour
{
    [Header("发光颜色设置")]
    public Color glowColor = new Color(1f, 0.8f, 0.2f, 1f);
    [Range(0f, 2f)]
    public float glowIntensity = 0.6f;
    public float glowPulseSpeed = 8f;

    [Header("粒子系统设置")]
    public float particleLifetime = 0.6f;
    public float particleSpeed = 4f;
    [Range(10, 80)]
    public int particleEmissionRate = 45;
    public float particleSize = 0.6f;

    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private ParticleSystem particleSystem;

    public Material glowMaterial;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
    }

    private void CreateParticleSystem()
    {
        GameObject particleObj = new GameObject("GlowParticle");
        particleObj.transform.SetParent(transform);
        particleObj.transform.localPosition = Vector3.zero;
        particleObj.transform.localScale = Vector3.one;
        particleObj.transform.rotation = Quaternion.identity * Quaternion.Euler(0, 0, 90);

        particleSystem = particleObj.AddComponent<ParticleSystem>();
        particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = particleSystem.main;
        main.playOnAwake = false;
        main.duration = 2f;
        main.loop = false;
        main.startLifetime = particleLifetime;
        main.startSpeed = particleSpeed;
        main.startSize = particleSize;
        main.startColor = glowColor;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 100;

        var emission = particleSystem.emission;
        emission.rateOverTime = particleEmissionRate;

        var shape = particleSystem.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.radius = 0.9f;
        shape.arc = 360f;
        shape.angle = 6.31f;
        shape.radiusThickness = 0.05f;
        shape.scale = new Vector3(1.54f, 1f, 1f);


        var colorOverLifetime = particleSystem.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLifetime.color = gradient;

        var sizeOverLifetime = particleSystem.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var renderer = particleObj.GetComponent<ParticleSystemRenderer>();
        renderer.material = glowMaterial;
        renderer.material.color = glowColor;
        renderer.sortingOrder = 2;
    }

    public void PlayGlow()
    {
        if (particleSystem == null)
            CreateParticleSystem();
        if (particleSystem != null)
            particleSystem.Play();
    }

    public void StopGlow()
    {
        if (particleSystem != null)
            particleSystem.Stop();
    }

    public void SetGlow(float intensity)
    {
        if (spriteRenderer != null)
        {
            float clampedIntensity = Mathf.Clamp01(intensity);
            spriteRenderer.color = Color.Lerp(originalColor, glowColor, clampedIntensity * glowIntensity);
        }
    }

    public void ResetGlow()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;
    }

    private void OnDestroy()
    {
        if (particleSystem != null)
            Destroy(particleSystem.gameObject);
    }
}
