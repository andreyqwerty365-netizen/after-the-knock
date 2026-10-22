using System;
using System.Collections.Generic;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed class FuelTransferMechanism : MonoBehaviour
    {
        static readonly Vector3 Mouth = new Vector3(0, .42f, 0), MouthAxis = new Vector3(.491421f, .870944f, 0);
        static readonly Vector3 CapPark = new Vector3(-.39f, .018f, -.16f), FilterTray = new Vector3(.43f, .002f, -.12f), FilterSeat = new Vector3(.22f, .287f, 0);
        const float FilterRadius = .061f;
        public Light InspectionLight;
        public Collider[] Surfaces { get; private set; } = new Collider[0];
        public float ActualTilt { get; private set; }
        public bool CanFlow => carriedPart.Length==0 && actualCap >= .995f && actualFilter >= .995f && ActualTilt >= .27f && ActualTilt <= .80f;
        public bool IsSettled => !Application.isPlaying || (carriedPart.Length==0||!landing&&carryLift>=1&&Vector3.Distance(carryPosition,carryGoal)<.002f) && Mathf.Abs(actualCap - Goal("cap")) < .002f && Mathf.Abs(actualFilter - Goal("filter")) < .002f && Mathf.Abs(ActualTilt - Goal("tilt")) < .002f;
        public AudioSource PourSource => pourSource;
        public string CarriedPart => carriedPart;
        public bool IsCarrying => carriedPart.Length>0&&!landing;
        public const float CarryHeight=.76f;
        public const float CapThreadTravel=.22f;
        Transform canRig, capPart, filterPart, handle, liquid;
        Transform dropMarker;
        Material dropMaterial;
        string carriedPart="";
        bool landing,landStarted;
        float carryLift,carryOrigin,landValue,landTime;
        Vector3 carryStart,carryPosition,carryGoal,landStart;
        Quaternion carryStartRotation,carryRotation,landRotation;
        LineRenderer jet;
        AudioSource pourSource;
        float cap, filter, tilt, actualCap, actualFilter, progress, previousClock, master = .8f, effects = .72f;
        bool known, heldPour;
        string previewPart;
        float previewValue;
        readonly Dictionary<string, Transform> controls = new Dictionary<string, Transform>();
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<Material> materials = new List<Material>();

        public static FuelTransferMechanism Install(Transform parent)
        {
            var root = new GameObject("Fuel transfer / isolated physical workbench"); root.transform.SetParent(parent, false); root.transform.localPosition = new Vector3(0, -30, 0);
            var actor = root.AddComponent<FuelTransferMechanism>(); actor.Build(); return actor;
        }
        void Build()
        {
            var prefab = Resources.Load<GameObject>("Environment/FuelTransfer/gas_can");
            if (prefab == null) throw new InvalidOperationException("Fuel can asset missing: run AfterTheKnock.FuelTransferAssetImport.Build.");
            var paint = ShelterSurfaceMaterials.Create("metal",new Color(.50f,.53f,.48f),1.6f);materials.Add(paint);
            var concrete=ShelterSurfaceMaterials.Create("concrete",new Color(.62f,.63f,.60f),1.0f);materials.Add(concrete);
            var steel = Material("Funnel stainless steel", new Color(.44f, .48f, .46f), .82f, .45f);
            var cloth = Material("Filter cotton", new Color(.80f, .78f, .64f), 0, .04f);
            var fuel = Material("Recovered fuel", new Color(.29f, .23f, .085f), .04f, .83f);
            var glass = Material("Receiving vessel glass", new Color(.54f, .63f, .56f, .34f), 0, .93f);
            glass.SetFloat("_Mode", 3); glass.SetInt("_SrcBlend", 5); glass.SetInt("_DstBlend", 10); glass.SetInt("_ZWrite", 0); glass.EnableKeyword("_ALPHABLEND_ON"); glass.renderQueue = 3000;
            var table = Primitive(transform, "Fuel workbench top", PrimitiveType.Cube, new Vector3(.05f, -.022f, 0), new Vector3(1.4f, .044f, .8f), paint, true);
            Primitive(transform, "Workbench concrete floor", PrimitiveType.Cube, new Vector3(.05f, -.81f, 0), new Vector3(2.6f, .02f, 2), concrete, false);
            Primitive(transform,"Cellar workbench backdrop",PrimitiveType.Cube,new Vector3(.05f,.40f,.70f),new Vector3(2.6f,2.4f,.06f),concrete,false);
            foreach (float x in new[] { -.57f, .67f }) foreach (float z in new[] { -.32f, .32f }) Primitive(transform, "Workbench leg", PrimitiveType.Cube, new Vector3(x, -.42f, z), new Vector3(.05f, .8f, .05f), paint, false);
            canRig = Group(transform, "Canister / fixed outlet pivot", Mouth); Instantiate(prefab, canRig).name = "Ready textured jerrycan / Poly Haven";
            handle = ExtractHandle();
            capPart = Group(transform, "Unscrew and remove nozzle cap", CapPosition(0));
            var readyCap=Resources.Load<GameObject>("Environment/FuelTransfer/ready_cap");
            if(readyCap==null)throw new InvalidOperationException("Run ReadyMechanicPropsImport.Build before fuel transfer");
            var capModel=Instantiate(readyCap,capPart);foreach(var mf in capModel.GetComponentsInChildren<MeshFilter>())mf.gameObject.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;
            var vessel = Group(transform, "Receiving vessel / open top", new Vector3(.22f, 0, 0)); Render(vessel, Ring("Receiving vessel hollow wall", .084f, .09f, .084f, .09f, .008f, .18f, 64), glass, true);
            var bottom = Group(vessel, "Receiving vessel bottom", new Vector3(0, .006f, 0)); Render(bottom, Ring("Vessel base", 0, .09f, 0, .09f, -.004f, .004f, 64), glass, false);
            liquid = Group(vessel, "Actual recovered fuel volume", new Vector3(0, .011f, 0)); Render(liquid, Ring("Contained fuel volume", 0, .081f, 0, .081f, 0, 1, 64), fuel, false);SetProgress(0);
            var fillMark=Group(vessel,"Receiving vessel fill mark",Vector3.zero);Render(fillMark,Ring("Painted fill level",.0905f,.0911f,.0905f,.0911f,.156f,.158f,64),cloth,false);
            var funnel = Group(transform, "Open funnel bowl", new Vector3(.22f, 0, 0)); Render(funnel, Ring("Funnel bowl / open inner passage", .011f, .017f, .071f, .075f, .21f, .29f, 64), steel, true);
            var stem = Group(transform, "Funnel hollow stem", new Vector3(.22f, 0, 0)); Render(stem, Ring("Hollow funnel stem", .011f, .017f, .011f, .017f, .17f, .21f, 48), steel, true);
            // A side support holds the funnel above the receiver without filling its passage.
            Primitive(transform, "Funnel support foot", PrimitiveType.Cube, new Vector3(.36f, .009f, .11f), new Vector3(.07f, .018f, .07f), steel, false);
            Primitive(transform, "Funnel support post", PrimitiveType.Cylinder, new Vector3(.36f, .139f, .11f), new Vector3(.012f, .13f, .012f), steel, false);
            Vector3 braceA=new Vector3(.36f,.267f,.11f),braceB=new Vector3(.277f,.27f,0);var brace=Primitive(transform,"Funnel support arm",PrimitiveType.Cube,(braceA+braceB)*.5f,new Vector3(.012f,.009f,Vector3.Distance(braceA,braceB)),steel,false);brace.transform.localRotation=Quaternion.LookRotation(braceB-braceA);
            var basket=Group(transform,"Filter support ledge",new Vector3(.22f,0,0));Render(basket,Ring("Cloth basket support",.057f,.068f,.057f,.068f,.2857f,.2864f,64),steel,false);
            filterPart = Group(transform, "Filter cloth / grasp edge", FilterTray); Render(filterPart, Ring("Thin filter cloth disc", 0, FilterRadius, 0, FilterRadius, -.0006f, .0006f, 64), cloth, true);
            dropMaterial=Material("Fuel placement guide",new Color(.48f,.70f,.46f),0,.05f);dropMaterial.EnableKeyword("_EMISSION");dropMaterial.SetColor("_EmissionColor",new Color(.18f,.32f,.16f));
            dropMarker=Group(transform,"Fuel placement guide / click here",Vector3.zero);Render(dropMarker,Ring("Open placement ring",.073f,.078f,.073f,.078f,0,.001f,64),dropMaterial,false);dropMarker.gameObject.SetActive(false);
            var jetNode = Group(transform, "Fuel stream / true nozzle to cloth", Vector3.zero); jet = jetNode.gameObject.AddComponent<LineRenderer>(); jet.useWorldSpace = false; jet.generateLightingData=true; jet.positionCount = 16; jet.widthMultiplier = .0042f; jet.numCapVertices = 3; jet.numCornerVertices = 2; jet.sharedMaterial = Material("Flowing amber fuel", new Color(.52f, .40f, .14f, .9f), 0, .7f); jet.enabled = false;
            controls["cap"] = capPart; controls["filter"] = filterPart; controls["tilt"] = handle;
            var surfaces = new List<Collider>(); surfaces.Add(table.GetComponent<Collider>());
            foreach (var mf in canRig.GetComponentsInChildren<MeshFilter>()) { var c = mf.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh; surfaces.Add(c); }
            foreach (var c in GetComponentsInChildren<Collider>()) if (!surfaces.Contains(c)) surfaces.Add(c); Surfaces = surfaces.ToArray();
            var lamp = Group(transform, "Fuel transfer inspection light", new Vector3(-.25f, .95f, -.43f)); InspectionLight = lamp.gameObject.AddComponent<Light>(); InspectionLight.type = LightType.Point; InspectionLight.intensity = 1.8f; InspectionLight.range = 2.6f; InspectionLight.color = new Color(1, .90f, .74f); InspectionLight.enabled = false;
            pourSource = gameObject.AddComponent<AudioSource>(); pourSource.clip = Resources.Load<AudioClip>("Audio/Mixkit/pour"); pourSource.loop = true; pourSource.playOnAwake = false; pourSource.spatialBlend = 0; pourSource.volume = 0;
            previousClock = TesterPresentationPause.Time(this); RenderPose();
        }
        public Transform Part(string key) => controls.TryGetValue(key, out var t) ? t : null;
        public Vector3 DropPosition(string part)=>part=="cap"?CapPosition(cap>=.5f?0:1):FilterPosition(filter>=.5f?0:1);
        public bool BeginCarry(string part)
        {
            if(carriedPart.Length>0||part!="cap"&&part!="filter"||part=="cap"&&cap<CapThreadTravel)return false;
            carriedPart=part;landing=landStarted=false;carryLift=landTime=0;carryOrigin=part=="cap"?cap:filter;
            var target=Part(part);carryStart=carryPosition=target.localPosition;carryStartRotation=carryRotation=target.localRotation;
            var lift=part=="cap"&&carryOrigin<.22f?CapPosition(.22f):carryStart;carryGoal=new Vector3(lift.x,CarryHeight,lift.z);RenderPose();return true;
        }
        public void MoveCarried(Vector3 localPoint){if(IsCarrying)carryGoal=new Vector3(Mathf.Clamp(localPoint.x,-.54f,.57f),CarryHeight,Mathf.Clamp(localPoint.z,-.95f,.35f));}
        public void EndCarry(float value){if(carriedPart.Length==0)return;landing=true;landStarted=false;landTime=0;landValue=Mathf.Clamp01(value);dropMarker.gameObject.SetActive(false);}
        public void CancelCarry(bool immediate=false)
        {
            if(carriedPart.Length==0)return;
            if(immediate){carriedPart="";landing=false;dropMarker.gameObject.SetActive(false);RenderPose();}
            else if(!landing)EndCarry(carryOrigin);
        }
        void UpdateCarry(float dt)
        {
            if(carriedPart.Length==0)return;
            carryLift=Mathf.Min(1,carryLift+dt/.55f);
            if(carryLift<1)
            {
                Vector3 lift=carriedPart=="cap"&&carryOrigin<.22f?CapPosition(.22f):carryStart;
                if(carriedPart=="cap"&&carryOrigin<.22f&&carryLift<.4f){float value=Mathf.Lerp(carryOrigin,.22f,Smooth(carryLift/.4f));carryPosition=CapPosition(value);carryRotation=CapRotation(value);}
                else{bool unscrewed=carriedPart=="cap"&&carryOrigin<.22f;float t=unscrewed?(carryLift-.4f)/.6f:carryLift;carryPosition=Vector3.Lerp(lift,new Vector3(lift.x,CarryHeight,lift.z),Smooth(t));carryRotation=Quaternion.Slerp(unscrewed?CapRotation(.22f):carryStartRotation,Quaternion.identity,Smooth(t));}
                return;
            }
            if(!landing){carryPosition=Vector3.MoveTowards(carryPosition,carryGoal,dt*1.6f);carryRotation=Quaternion.RotateTowards(carryRotation,Quaternion.identity,dt*360);return;}
            if(!landStarted){landStarted=true;landStart=carryPosition;landRotation=carryRotation;}
            landTime=Mathf.Min(1,landTime+dt/.65f);Vector3 goal=carriedPart=="cap"?CapPosition(landValue):FilterPosition(landValue);
            bool seal=carriedPart=="cap"&&landValue<.22f;Vector3 lower=seal?CapPosition(.22f):goal,high=new Vector3(lower.x,CarryHeight,lower.z);
            if(landTime<.5f)carryPosition=Vector3.Lerp(landStart,high,Smooth(landTime/.5f));
            else if(seal&&landTime>.8f)carryPosition=CapPosition(Mathf.Lerp(.22f,landValue,Smooth((landTime-.8f)/.2f)));
            else carryPosition=Vector3.Lerp(high,lower,Smooth((landTime-.5f)/(seal?.3f:.5f)));
            carryRotation=seal&&landTime>.8f?CapRotation(Mathf.Lerp(.22f,landValue,Smooth((landTime-.8f)/.2f))):Quaternion.Slerp(landRotation,carriedPart=="cap"?CapRotation(seal?.22f:landValue):Quaternion.Euler(0,18*(1-landValue),0),Smooth(landTime));
            if(landTime>=1){if(carriedPart=="cap")actualCap=landValue;else actualFilter=landValue;carriedPart="";landing=false;}
        }
        Transform ExtractHandle()
        {
            foreach(var candidate in canRig.GetComponentsInChildren<MeshFilter>())if(candidate.name=="ReadyHandle")return candidate.transform;
            MeshFilter body=null;foreach(var filter in canRig.GetComponentsInChildren<MeshFilter>())if(filter.name=="Box002_0")body=filter;
            if(body==null)throw new InvalidOperationException("Imported canister body missing");var source=body.sharedMesh;var vertices=source.vertices;var chosen=new List<int>();var remaining=new List<int>();var indices=source.triangles;
            for(int i=0;i<indices.Length;i+=3){bool grip=true;for(int j=0;j<3;j++){var v=vertices[indices[i+j]];if(v.y<=-.123f||v.x>=-.16f)grip=false;}var target=grip?chosen:remaining;target.Add(indices[i]);target.Add(indices[i+1]);target.Add(indices[i+2]);}
            if(chosen.Count==0)throw new InvalidOperationException("No upper handle faces in imported canister");
            var actual=Group(canRig,"Actual original carry handle",Vector3.zero);Render(actual,Subset(source,chosen,"Original carry handle faces"),body.GetComponent<MeshRenderer>().sharedMaterial,false);body.sharedMesh=Subset(source,remaining,"Canister body without handle faces");return actual;
        }
        Mesh Subset(Mesh source,List<int> selected,string name)
        {
            var map=new Dictionary<int,int>();var points=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();var original=source.vertices;var originalNormals=source.normals;var originalUV=source.uv;
            foreach(int index in selected){if(!map.TryGetValue(index,out int mapped)){mapped=points.Count;map[index]=mapped;points.Add(original[index]);normals.Add(originalNormals[index]);uv.Add(originalUV[index]);}triangles.Add(mapped);}
            var mesh=new Mesh{name=name};mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();mesh.RecalculateTangents();meshes.Add(mesh);return mesh;
        }
        public static Collider ControlShape(Transform target)
        { if (target == null) return null; var shape = target.GetComponent<Collider>(); return shape != null ? shape : MainBreakerMechanism.ControlShape(target, .002f); }
        float Goal(string key) => previewPart == key ? previewValue : key == "cap" ? cap : key == "filter" ? filter : tilt;
        public bool IsReady(string part)
        { if(carriedPart.Length>0)return false;if (!Application.isPlaying) return true; if (part == "tilt") return Mathf.Abs(actualCap - Goal("cap")) < .002f && Mathf.Abs(actualFilter - Goal("filter")) < .002f; return IsSettled && ActualTilt <= .05f; }
        public void Apply(Dictionary<string, object> state, bool immediate = false)
        {
            float c = Detent((float)D.F(state, "cap")), f = Detent((float)D.F(state, "filter")), t = (float)D.F(state, "tilt");if(t<=.05f)t=0; SetProgress((float)D.F(state, "progress"));
            bool changed = !known || c != cap || f != filter || t != tilt;
            if (changed) { cap = c; filter = f; tilt = t; previewPart = null; previousClock = TesterPresentationPause.Time(this); }
            if (immediate || !Application.isPlaying || !known) { if(immediate)CancelCarry(true);actualCap = cap; actualFilter = filter; ActualTilt = tilt; RenderPose(); }
            known = true;
        }
        public void PreviewPart(string part, float value)
        { if (previewPart == null) previousClock = TesterPresentationPause.Time(this); previewPart = part; previewValue = Mathf.Clamp01(value); if (!Application.isPlaying) { if (part == "cap") actualCap = previewValue; else if (part == "filter") actualFilter = previewValue; else ActualTilt = previewValue; RenderPose(); } }
        public void CancelPreview() { previewPart = null; SetPouring(false); }
        public void SetProgress(float value) { progress = Mathf.Clamp01(value); if (liquid != null){liquid.gameObject.SetActive(progress>0);liquid.localPosition=new Vector3(0,.011f,0);liquid.localScale=new Vector3(1,Mathf.Max(.00001f,.146f*progress),1);} if (progress >= 1) SetPouring(false); }
        public void SetAudioGain(float masterVolume, float effectsVolume) { master = Mathf.Clamp01(masterVolume); effects = Mathf.Clamp01(effectsVolume); if (pourSource != null) pourSource.volume = heldPour && CanFlow ? .22f * master * effects : 0; }
        public void SetPouring(bool value)
        {
            heldPour = value && CanFlow && progress < 1; if (jet != null) jet.enabled = heldPour;
            if (pourSource == null) return; pourSource.volume = heldPour ? .22f * master * effects : 0;
            if (!heldPour && pourSource.isPlaying) pourSource.Pause(); else if (heldPour && Application.isPlaying && pourSource.clip != null && !pourSource.isPlaying) { pourSource.UnPause(); if (!pourSource.isPlaying) pourSource.Play(); }
        }
        void Update()
        {
            if (TesterPresentationPause.IsPaused(this)) { if (pourSource.isPlaying) pourSource.Pause(); return; }
            float now = TesterPresentationPause.Time(this), dt = Mathf.Clamp(now - previousClock, 0, .05f); previousClock = now;
            actualCap = Mathf.MoveTowards(actualCap, Goal("cap"), dt * 1.15f); actualFilter = Mathf.MoveTowards(actualFilter, Goal("filter"), dt * 1.2f); ActualTilt = Mathf.MoveTowards(ActualTilt, Goal("tilt"), dt * .8f); UpdateCarry(dt);RenderPose();
            if (heldPour && !CanFlow) SetPouring(false); else if (heldPour && !pourSource.isPlaying) SetPouring(true);
        }
        void RenderPose()
        {
            canRig.localRotation = Quaternion.Euler(0, 0, -75 * ActualTilt);
            capPart.localPosition = CapPosition(actualCap); capPart.localRotation = CapRotation(actualCap);
            filterPart.localPosition = FilterPosition(actualFilter); filterPart.localRotation = Quaternion.Euler(0, 18 * (1 - actualFilter), 0);
            if(carriedPart.Length>0){var part=Part(carriedPart);part.localPosition=carryPosition;part.localRotation=carryRotation;}
            dropMarker.gameObject.SetActive(IsCarrying);if(IsCarrying){dropMarker.localPosition=DropPosition(carriedPart)+Vector3.up*.003f;dropMarker.localRotation=carriedPart=="cap"&&cap>=.5f?Quaternion.FromToRotation(Vector3.up,MouthAxis):Quaternion.identity;dropMarker.localScale=Vector3.one*(carriedPart=="cap"?.68f:1);}
            for (int i = 0; i < 16; i++) jet.SetPosition(i, JetPoint(ActualTilt, i / 15f));
        }
        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        static float Detent(float value)=>value>=.95f?1:value<=.05f?0:value;
        static Vector3 CapPosition(float v)
        {
            Vector3 attached = Mouth + MouthAxis * .016f, lifted = Mouth + MouthAxis * .061f, overhead = new Vector3(CapPark.x, CarryHeight, CapPark.z);
            if (v < .22f) return Vector3.Lerp(attached, lifted, Smooth(v / .22f));
            var aboveMouth=new Vector3(lifted.x,CarryHeight,lifted.z);
            if (v < .42f) return Vector3.Lerp(lifted, aboveMouth, Smooth((v - .22f) / .20f));
            if (v < .72f) return Vector3.Lerp(aboveMouth, overhead, Smooth((v - .42f) / .30f));
            return Vector3.Lerp(overhead, CapPark, Smooth((v - .72f) / .28f));
        }
        static Quaternion CapRotation(float v) => Quaternion.Slerp(Quaternion.FromToRotation(Vector3.up, MouthAxis) * Quaternion.Euler(0, -360 * Mathf.Clamp01(v / .22f), 0), Quaternion.identity, Smooth((v - .22f) / .5f));
        static Vector3 FilterPosition(float v)
        {
            Vector3 highTray = new Vector3(FilterTray.x, .40f, FilterTray.z), highSeat = new Vector3(FilterSeat.x, .40f, 0);
            if (v < .25f) return Vector3.Lerp(FilterTray, highTray, Smooth(v / .25f));
            if (v < .75f) return Vector3.Lerp(highTray, highSeat, Smooth((v - .25f) / .5f));
            return Vector3.Lerp(highSeat, FilterSeat, Smooth((v - .75f) / .25f));
        }
        static Vector3 JetPoint(float actual, float t)
        {
            Vector3 direction = Quaternion.Euler(0, 0, -75 * actual) * MouthAxis;
            Vector3 control = Mouth + direction * .11f + Vector3.right * .065f, end = FilterSeat + Vector3.up * .0011f;
            return (1 - t) * (1 - t) * Mouth + 2 * (1 - t) * t * control + t * t * end;
        }
        public bool CheckClearances()
        {
            if (canRig == null || Part("filter") == null || Part("cap") == null || jet == null) return false;
            // Imported vertices are measured relative to the fixed, open mouth, not a guessed body centre.
            for (int sample = 0; sample <= 100; sample++)
            {
                var pose = Matrix4x4.TRS(Mouth, Quaternion.Euler(0, 0, -75 * sample / 100f), Vector3.one);
                foreach (var mf in canRig.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.name.StartsWith("Object contour")) continue;
                    var relative = canRig.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    foreach (var v in mf.sharedMesh.vertices)
                    { Vector3 p = pose.MultiplyPoint3x4(relative.MultiplyPoint3x4(v)); if (p.y < -.0002f) return false; if (p.y < .305f && new Vector2(p.x - .22f, p.z).magnitude < .096f) return false; }
                }
            }
            for (int a = 0; a <= 32; a++) for (int i = 0; i <= 160; i++)
            {
                Vector3 p = JetPoint(Mathf.Lerp(.27f, .80f, a / 32f), i / 160f);
                if (p.y <= .291f && new Vector2(p.x - .22f, p.z).magnitude + .0021f > .070f) return false;
                if (p.y < FilterSeat.y + .00105f) return false;
            }
            for (int i = 0; i <= 120; i++)
            {
                float v = i / 120f; Vector3 p = FilterPosition(v), c = CapPosition(v);
                if (p.y < .35f && p.x - FilterRadius < .13f) return false;
                if (v > .73f && Mathf.Abs(c.z) < .12f) return false;
            }
            if(progress>0){var mf=liquid.GetComponent<MeshFilter>();var matrix=transform.worldToLocalMatrix*liquid.localToWorldMatrix;float bottom=float.MaxValue,top=float.MinValue;foreach(var v in mf.sharedMesh.vertices){var p=matrix.MultiplyPoint3x4(v);bottom=Mathf.Min(bottom,p.y);top=Mathf.Max(top,p.y);if(new Vector2(p.x-.22f,p.z).magnitude>.083f)return false;}if(Mathf.Abs(bottom-.011f)>.0001f||top>=.17f)return false;}
            return FilterRadius + .003f < .0687f && .157f < .17f && (JetPoint(.5f, 0) - Mouth).sqrMagnitude < 1e-9f && (JetPoint(.5f, 1) - (FilterSeat + Vector3.up * .0011f)).sqrMagnitude < 1e-9f;
        }
        Material Material(string name, Color color, float metal, float shine)
        { var m = new Material(Shader.Find("Standard")) { name = name, color = color }; m.SetFloat("_Metallic", metal); m.SetFloat("_Glossiness", shine); materials.Add(m); return m; }
        static Transform Group(Transform parent, string name, Vector3 p) { var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = p; t.gameObject.layer = parent.gameObject.layer; return t; }
        static GameObject Primitive(Transform parent, string name, PrimitiveType shape, Vector3 p, Vector3 scale, Material mat, bool collider)
        { var g = GameObject.CreatePrimitive(shape); g.name = name; g.transform.SetParent(parent, false); g.transform.localPosition = p; g.transform.localScale = scale; g.GetComponent<Renderer>().sharedMaterial = mat; if (!collider) RoomStage.Dispose(g.GetComponent<Collider>()); return g; }
        static void Render(Transform t, Mesh mesh, Material mat, bool collider)
        { t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat; if (collider) t.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh; }
        Mesh Ring(string name, float bottomInner, float bottomOuter, float topInner, float topOuter, float bottom, float top, int segments)
        {
            var vs = new List<Vector3>(); var triangles = new List<int>(); var uv = new List<Vector2>();
            Action<Vector3, Vector3, Vector3, Vector3> quad = (a, b, c, d) => { int n = vs.Count; vs.AddRange(new[] { a, b, c, d }); uv.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }); triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 }); };
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments, b = (i + 1) * Mathf.PI * 2 / segments;
                Vector3 oa = new Vector3(Mathf.Cos(a) * bottomOuter, bottom, Mathf.Sin(a) * bottomOuter), ob = new Vector3(Mathf.Cos(b) * bottomOuter, bottom, Mathf.Sin(b) * bottomOuter), ia = new Vector3(Mathf.Cos(a) * bottomInner, bottom, Mathf.Sin(a) * bottomInner), ib = new Vector3(Mathf.Cos(b) * bottomInner, bottom, Mathf.Sin(b) * bottomInner);
                Vector3 ta = new Vector3(Mathf.Cos(a) * topOuter, top, Mathf.Sin(a) * topOuter), tb = new Vector3(Mathf.Cos(b) * topOuter, top, Mathf.Sin(b) * topOuter), ja = new Vector3(Mathf.Cos(a) * topInner, top, Mathf.Sin(a) * topInner), jb = new Vector3(Mathf.Cos(b) * topInner, top, Mathf.Sin(b) * topInner);
                quad(ta, tb, ob, oa); if (bottomInner > 0 || topInner > 0) quad(ib, jb, ja, ia); quad(ja, jb, tb, ta); quad(oa, ob, ib, ia);
            }
            var mesh = new Mesh { name = name }; mesh.SetVertices(vs); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds(); meshes.Add(mesh); return mesh;
        }
        void OnDestroy() { foreach (var mesh in meshes) RoomStage.Dispose(mesh); foreach (var material in materials) RoomStage.Dispose(material); }
    }
}
