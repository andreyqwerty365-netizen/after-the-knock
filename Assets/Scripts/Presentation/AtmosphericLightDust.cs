using UnityEngine;
using UnityEngine.Rendering;
namespace AfterTheKnock
{
    /// <summary>A small local dust volume tied to an existing light; this never creates illumination.</summary>
    public sealed class AtmosphericLightDust : MonoBehaviour
    {
        public Light Source {get;private set;}
        public ParticleSystem Particles {get;private set;}
        public int ActiveRayCount=>ray!=null&&ray.enabled?1:0;
        Material dustMaterial,rayMaterial;Mesh rayMesh;MeshRenderer ray;bool powered=true;
        float rate;bool emitting;
        public static AtmosphericLightDust Install(Light source,Vector3 volume,bool haze=true)
        {
            var root=new GameObject("Illuminated dust / "+source.name);root.transform.SetParent(source.transform,false);root.layer=source.gameObject.layer;
            if(source.type!=LightType.Spot)root.transform.localRotation=Quaternion.Euler(90,0,0);
            var effect=root.AddComponent<AtmosphericLightDust>();effect.Source=source;effect.Configure(volume,haze);return effect;
        }
        void Configure(Vector3 volume,bool haze)
        {
            var shader=Resources.Load<Shader>("Shaders/AtmosphericDust");if(shader==null)throw new System.InvalidOperationException("AtmosphericDust shader is missing.");
            dustMaterial=new Material(shader){name="Soft illuminated dust"};
            var child=new GameObject("Physical floating dust");child.transform.SetParent(transform,false);child.layer=gameObject.layer;Particles=child.AddComponent<ParticleSystem>();
            Particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=Particles.main;main.loop=true;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.maxParticles=96;main.startLifetime=new ParticleSystem.MinMaxCurve(12,24);main.startSpeed=new ParticleSystem.MinMaxCurve(.005f,.025f);main.startSize=new ParticleSystem.MinMaxCurve(.017f,.036f);main.startColor=new Color(1,1,1,.5f);main.useUnscaledTime=true;
            rate=SystemInfo.graphicsMemorySize>0&&SystemInfo.graphicsMemorySize<2000?2f:3.5f;
            var emission=Particles.emission;emission.rateOverTime=rate;
            var shape=Particles.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=volume;shape.position=Vector3.forward*Mathf.Min(1.3f,volume.z*.4f);
            var velocity=Particles.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.Local;velocity.x=new ParticleSystem.MinMaxCurve(-.013f,.013f);velocity.y=new ParticleSystem.MinMaxCurve(-.007f,.007f);velocity.z=new ParticleSystem.MinMaxCurve(-.005f,.009f);
            var fade=Particles.colorOverLifetime;fade.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.18f),new GradientAlphaKey(.85f,.75f),new GradientAlphaKey(0,1)});fade.color=gradient;
            var renderer=Particles.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=dustMaterial;renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.maxParticleSize=.014f;
            if(haze)
            {
                rayMaterial=new Material(Resources.Load<Shader>("Shaders/DustBeam")){name="Local soft lamp haze"};rayMaterial.SetFloat("_Strength",0);
                var go=new GameObject("Soft light haze");go.transform.SetParent(transform,false);go.layer=gameObject.layer;
                float length=Mathf.Min(2.3f,volume.z),width=Mathf.Min(.65f,volume.x*.4f);rayMesh=new Mesh(){name="Bounded local haze"};
                rayMesh.vertices=new[]{new Vector3(-.055f,0,.08f),new Vector3(.055f,0,.08f),new Vector3(width,0,length),new Vector3(-width,0,length)};rayMesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};rayMesh.triangles=new[]{0,1,2,0,2,3};rayMesh.RecalculateBounds();rayMesh.RecalculateNormals();go.AddComponent<MeshFilter>().sharedMesh=rayMesh;
                ray=go.AddComponent<MeshRenderer>();ray.sharedMaterial=rayMaterial;ray.shadowCastingMode=ShadowCastingMode.Off;ray.receiveShadows=false;ray.enabled=false;
            }
            Refresh();
        }
        public void SetPower(bool on){powered=on;Refresh();}
        public void Refresh()
        {
            bool visible=powered&&Source!=null&&Source.enabled&&Source.gameObject.activeInHierarchy&&Source.intensity>.025f;
            if(!visible)
            {
                if(Particles!=null){Particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);emitting=false;}
                if(ray!=null)ray.enabled=false;return;
            }
            float strength=Mathf.Clamp(Source.intensity,.05f,1.8f);dustMaterial.SetColor("_LightTint",new Color(Source.color.r,Source.color.g,Source.color.b,Mathf.Lerp(.16f,.54f,strength/1.8f)));
            if(!emitting){Particles.Simulate(8,true,true,false);if(Application.isPlaying)Particles.Play(true);emitting=true;}
            if(ray!=null){ray.enabled=true;rayMaterial.SetColor("_Tint",new Color(Source.color.r,Source.color.g,Source.color.b,.026f));rayMaterial.SetFloat("_Strength",strength*.36f);}
        }
        void LateUpdate(){Refresh();}
        void OnDestroy(){RoomStage.Dispose(dustMaterial);if(rayMaterial!=null)RoomStage.Dispose(rayMaterial);if(rayMesh!=null)RoomStage.Dispose(rayMesh);}
    }
}
