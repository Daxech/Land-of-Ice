using UnityEngine;

public class NorthWeather : MonoBehaviour
{
    public static float SnowDepth(Vector3 p) =>
        p.z - 25f - 4.2f*Mathf.Sin(p.x*.17f) - 5f*(Mathf.PerlinNoise(p.x*.16f+20,p.z*.16f+13)-.5f);

    public Material snow;
    ParticleSystem flakes;
    ValleyCamera map;
    Light sun;
    Color warmLight, ambient;
    void Start()
    {
        map = Camera.main.GetComponent<ValleyCamera>();
        sun = RenderSettings.sun;
        warmLight = sun.color;
        ambient = RenderSettings.ambientLight;
        flakes = new GameObject("North wind").AddComponent<ParticleSystem>();
        flakes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = flakes.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSize = new ParticleSystem.MinMaxCurve(.025f,.077f);
        main.startSpeed = 0;
        main.startLifetime = 2.45f;
        main.maxParticles = 1800;
        var shape = flakes.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(34,2,31);
        var wind = flakes.velocityOverLifetime;
        wind.enabled = true;
        wind.space = ParticleSystemSimulationSpace.World;
        wind.x = new ParticleSystem.MinMaxCurve(-5,-3);
        wind.y = new ParticleSystem.MinMaxCurve(-6,-4);
        wind.z = new ParticleSystem.MinMaxCurve(-2,0);
        flakes.GetComponent<ParticleSystemRenderer>().sharedMaterial = snow;
        flakes.Play();
    }
    void LateUpdate()
    {
        var p = map ? map.Focus : transform.position;
        float cold = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-3,10,SnowDepth(p)));
        flakes.transform.position = p + new Vector3(5,10,1);
        var emission = flakes.emission;
        emission.rateOverTime = 560*cold;
        sun.color = Color.Lerp(warmLight,new Color(.63f,.76f,.94f),cold);
        RenderSettings.ambientLight = Color.Lerp(ambient,new Color(.41f,.51f,.68f),cold);
    }
    void OnDestroy()
    {
        if (flakes) Destroy(flakes.gameObject);
    }
}

