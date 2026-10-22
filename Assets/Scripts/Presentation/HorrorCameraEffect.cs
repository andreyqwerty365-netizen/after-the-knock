using System;
using UnityEngine;

namespace AfterTheKnock
{
    /// <summary>Built-in camera optics. Darkness is geometric and remains independent of the visual preference.</summary>
    [ExecuteAlways, RequireComponent(typeof(Camera)), DisallowMultipleComponent]
    public sealed class HorrorCameraEffect : MonoBehaviour
    {
        public bool ForceDarkness {get;set;}
        public float DarkVisibility {get;set;}=1.05f;
        public Light LocalVisibilityLamp {get;private set;}
        public float EffectiveDarkness {get;private set;}
        public int LastBlitCount {get;private set;}
        public int TemporaryBufferCount {get;private set;}
        public bool IsSupported=>material!=null&&material.shader.isSupported;
        public bool UsesDepthNormals=>eye!=null&&(eye.depthTextureMode&DepthTextureMode.DepthNormals)!=0;
        public float EffectsIntensity=>GamePreferences.Get("camera_effects",.30f);
        public bool NativeResolution=>!GamePreferences.Retro;
        public int PixelWidthAt1920 {get;set;}=608;
        public int PixelGridWidth {get;private set;}
        public float RetroAmount {get;private set;}
        Camera eye;Material material;CorridorWorld world;Light[] lamps;
        Func<float> roomExposure;
        readonly Vector4[] lightPositions=new Vector4[4];
        readonly Vector4[] lightProperties=new Vector4[4];
        readonly float[] lightScores=new float[4];

