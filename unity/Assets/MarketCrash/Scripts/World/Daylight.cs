using System;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>Time of day. Blends the sun, sky, ambient light and haze to the mood of each stage.</summary>
    public class Daylight : MonoBehaviour
    {
        [Serializable]
        public struct Mood
        {
            public Vector2 sunAngles;
            public Color sun;
            public float sunIntensity;
            public Color sky;
            public Color horizon;
            public Color ground;
            public float exposure;
        }

        private static readonly int Exposure = Shader.PropertyToID("_Exposure");
        private static readonly int SkyTint = Shader.PropertyToID("_SkyTint");

        [SerializeField] private Light sunLight;
        [SerializeField] private float blendSeconds = 2f;
        [SerializeField] private Mood morning;
        [SerializeField] private Mood noon;
        [SerializeField] private Mood sunset;
        [SerializeField] private Mood night;

        private Mood current;
        private Mood target;
        private Material skybox;

        public Mood Morning => morning;
        public Mood Noon => noon;
        public Mood Sunset => sunset;
        public Mood Night => night;

        public void Configure(Light sun, Mood morningMood, Mood noonMood, Mood sunsetMood, Mood nightMood)
        {
            sunLight = sun;
            morning = morningMood;
            noon = noonMood;
            sunset = sunsetMood;
            night = nightMood;
        }

        public void Set(Mood mood) => target = mood;

        private void Awake()
        {
            skybox = new Material(RenderSettings.skybox);
            RenderSettings.skybox = skybox;
            current = target = morning;
        }

        private void OnDestroy() => Destroy(skybox);

        private void Update()
        {
            var t = 1f - Mathf.Exp(-Time.deltaTime * 3f / blendSeconds);
            current.sunAngles = Vector2.Lerp(current.sunAngles, target.sunAngles, t);
            current.sun = Color.Lerp(current.sun, target.sun, t);
            current.sunIntensity = Mathf.Lerp(current.sunIntensity, target.sunIntensity, t);
            current.sky = Color.Lerp(current.sky, target.sky, t);
            current.horizon = Color.Lerp(current.horizon, target.horizon, t);
            current.ground = Color.Lerp(current.ground, target.ground, t);
            current.exposure = Mathf.Lerp(current.exposure, target.exposure, t);
            Apply();
        }

        private void Apply()
        {
            sunLight.transform.rotation = Quaternion.Euler(current.sunAngles.x, current.sunAngles.y, 0f);
            sunLight.color = current.sun;
            sunLight.intensity = current.sunIntensity;
            RenderSettings.ambientSkyColor = current.sky;
            RenderSettings.ambientEquatorColor = current.horizon;
            RenderSettings.ambientGroundColor = current.ground;
            RenderSettings.fogColor = current.horizon;
            skybox.SetFloat(Exposure, current.exposure);
            skybox.SetColor(SkyTint, current.sky);
        }
    }
}
