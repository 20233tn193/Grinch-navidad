using UnityEngine;

// Efectos visuales pequeños creados al vuelo (nubecitas de partículas).
public static class FX
{
    // Lo asigna GameManager o MainMenu desde un material guardado en el proyecto,
    // para que el shader se incluya en el build.
    public static Material ParticleMaterial;

    public static void Poof(Vector3 position, Color color, int count = 25)
    {
        if (ParticleMaterial == null) return;

        var go = new GameObject("FX_Poof");
        go.transform.position = position;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
        main.gravityModifier = 0.4f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.3f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = ParticleMaterial;

        ps.Play();
        ps.Emit(count);
        Object.Destroy(go, 2.5f);
    }
}
