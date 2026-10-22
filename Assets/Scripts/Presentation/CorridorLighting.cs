using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace AfterTheKnock
{
    /// <summary>Visible candles and real window apertures own every light pool.</summary>
    public sealed class CorridorLighting : MonoBehaviour
    {
        public bool IsNight {get;private set;}
        public bool Moonlit {get;private set;}
        public bool Raining {get;private set;}
        int day=1;
        public void SetDay(int value){day=value;}
        public float DayBlend {get;private set;}
        public float SunIntensity=>sun!=null&&sun.enabled?sun.intensity:0;
        public float MoonIntensity=>moon!=null&&moon.enabled?moon.intensity:0;
        public float SecondWindowNightIntensity=>secondMoon!=null&&secondMoon.enabled?secondMoon.intensity:0;
        public float SecondWindowDayIntensity=>secondSun!=null&&secondSun.enabled?secondSun.intensity:0;
        public float EntranceNavigationIntensity=>0;
        public float DayBounceIntensity=>0;
        public float ShaftStrength {get;private set;}
        public int ActiveBeamCount=>ShaftStrength>.001f?shafts.Count:0;
        public int ActiveSunBeamCount=>DayBlend>.001f?ActiveBeamCount:0;
        readonly List<Light> candles=new List<Light>();
        readonly Dictionary<Light,float> candleLevels=new Dictionary<Light,float>();
        readonly Dictionary<Light,float> candleRanges=new Dictionary<Light,float>();
        readonly List<Light> chandeliers=new List<Light>();
        readonly List<GeneratorFixtureGlow> chandelierGlows=new List<GeneratorFixtureGlow>();
        readonly List<Material> flameMaterials=new List<Material>();
        readonly List<Color> flameColors=new List<Color>();
        readonly List<MeshRenderer> shafts=new List<MeshRenderer>();
        readonly List<Mesh> meshes=new List<Mesh>();
        Light sun,moon,secondSun,secondMoon;Material shaftMaterial;Texture2D cookie;
        CorridorWorld corridor;
        float tension,threatPulse,generator,powerFade;
        public float GeneratorLightLevel=>powerFade;
        Color previousAmbient,previousFog;float previousReflection,previousFogDensity,previousAmbientIntensity;
        bool previousFogEnabled;AmbientMode previousAmbientMode;FogMode previousFogMode;
        public static CorridorLighting Install(CorridorWorld world)
        {
            var component=world.GetComponent<CorridorLighting>();if(component!=null)return component;
            component=world.gameObject.AddComponent<CorridorLighting>();component.Configure(world);return component;
        }
        void Configure(CorridorWorld world)
        {
            corridor=world;
            previousAmbient=RenderSettings.ambientLight;previousAmbientMode=RenderSettings.ambientMode;previousAmbientIntensity=RenderSettings.ambientIntensity;
            previousReflection=RenderSettings.reflectionIntensity;previousFog=RenderSettings.fogColor;previousFogEnabled=RenderSettings.fog;
            previousFogMode=RenderSettings.fogMode;previousFogDensity=RenderSettings.fogDensity;
            foreach(var light in world.GetComponentsInChildren<Light>())
            {
                if(light.name.StartsWith("Candle pool")||light==world.MainLamp)RegisterReserveCandle(light);
                else if(light.name.StartsWith("Generator chandelier pool")){chandeliers.Add(light);light.intensity=0;light.enabled=false;}
                else{light.intensity=0;light.enabled=false;}
            }
            chandelierGlows.AddRange(world.GetComponentsInChildren<GeneratorFixtureGlow>());
            var materialSet=new Dictionary<Material,Material>();
            foreach(var renderer in world.GetComponentsInChildren<Renderer>())
            {
                var slots=renderer.sharedMaterials;
                for(int index=0;index<slots.Length;index++)
                {
                    var material=slots[index];if(material==null||!material.name.Contains("Flame"))continue;
                    if(!materialSet.TryGetValue(material,out var instance)){instance=new Material(material);materialSet[material]=instance;flameMaterials.Add(instance);flameColors.Add(instance.GetColor("_EmissionColor"));}
                    slots[index]=instance;
                }
                renderer.sharedMaterials=slots;
            }
            Vector3 window=world.Points["window"].transform.position,inward=world.transform.right;
            Vector3 direction=(inward-Vector3.up*.28f-world.transform.forward*.27f).normalized;
            // Sources sit outside the wall; wooden mullions cast real cross shadows.
            Vector3 origin=window-inward*2.80f+Vector3.up*.74f+world.transform.forward*.72f;
            sun=WindowSpot("Window / late sun",origin,direction,new Color(1,.92f,.72f),44);
            moon=WindowSpot("Window / moon",origin,direction,new Color(.43f,.52f,.72f),44);
            if(world.Points.TryGetValue("neighbor",out var neighbor))
            {
                var secondInward=world.transform.right;
                var secondDirection=(secondInward-Vector3.up*.36f-world.transform.forward*.12f).normalized;
                var secondOrigin=neighbor.transform.position-secondInward*2.0f+Vector3.up*.72f+world.transform.forward*.24f;
                secondSun=WindowSpot("Window / neighbor sun",secondOrigin,secondDirection,new Color(1,.92f,.72f),34);
                secondMoon=WindowSpot("Window / neighbor moon",secondOrigin,secondDirection,new Color(.43f,.52f,.72f),34);
            }
            shaftMaterial=new Material(Resources.Load<Shader>("Shaders/DustBeam")){name="Subtle window dust shafts"};
            for(int pane=0;pane<4;pane++)
            {
                Vector3 start=window+inward*.08f+Vector3.up*(pane<2?-.35f:.35f)+world.transform.forward*(pane%2==0?-.34f:.34f);
                CreateShaft(start,direction,3.0f,0);CreateShaft(start,direction,3.0f,90);
            }
            AtmosphericLightDust.Install(sun,new Vector3(1.5f,1.25f,2.0f),false);
            AtmosphericLightDust.Install(moon,new Vector3(1.5f,1.25f,2.0f),false);
            SetTime(720,"clear");
        }
        public void SetTime(int minute,string weatherId)
        {
            float time=((minute%1440)+1440)%1440;
            DayBlend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(360,480,time))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1020,1140,time)));
            IsNight=DayBlend<.001f;float transmission=weatherId=="acid_rain"?.30f:weatherId=="clearing"?.7f:1;
            Raining=weatherId=="acid_rain";Moonlit=WindowDayCycle.MoonVisible(day,weatherId);corridor.SetWindowDaylight(DayBlend);
            float brightness=Mathf.Lerp(.72f,1.22f,PlayerPrefs.GetFloat("image_brightness",.5f));
            sun.intensity=5.2f*DayBlend*transmission*brightness;sun.enabled=sun.intensity>.001f;
            if(secondSun!=null){secondSun.intensity=3.6f*DayBlend*transmission*brightness;secondSun.enabled=secondSun.intensity>.001f;}
            moon.intensity=Moonlit?.07f*(1-DayBlend)*transmission*brightness:0;moon.enabled=moon.intensity>.001f;
            if(secondMoon!=null){secondMoon.intensity=Moonlit?.025f*(1-DayBlend)*transmission:0;secondMoon.enabled=secondMoon.intensity>.001f;}
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=Color.black;RenderSettings.ambientIntensity=0;RenderSettings.reflectionIntensity=0;
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogColor=new Color(.003f,.002f,.001f);RenderSettings.fogDensity=.008f;
            ShaftStrength=Mathf.Lerp(Moonlit?.015f:0,.22f,DayBlend)*transmission;
            shaftMaterial.SetColor("_Tint",Color.Lerp(new Color(.39f,.48f,.69f,.027f),new Color(1,.76f,.44f,.032f),DayBlend));shaftMaterial.SetFloat("_Strength",ShaftStrength);
            foreach(var shaft in shafts)shaft.enabled=ShaftStrength>.001f;
            UpdateCandles();
        }
        public void SetAtmosphere(float generator,float eventTension)
        {
            this.generator=Mathf.Clamp01(generator);tension=Mathf.Clamp01(eventTension);
            if(!Application.isPlaying)powerFade=this.generator;
            UpdateCandles();UpdateGeneratorLights();
        }
        public void SetThreatPulse(float value){threatPulse=Mathf.Clamp01(value);UpdateCandles();}
        public void RegisterReserveCandle(Light light)
        {
            if(light==null||candles.Contains(light))return;
            candles.Add(light);candleLevels[light]=light.intensity;candleRanges[light]=light.range;
            UpdateCandles();
        }
        void UpdateCandles()
        {
            // Wax candles burn independently of the electrical generator; threats only disturb their flame.
            float now=TesterPresentationPause.Time(this),level=1-.28f*threatPulse-.08f*tension;
            for(int i=0;i<candles.Count;i++)
            {
                float flicker=.96f+.04f*Mathf.PerlinNoise(now*2.6f+i*11.7f,4.2f);
                candles[i].intensity=candleLevels[candles[i]]*level*flicker;candles[i].enabled=level>.015f;
                candles[i].range=candleRanges[candles[i]];candles[i].color=new Color(1,.79f,.46f);
            }
            for(int i=0;i<flameMaterials.Count;i++)flameMaterials[i].SetColor("_EmissionColor",flameColors[i]*level);
        }
        void UpdateGeneratorLights()
        {
            float electrical=powerFade*(.985f+.015f*Mathf.Sin(TesterPresentationPause.Time(this)*3.7f));
            foreach(var light in chandeliers){light.intensity=2.55f*electrical;light.enabled=electrical>.001f;light.range=5.7f;}
            foreach(var glow in chandelierGlows)glow.SetPower(electrical);
        }
        void LateUpdate()
        {
            powerFade=Application.isPlaying?Mathf.MoveTowards(powerFade,generator,Time.unscaledDeltaTime*1.7f):generator;
            UpdateCandles();UpdateGeneratorLights();
        }
        Light WindowSpot(string name,Vector3 position,Vector3 direction,Color color,float angle)
        {
            var go=new GameObject(name);go.transform.SetParent(transform,true);go.transform.position=position;go.transform.rotation=Quaternion.LookRotation(direction,Vector3.up);
            var light=go.AddComponent<Light>();light.type=LightType.Spot;light.range=11f;light.spotAngle=angle;light.innerSpotAngle=angle*.83f;light.color=color;
            light.renderMode=LightRenderMode.ForcePixel;light.shadows=LightShadows.Soft;light.shadowResolution=LightShadowResolution.VeryHigh;light.shadowStrength=1;
            light.shadowBias=.004f;light.shadowNormalBias=.012f;return light;
        }
        void CreateShaft(Vector3 start,Vector3 direction,float length,float rotation)
        {
            var go=new GameObject("Window pane dust shaft");go.transform.SetParent(transform,true);go.transform.position=start;go.transform.rotation=Quaternion.LookRotation(direction,Vector3.up)*Quaternion.Euler(0,0,rotation);
            var mesh=new Mesh{name="Soft pane shaft"};mesh.vertices=new[]{new Vector3(-.18f,0,0),new Vector3(.18f,0,0),new Vector3(.30f,0,length),new Vector3(-.30f,0,length)};
            mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateNormals();mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=shaftMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;shafts.Add(renderer);meshes.Add(mesh);
        }
        static Texture2D WindowCookie()
        {
            const int size=128;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false,true){name="Four-pane window transmission",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float u=(x+.5f)/size,v=(y+.5f)/size;float edge=Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(Mathf.Min(u-.07f,.93f-u),Mathf.Min(v-.07f,.93f-v))/.04f));
                float cross=Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Abs(u-.5f)-.012f)/.012f))*Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Abs(v-.5f)-.012f)/.012f));float value=edge*cross;pixels[y*size+x]=new Color(value,value,value,value);
            }
            texture.SetPixels(pixels);texture.Apply(false,true);return texture;
        }
        void OnDestroy()
        {
            RenderSettings.ambientMode=previousAmbientMode;RenderSettings.ambientLight=previousAmbient;RenderSettings.ambientIntensity=previousAmbientIntensity;RenderSettings.reflectionIntensity=previousReflection;RenderSettings.fog=previousFogEnabled;RenderSettings.fogMode=previousFogMode;RenderSettings.fogColor=previousFog;RenderSettings.fogDensity=previousFogDensity;
            foreach(var mesh in meshes)Release(mesh);foreach(var material in flameMaterials)Release(material);Release(shaftMaterial);Release(cookie);
        }
        static void Release(Object value){if(value==null)return;if(Application.isPlaying)Destroy(value);else DestroyImmediate(value);}
    }
}
