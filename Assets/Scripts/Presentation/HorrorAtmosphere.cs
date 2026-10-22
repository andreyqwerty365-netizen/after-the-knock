using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    /// <summary>Short audiovisual beats in the actual corridor. Reading pauses the encounter director.</summary>
    public sealed class HorrorAtmosphere : MonoBehaviour
    {
        CorridorWorld world;AmbientAudio ambientAudio;Image edge;GameObject figure;Material shadowMaterial;Sprite edgeSprite;Texture2D edgeTexture;
        bool live,canMove;string anomaly="",cue="whisper";float pressure,exposure,nextBeat=90,beatStarted=-100,shadowUntil;int serial,heardSerial;Coroutine cueRoutine;Vector3 previousWalkPosition;
        public int CueCount { get; private set; }
        public bool ApparitionVisible=>figure!=null&&figure.activeSelf;
        public float VisualPulse=>Mathf.Clamp01(1-(TesterPresentationPause.Time(this)-beatStarted)/2.7f);
        public static HorrorAtmosphere Install(GameObject owner,CorridorWorld world,AmbientAudio ambientAudio,Transform canvas)
        {
            var h=owner.AddComponent<HorrorAtmosphere>();h.world=world;h.ambientAudio=ambientAudio;
            var go=new GameObject("House / peripheral darkness",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(canvas,false);
            h.edge=go.GetComponent<Image>();var r=h.edge.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;h.edge.raycastTarget=false;
            h.edgeTexture=new Texture2D(128,128,TextureFormat.RGBA32,false);var pixels=new Color[128*128];
            for(int y=0;y<128;y++)for(int x=0;x<128;x++){float u=(x-63.5f)/63.5f,v=(y-63.5f)/63.5f;pixels[y*128+x]=new Color(.008f,.013f,.016f,Mathf.Clamp01((u*u+v*v-.35f)*.75f));}
            h.edgeTexture.SetPixels(pixels);h.edgeTexture.Apply();h.edgeSprite=Sprite.Create(h.edgeTexture,new Rect(0,0,128,128),Vector2.one*.5f);h.edge.sprite=h.edgeSprite;h.edge.color=new Color(1,1,1,0);
            h.BuildFigure();return h;
        }
        void BuildFigure()
        {
            figure=new GameObject("House / unclaimed silhouette");figure.transform.SetParent(world.transform,false);
            var baseMaterial=Resources.Load<Material>("Materials/ShelterStandard");shadowMaterial=baseMaterial!=null?new Material(baseMaterial):new Material(Shader.Find("Standard"));shadowMaterial.color=new Color(.008f,.011f,.012f);shadowMaterial.SetFloat("_Glossiness",0);
            var reference=Resources.Load<GameObject>("Environment/Characters/lev");
            if(reference!=null){var model=Instantiate(reference,figure.transform);model.name="Borrowed coat / test silhouette";foreach(var renderer in model.GetComponentsInChildren<Renderer>()){var slots=renderer.sharedMaterials;for(int i=0;i<slots.Length;i++)slots[i]=shadowMaterial;renderer.sharedMaterials=slots;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}foreach(var collider in model.GetComponentsInChildren<Collider>())Release(collider);}
            figure.SetActive(false);
        }
        void Part(string name,PrimitiveType shape,Vector3 position,Vector3 scale)
        {var go=GameObject.CreatePrimitive(shape);go.name=name;go.transform.SetParent(figure.transform,false);go.transform.localPosition=position;go.transform.localScale=scale;var collider=go.GetComponent<Collider>();Release(collider);var renderer=go.GetComponent<Renderer>();renderer.sharedMaterial=shadowMaterial;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
        public void SetState(bool enabled,bool movement,string active,float tension,int cueSerial,string cueKind)
        {
            if(!live&&enabled){exposure=0;nextBeat=90;heardSerial=0;previousWalkPosition=world.Controller.transform.position;}
            live=enabled;canMove=movement;anomaly=active;pressure=Mathf.Clamp01(tension);serial=cueSerial;cue=cueKind;
            if(!live||!canMove){if(figure!=null)figure.SetActive(false);if(edge!=null)edge.color=new Color(1,1,1,0);world.Lighting.SetThreatPulse(0);}
        }
        public void PlayCue(string kind,bool apparition=true,int climaxChapter=0)
        {
            if(!live||ambientAudio==null)return;
            if(cueRoutine!=null)StopCoroutine(cueRoutine);cueRoutine=StartCoroutine(TesterPresentationPause.Run(this,Cue(kind,apparition,climaxChapter)));
        }
        IEnumerator Cue(string kind,bool apparition,int climaxChapter)
        {
            CueCount++;ambientAudio.DuckFor(.9f);yield return new WaitForSecondsRealtime(.32f);
            var eye=world.Eye.transform;string point=kind=="knock"||kind=="breath"?"door":kind=="radio"?"radio":kind=="glass"?"mirror":"";
            Vector3 at=eye.position-eye.forward*1.7f+eye.right*.7f;
            if(point!=""&&world.Points.TryGetValue(point,out var target)&&Vector3.Distance(target.transform.position,eye.position)<9f)at=target.transform.position;
            if(climaxChapter>0)ambientAudio.PlayHorrorPeak(climaxChapter,at,.82f);
            else if((kind!="glass"&&kind!="knock")||!ambientAudio.PlayHouseDisturbance(kind,at,.55f))ambientAudio.PlayHorrorCue(kind,at,.82f);
            beatStarted=TesterPresentationPause.Time(this);
            // Only moving encounters get an additional house sound; reading stays quiet.
            if(climaxChapter==0&&canMove&&pressure>=.35f&&kind!="glass"&&kind!="knock"){
                string disturbance=anomaly=="reflection"?"glass":kind=="footsteps"?"impact":kind=="creak"||kind=="breath"?"window":kind=="whisper"?"scratch":"";
                if(disturbance.Length>0)ambientAudio.PlayHouseDisturbance(disturbance,at+eye.right*2,.27f);
            }
            if(apparition&&canMove&&(anomaly=="reflection"||kind=="footsteps"||kind=="whisper"))
            {
                Vector3 direction=Vector3.ProjectOnPlane(eye.forward,Vector3.up).normalized;Vector3 local=world.transform.InverseTransformPoint(eye.position+direction*4.4f+eye.right*.55f);
                local.x=Mathf.Clamp(local.x,-.95f,.95f);local.z=Mathf.Clamp(local.z,-9.4f,1.6f);local.y=.035f;
                if(Vector3.Distance(world.transform.TransformPoint(local),eye.position)>2f){figure.transform.localPosition=local;figure.transform.rotation=Quaternion.LookRotation(-direction,Vector3.up);figure.SetActive(true);shadowUntil=TesterPresentationPause.Time(this)+1.7f;}
            }
            cueRoutine=null;
        }
        void Update()
        {
            Vector3 position=world.Controller.transform.position;float travel=Vector3.ProjectOnPlane(position-previousWalkPosition,Vector3.up).magnitude;previousWalkPosition=position;
            if(!live||!canMove)return;
            if(travel>.0005f&&travel<.5f){exposure+=Time.unscaledDeltaTime;ambientAudio.AdvanceWalkingAudio(Time.unscaledDeltaTime,world.Eye.transform.position-world.Eye.transform.forward*5);}
            if(anomaly!=""&&serial!=heardSerial&&exposure>=nextBeat){heardSerial=serial;PlayCue(cue);nextBeat=exposure+90;}
            float pulse=VisualPulse*GamePreferences.Get("image_flashes",.45f);edge.color=new Color(1,1,1,(.08f+pressure*.16f)*GamePreferences.Vignette+pulse*.36f);world.Lighting.SetThreatPulse(pulse*.64f);
            if(figure.activeSelf&&TesterPresentationPause.Time(this)>shadowUntil)figure.SetActive(false);
        }
        static void Release(Object value){if(value==null)return;if(Application.isPlaying)Destroy(value);else DestroyImmediate(value);}
        void OnDestroy(){if(edge!=null)Release(edge.gameObject);Release(figure);Release(shadowMaterial);Release(edgeSprite);Release(edgeTexture);}
    }
}