        public static HorrorCameraEffect Install(Camera camera,CorridorWorld corridor)
        {
            var effect=camera.GetComponent<HorrorCameraEffect>()??camera.gameObject.AddComponent<HorrorCameraEffect>();
            effect.world=corridor;effect.lamps=corridor==null?new Light[0]:corridor.GetComponentsInChildren<Light>(true);return effect;
        }
        public static HorrorCameraEffect InstallRoom(Camera camera,Func<float> exposure)
        {var effect=Install(camera,null);effect.roomExposure=exposure;return effect;}
        void OnEnable()
        {
            eye=GetComponent<Camera>();eye.depthTextureMode|=DepthTextureMode.Depth|DepthTextureMode.DepthNormals;
            // Multisampled color and non-multisampled depth can differ in vertical orientation on D3D.
            eye.allowMSAA=false;eye.allowHDR=true;
            var shader=Resources.Load<Shader>("Shaders/HorrorCamera");
            if(shader!=null)material=new Material(shader){name="Horror camera / optics",hideFlags=HideFlags.HideAndDontSave};
            if(LocalVisibilityLamp==null)
            {
                var near=new GameObject("Darkness proximity light");near.transform.SetParent(eye.transform,false);
                LocalVisibilityLamp=near.AddComponent<Light>();LocalVisibilityLamp.type=LightType.Point;
                LocalVisibilityLamp.color=new Color(.64f,.70f,.75f);LocalVisibilityLamp.renderMode=LightRenderMode.ForcePixel;
                LocalVisibilityLamp.shadows=LightShadows.Soft;LocalVisibilityLamp.shadowBias=.008f;LocalVisibilityLamp.shadowNormalBias=.025f;
                LocalVisibilityLamp.shadowResolution=UnityEngine.Rendering.LightShadowResolution.Low;
                LocalVisibilityLamp.enabled=false;
            }
        }
        void OnPreCull()
        {
            if(LocalVisibilityLamp==null)return;
            if(world!=null&&!InCellar){LocalVisibilityLamp.enabled=false;LocalVisibilityLamp.intensity=0;return;}
            // Real diffuse lighting is required: preserving a black camera pixel cannot reveal its texture.
            float darkness=Darkness();LocalVisibilityLamp.cullingMask=eye.cullingMask;
            LocalVisibilityLamp.transform.position=eye.transform.position+(InCellar?Vector3.down*.65f:Vector3.zero);
            LocalVisibilityLamp.range=Mathf.Clamp(DarkVisibility,.85f,3f)*1.4f;
            LocalVisibilityLamp.intensity=2.0f*darkness;LocalVisibilityLamp.enabled=darkness>.02f;
        }
        bool InCellar=>world!=null&&world.Basement!=null&&world.transform.InverseTransformPoint(eye.transform.position).y<-.15f;
        float Darkness()
        {
            if(ForceDarkness)return 1;
            if(roomExposure!=null)return 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.025f,.22f,roomExposure()));
            if(world==null)return 0;
            if(InCellar)return world.Basement.IsDark||world.Basement.Bulb==null||!world.Basement.Bulb.enabled||world.Basement.Bulb.intensity<.075f?1:0;
            if(world.Lighting!=null&&world.Lighting.DayBlend>.08f)return 0;
            float exposure=0;
            if(lamps!=null)foreach(var lamp in lamps)
            {
                if(lamp==LocalVisibilityLamp||!Useful(lamp)||lamp==world.Basement.Bulb)continue;
                float distance=Vector3.Distance(eye.transform.position,lamp.transform.position);
                float weight=Mathf.Clamp01(1-distance/Mathf.Max(.1f,lamp.range));
                if(lamp.type==LightType.Spot)
                {float cone=Vector3.Angle(lamp.transform.forward,eye.transform.position-lamp.transform.position);weight*=Mathf.Clamp01((lamp.spotAngle*.5f-cone)/Mathf.Max(3,lamp.spotAngle*.12f));}
                exposure+=lamp.intensity*weight*weight;
            }
            return 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.03f,.30f,exposure));
        }
        static bool Useful(Light light)=>light!=null&&light.enabled&&light.gameObject.activeInHierarchy&&light.intensity>.005f&&light.type!=LightType.Directional;
        void GatherLightPools()
        {
            Array.Clear(lightScores,0,4);Array.Clear(lightPositions,0,4);Array.Clear(lightProperties,0,4);
            if(ForceDarkness||lamps==null)return;
            foreach(var lamp in lamps)
            {
                if(lamp==LocalVisibilityLamp||!Useful(lamp)||(InCellar&&lamp!=world.Basement.Bulb&&!lamp.name.StartsWith("Candle / stair approach")))continue;
                // Pools preserve the visible patch cast by a working light while unlit distance stays black.
                float score=lamp.intensity/(1+Vector3.SqrMagnitude(lamp.transform.position-eye.transform.position));
                for(int slot=0;slot<4;slot++)if(score>lightScores[slot])
                {
                    for(int n=3;n>slot;n--){lightScores[n]=lightScores[n-1];lightPositions[n]=lightPositions[n-1];lightProperties[n]=lightProperties[n-1];}
                    lightScores[slot]=score;Vector3 p=lamp.transform.position;
                    lightPositions[slot]=new Vector4(p.x,p.y,p.z,lamp.range);
                    // Actual rendered luminance additionally gates these pools to avoid revealing occluded rooms.
                    lightProperties[slot]=new Vector4(Mathf.Clamp01(lamp.intensity*.50f),lamp.type==LightType.Spot?.6f:1,0,0);break;
                }
            }
        }
        void OnRenderImage(RenderTexture source,RenderTexture destination)
        {
            LastBlitCount=TemporaryBufferCount=0;if(!IsSupported){Graphics.Blit(source,destination);LastBlitCount=1;return;}
            EffectiveDarkness=Darkness();GatherLightPools();
            float strength=EffectsIntensity;
            // Optics never choose the render resolution. Retro is a separate, explicit preference.
            RetroAmount=GamePreferences.Retro?1:0;
            float ratio=Mathf.Clamp(PixelWidthAt1920/1920f,.30f,.55f);
            PixelGridWidth=Mathf.Min(source.width,Mathf.Max(160,Mathf.RoundToInt(source.width*Mathf.Lerp(1,ratio,RetroAmount))));
            int gridHeight=Mathf.Max(1,Mathf.RoundToInt(source.height*(float)PixelGridWidth/source.width));
            material.SetFloat("_Strength",strength);material.SetFloat("_Darkness",EffectiveDarkness);material.SetFloat("_RetroAmount",RetroAmount);
            material.SetFloat("_Grade",GamePreferences.Grade);material.SetFloat("_Grain",GamePreferences.Grain);
            material.SetFloat("_Vignette",GamePreferences.Vignette);material.SetFloat("_Blur",GamePreferences.Blur);
            material.SetFloat("_Distortion",GamePreferences.Distortion);
            material.SetVector("_PixelGrid",new Vector4(PixelGridWidth,gridHeight,1f/PixelGridWidth,1f/gridHeight));
            material.SetFloat("_DarkDistance",Mathf.Clamp(DarkVisibility,.85f,3f));
            material.SetFloat("_Clock",Time.realtimeSinceStartup);material.SetFloat("_FarClip",eye.farClipPlane);
            material.SetMatrix("_InverseProjection",eye.projectionMatrix.inverse);material.SetMatrix("_Projection",eye.projectionMatrix);
            material.SetMatrix("_LensCameraToWorld",eye.cameraToWorldMatrix);
            material.SetVectorArray("_LightPositions",lightPositions);material.SetVectorArray("_LightProperties",lightProperties);
            var format=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)?RenderTextureFormat.ARGBHalf:RenderTextureFormat.ARGB32;
            RenderTexture soft=null,scratch=null,bloom=null,retro=null;int w=Mathf.Max(1,source.width/4),h=Mathf.Max(1,source.height/4);
            try
            {
                if(GamePreferences.Blur>0||GamePreferences.Grade>0){scratch=RenderTexture.GetTemporary(w,h,0,format);scratch.filterMode=FilterMode.Bilinear;TemporaryBufferCount++;}
                if(GamePreferences.Blur>0)
                {
                    soft=RenderTexture.GetTemporary(w,h,0,format);soft.filterMode=FilterMode.Bilinear;TemporaryBufferCount++;
                    Graphics.Blit(source,soft);Graphics.Blit(soft,scratch,material,1);Graphics.Blit(scratch,soft,material,2);LastBlitCount+=3;
                }
                if(GamePreferences.Grade>0)
                {
                    bloom=RenderTexture.GetTemporary(w,h,0,format);bloom.filterMode=FilterMode.Bilinear;TemporaryBufferCount++;
                    Graphics.Blit(source,bloom,material,3);Graphics.Blit(bloom,scratch,material,1);Graphics.Blit(scratch,bloom,material,2);LastBlitCount+=3;
                }
                // The geometry shader is an identity pass; its constant result needs no RT.
                material.SetTexture("_GeometryTex",Texture2D.blackTexture);material.SetTexture("_SoftTex",soft!=null?(Texture)soft:source);material.SetTexture("_BloomTex",bloom!=null?(Texture)bloom:Texture2D.blackTexture);
                if(PixelGridWidth<source.width)
                {
                    // Compose every optical effect in the logical grid, then preserve each small cell.
                    // Overlay UI is drawn by Unity afterwards at the native screen resolution.
                    retro=RenderTexture.GetTemporary(PixelGridWidth,gridHeight,0,format);retro.filterMode=FilterMode.Point;TemporaryBufferCount++;
                    Graphics.Blit(source,retro,material,4);Graphics.Blit(retro,destination);LastBlitCount+=2;
                }
                else {Graphics.Blit(source,destination,material,4);LastBlitCount++;}
            }
            finally{if(soft!=null)RenderTexture.ReleaseTemporary(soft);if(scratch!=null)RenderTexture.ReleaseTemporary(scratch);if(bloom!=null)RenderTexture.ReleaseTemporary(bloom);if(retro!=null)RenderTexture.ReleaseTemporary(retro);}
        }
        void OnDisable(){if(LocalVisibilityLamp!=null)LocalVisibilityLamp.enabled=false;if(material!=null){if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);material=null;}}
        void OnDestroy(){if(LocalVisibilityLamp!=null){if(Application.isPlaying)Destroy(LocalVisibilityLamp.gameObject);else DestroyImmediate(LocalVisibilityLamp.gameObject);}}
    }
}

