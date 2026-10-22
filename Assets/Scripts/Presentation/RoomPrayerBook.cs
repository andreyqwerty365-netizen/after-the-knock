using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed partial class RoomStage
    {
        RoomPrayerBook prayerBook;
        public RoomPrayerBook PrayerBook=>prayerBook;
        public void ConfigureManualCycle(Action read,Action lights)
        {
            if(RoomId!="bedroom"||prayerBook!=null)return;
            var bed=ObjectTarget("Кровать");if(bed==null)return;
            var mattress=bed.GetComponent<Renderer>().bounds;
            float surface=mattress.max.y;foreach(var bedding in bed.Parts){var renderer=bedding.GetComponent<Renderer>();if(renderer!=null&&(renderer.name.StartsWith("Rumpled blanket",StringComparison.Ordinal)||renderer.name.StartsWith("Linen pillow",StringComparison.Ordinal)))surface=Mathf.Max(surface,renderer.bounds.max.y);}
            var root=new GameObject("Player prayer book on existing bed");root.transform.SetParent(transform,false);
            root.transform.position=new Vector3(mattress.center.x-.095f,surface+.023f,mattress.min.z+.22f);
            prayerBook=root.AddComponent<RoomPrayerBook>();prayerBook.Configure(this,read);
            objectTargets["Молитвенник"]=prayerBook.Book;objectTargets["Правая страница"]=prayerBook.RightPage;objectTargets["Левая страница"]=prayerBook.LeftPage;
            var plate=RoomPrayerBook.Cube("Bedside electrical switch",transform,new Vector3(-2.43f,1.22f,transform.InverseTransformPoint(mattress.center).z),new Vector3(.038f,.20f,.14f),prayerBook.Brass);
            var rocker=RoomPrayerBook.Cube("Bedside ivory rocker",plate.transform,new Vector3(.65f,0,0),new Vector3(.62f,.56f,.53f),prayerBook.Paper);
            var control=plate.AddComponent<RoomObjectTarget>();control.Label="Выключатель";control.Activate=lights;control.Bounds=plate.GetComponent<Renderer>().bounds;control.Contour=ObjectContour.Install(plate.transform);objectTargets["Выключатель"]=control;
            var part=rocker.AddComponent<RoomObjectPart>();part.Target=control;
        }
        public void OpenPrayerBook(Action completed){prayerBook?.Open(completed);}
        public void OpenPrayerBook(Action completed,int startPage,Action<int> pageRead){prayerBook?.Open(completed,startPage,pageRead);}
        public void ClosePrayerBook(){prayerBook?.Close();}
    }

    public sealed class RoomPrayerBook : MonoBehaviour
    {
        public RoomObjectTarget Book {get;private set;}
        public RoomObjectTarget RightPage {get;private set;}
        public RoomObjectTarget LeftPage {get;private set;}
        public Material Brass {get;private set;}
        public Material Paper {get;private set;}
        readonly List<Material> materials=new List<Material>();RoomStage stage;Transform cover,left,right,leaf;TextMesh pageText,title,leafFront,leafBack;
        readonly List<Collider> closedOnlyColliders=new List<Collider>();
        Font inkFont;Material ink;
        Vector3 home;Quaternion homeTurn;Action complete;Action<int> pageRead;Coroutine motion;bool opened,busy;int page;
        public int PageIndex=>page;
        public Transform TurningLeaf=>leaf;
        public int PageCount=>Lines.Length;
        public bool IsOpen=>opened;
        public bool IsTurning=>busy;
        const string TitleText="МОЛИТВЕННИК\n\nВ конце дня\n\nТишина.\nПамять.\nНадежда.";
        static readonly string[] Lines={"ВЕЧЕРНЯЯ МОЛИТВА\n\nДай мне тишину\nв конце этого дня.\n\nДай мне услышать\nтех, кто рядом.\n\n1", "О ТЕХ, КТО РЯДОМ\n\nСохрани людей\nпод этой крышей.\n\nПусть страх\nне заглушит\nчужой голос.\n\n2", "ПЕРЕД НОЧЬЮ\n\nДень окончен.\nЯ запомню лица\nи сказанные слова.\n\nТеперь наступает\nночная смена.\n\n3"};
        Material Make(string name,Color color){var m=new Material(Shader.Find("Standard")){name=name,color=color};m.SetFloat("_Glossiness",.16f);materials.Add(m);return m;}
        public static GameObject Cube(string name,Transform parent,Vector3 p,Vector3 size,Material material)
        {var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=p;o.transform.localScale=size;o.layer=RoomStage.StageLayer;o.GetComponent<Renderer>().sharedMaterial=material;return o;}
        public void Configure(RoomStage owner,Action read)
        {
            stage=owner;home=transform.localPosition;homeTurn=transform.localRotation;
            inkFont=Resources.Load<Font>("Fonts/RobotoSlab")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ink=new Material(Resources.Load<Shader>("Shaders/ClockCutout")){name="Depth-tested prayer ink",color=new Color(.035f,.024f,.012f)};ink.SetFloat("_Cutoff",.05f);materials.Add(ink);
            Font.textureRebuilt+=RefreshInkAtlas;RefreshInkAtlas(inkFont);
            Paper=Make("Prayer book aged ivory",new Color(.88f,.82f,.66f));Brass=Make("Prayer book brass details",new Color(.47f,.31f,.12f));
            // Warm reflected candlelight remains readable when the book is held near the room camera.
            Paper.EnableKeyword("_EMISSION");Paper.SetColor("_EmissionColor",new Color(.55f,.47f,.33f));Brass.EnableKeyword("_EMISSION");Brass.SetColor("_EmissionColor",new Color(.11f,.07f,.025f));
            ConfigureMeshy(read);
            UpdateTargets();
        }
        void ConfigureMeshy(Action read)
        {
            var source=Resources.Load<GameObject>("Environment/MeshyInteractiveV2/PrayerBook");if(source==null)throw new InvalidOperationException("Approved Meshy prayer book prefab is required");
            var model=Instantiate(source,transform,false);model.name="Meshy prayer book articulated native model";
            Transform Find(string name)
            {foreach(var part in model.GetComponentsInChildren<Transform>(true))if(part.name==name)return part;throw new InvalidOperationException("Meshy prayer book is missing "+name);}
            cover=Find("FrontCover_Hinge");left=Find("LeftPage");right=Find("RightPage");leaf=Find("TurningLeaf");var block=Find("PaperBlock");var binding=Find("BackCover_Spine");
            foreach(var part in model.GetComponentsInChildren<Transform>(true))part.gameObject.layer=RoomStage.StageLayer;
            foreach(var renderer in cover.GetComponentsInChildren<Renderer>())if(renderer.name.StartsWith("CoverCross_",StringComparison.Ordinal))renderer.sharedMaterial=Brass;
            Collider Shape(Transform part)
            {
                var shape=part.GetComponent<Collider>();if(shape!=null)return shape;
                var mesh=part.GetComponent<MeshFilter>();if(mesh==null||mesh.sharedMesh==null)throw new InvalidOperationException("Meshy prayer part needs geometry: "+part.name);
                var triangles=part.gameObject.AddComponent<MeshCollider>();triangles.sharedMesh=mesh.sharedMesh;return triangles;
            }
            Book=block.gameObject.AddComponent<RoomObjectTarget>();Book.Label="Молитвенник";Book.Activate=read;
            Book.Contour=ObjectContour.Install(block,.0012f);
            foreach(var part in new[]{block,binding,cover})
            {
                closedOnlyColliders.Add(Shape(part));
                if(part!=block){part.gameObject.AddComponent<RoomObjectPart>().Target=Book;Book.Parts.Add(ObjectContour.Install(part,.0012f));}
            }
            foreach(var part in new[]{left,right,leaf}){Shape(part);part.GetComponent<Renderer>().sharedMaterial=Paper;}
            RightPage=right.gameObject.AddComponent<RoomObjectTarget>();RightPage.Label="Правая страница";RightPage.Activate=()=>Turn(1);
            LeftPage=left.gameObject.AddComponent<RoomObjectTarget>();LeftPage.Label="Левая страница";LeftPage.Activate=()=>Turn(-1);
            title=Words(left,TitleText,.006f);
            pageText=Words(right,Lines[0],.006f);pageText.transform.localPosition+=new Vector3(.09f,0,0);
            leafFront=Words(leaf,Lines[0],.003f);leafFront.name="Turning prayer leaf front text";leafFront.transform.localPosition+=new Vector3(.09f,0,0);
            leafBack=Words(leaf,Lines[0],-.003f);leafBack.name="Turning prayer leaf back text";leafBack.transform.localPosition=new Vector3(.165f,-.003f,.100f);leafBack.transform.localRotation=Quaternion.LookRotation(Vector3.up,Vector3.forward);
            leaf.GetComponent<Collider>().enabled=false;
            left.gameObject.SetActive(false);right.gameObject.SetActive(false);leaf.gameObject.SetActive(false);
        }
        TextMesh Words(Transform parent,string text,float y)
        {
            var o=new GameObject("Readable prayer text");o.transform.SetParent(parent,false);o.layer=RoomStage.StageLayer;o.transform.localPosition=new Vector3(-.075f,y,.100f);o.transform.localRotation=Quaternion.Euler(90,0,0);
            var t=o.AddComponent<TextMesh>();t.font=inkFont;t.fontSize=64;t.characterSize=.0020f;t.anchor=TextAnchor.UpperLeft;t.color=Color.white;t.text=text;t.lineSpacing=1.10f;
            var renderer=o.GetComponent<Renderer>();renderer.sharedMaterial=ink;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;RefreshInkAtlas(inkFont);return t;
        }
        public void Open(Action completed)
        {Open(completed,0,null);}
        public void Open(Action completed,int startPage,Action<int> settledPage)
        {
            Close();Book.SetHover(false);Book.HoverEnabled=false;complete=completed;pageRead=settledPage;opened=true;page=Mathf.Clamp(startPage,0,Lines.Length-1);ShowSpread();left.gameObject.SetActive(true);right.gameObject.SetActive(true);
            Vector3 destination=stage.Eye.transform.position+stage.Eye.transform.forward*.86f-stage.Eye.transform.up*.03f;
            Quaternion rotation=stage.Eye.transform.rotation*Quaternion.Euler(-75,0,0);
            if(Application.isPlaying){busy=true;UpdateTargets();motion=StartCoroutine(TesterPresentationPause.Run(this,Lift(destination,rotation)));}else{transform.position=destination;transform.rotation=rotation;cover.localRotation=Quaternion.Euler(0,0,180);cover.localPosition=new Vector3(0,.006f,0);UpdateTargets();pageRead?.Invoke(page);}
        }
        IEnumerator Lift(Vector3 destination,Quaternion rotation)
        {
            busy=true;Vector3 start=transform.position;Quaternion turn=transform.rotation;float elapsed=0,lastClock=TesterPresentationPause.Time(this);
            while(elapsed<.75f){float now=TesterPresentationPause.Time(this);elapsed+=Mathf.Clamp(now-lastClock,0,.05f);lastClock=now;float p=Mathf.SmoothStep(0,1,elapsed/.75f),open=Mathf.InverseLerp(.35f,1,p);transform.position=Vector3.Lerp(start,destination,p)+Vector3.up*Mathf.Sin(p*Mathf.PI)*.10f;transform.rotation=Quaternion.Slerp(turn,rotation,p);cover.localRotation=Quaternion.Euler(0,0,Mathf.SmoothStep(0,180,open));cover.localPosition=new Vector3(0,Mathf.Lerp(.017f,.006f,open),0);yield return null;}
            transform.position=destination;transform.rotation=rotation;busy=false;motion=null;UpdateTargets();pageRead?.Invoke(page);
        }
        void Turn(int direction)
        {
            if(!opened||busy||TesterPresentationPause.IsPaused(this)||direction<0&&page==0)return;
            if(direction>0)
            {
                if(Application.isPlaying){busy=true;UpdateTargets();motion=StartCoroutine(TesterPresentationPause.Run(this,ReadToEnd()));}
                else{while(page<Lines.Length-1){page++;ShowSpread();pageRead?.Invoke(page);}CompleteReading();}
                return;
            }
            if(Application.isPlaying){busy=true;UpdateTargets();motion=StartCoroutine(TesterPresentationPause.Run(this,TurnBack()));}
            else{page+=direction;ShowSpread();UpdateTargets();pageRead?.Invoke(page);}
        }
        IEnumerator ReadToEnd()
        {
            while(page<Lines.Length-1)yield return Flip(1);
            // Keep the last spread visible briefly before the once-only transition to night.
            float elapsed=0,lastClock=TesterPresentationPause.Time(this);
            while(elapsed<.55f){float now=TesterPresentationPause.Time(this);elapsed+=Mathf.Clamp(now-lastClock,0,.05f);lastClock=now;yield return null;}
            CompleteReading();
        }
        IEnumerator TurnBack(){yield return Flip(-1);busy=false;motion=null;UpdateTargets();}
        void CompleteReading()
        {
            busy=false;motion=null;opened=false;UpdateTargets();var finished=complete;complete=null;pageRead=null;finished?.Invoke();
        }
        IEnumerator Flip(int direction)
        {
            int destination=page+direction;bool forward=direction>0;
            leafFront.text=leafBack.text=Lines[forward?page:destination];
            // Fixed lower pages stay visible; only the separate leaf crosses the spine.
            if(forward)pageText.text=Lines[destination];else title.text=destination==0?TitleText:Lines[destination-1];
            leaf.gameObject.SetActive(true);SetLeafAngle(forward?0:180);
            // StartCoroutine advances immediately: the pre-click frame delta is not part of this turn.
            float elapsed=0,lastClock=TesterPresentationPause.Time(this);
            while(elapsed<.56f){float now=TesterPresentationPause.Time(this);elapsed+=Mathf.Clamp(now-lastClock,0,.05f);lastClock=now;float p=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.56f));SetLeafAngle(Mathf.Lerp(forward?0:180,forward?180:0,p));yield return null;}
            page=destination;ShowSpread();leaf.gameObject.SetActive(false);pageRead?.Invoke(page);
        }
        void SetLeafAngle(float angle)
        {
            leaf.localRotation=Quaternion.Euler(0,0,angle);
            // Font materials can be double-sided. Hide the reverse face instead of showing mirrored letters.
            leafFront.GetComponent<Renderer>().enabled=angle<90;
            leafBack.GetComponent<Renderer>().enabled=angle>=90;
        }
        void ShowSpread(){pageText.text=Lines[page];title.text=page==0?TitleText:Lines[page-1];}
        void UpdateTargets()
        {
            if(Book==null)return;bool reading=opened;
            Book.GetComponent<Collider>().enabled=!opened;
            foreach(var collider in closedOnlyColliders)collider.enabled=!opened;
            foreach(var collider in cover.GetComponentsInChildren<Collider>())collider.enabled=!opened;
            RightPage.GetComponent<Collider>().enabled=reading;LeftPage.GetComponent<Collider>().enabled=reading;
            RefreshBounds();
            RightPage.SetHover(false);LeftPage.SetHover(false);RightPage.HoverEnabled=reading&&!busy;LeftPage.HoverEnabled=reading&&!busy&&page>0;
        }
        void RefreshBounds(){Book.Bounds=Book.GetComponent<Renderer>().bounds;RightPage.Bounds=RightPage.GetComponent<Renderer>().bounds;LeftPage.Bounds=LeftPage.GetComponent<Renderer>().bounds;}
        void RefreshInkAtlas(Font rebuilt){if(rebuilt==inkFont&&ink!=null&&inkFont!=null&&ink.mainTexture!=inkFont.material.mainTexture)ink.mainTexture=inkFont.material.mainTexture;}
        void LateUpdate(){if(opened){RefreshBounds();RefreshInkAtlas(inkFont);}}
        public void Close(){if(Book!=null){Book.SetHover(false);Book.HoverEnabled=true;}if(motion!=null){StopCoroutine(motion);motion=null;}busy=false;opened=false;complete=null;pageRead=null;page=0;transform.localPosition=home;transform.localRotation=homeTurn;if(cover!=null){cover.localRotation=Quaternion.identity;cover.localPosition=new Vector3(0,.017f,0);}if(right!=null){right.localRotation=Quaternion.identity;right.gameObject.SetActive(false);}if(left!=null)left.gameObject.SetActive(false);if(leaf!=null){leaf.localRotation=Quaternion.identity;leaf.gameObject.SetActive(false);}if(pageText!=null)ShowSpread();UpdateTargets();}
        void OnDestroy(){Font.textureRebuilt-=RefreshInkAtlas;foreach(var material in materials)RoomStage.Dispose(material);}
    }
}
