using System;
using System.Collections.Generic;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed class RecordPlayerMechanism : MonoBehaviour
    {
        const float RecordRadius = .162f, HoleRadius = .0038f, Thickness = .003f, TravelHeight = .22f;
        static readonly Vector3 ArmPivot = new Vector3(-.1593f, .1315f, .1539f);
        static readonly Vector3 StylusHome = new Vector3(-.1127f, .10752f, -.128f);
        public Vector3 SeatPosition => new Vector3(.03691f, .106f, .01455f);
        public Vector3 TrayPosition => new Vector3(.445f, .033f, -.012f);
        public Light InspectionLight;
        public bool DiscHeld => discPreview;
        public bool DiscSeated => seated;
        public Collider[] Surfaces { get; private set; } = new Collider[0];
        public bool IsSettled => !Application.isPlaying || (!travelling && !discPreview && Mathf.Abs(arm - targetArm) < .002f && Mathf.Abs(cue - targetCue) < .002f && Mathf.Abs(rpm - TargetRpm) < .08f);
        float power, volume = .65f, targetArm, targetCue, arm, cue, rpm, rotation, masterGain = .8f, musicGain = .42f;
        float previewArm = -1, previewCue = -1, previewPower = -1, previewVolume = -1, travelTime;
        bool hasPower, playing, seated, known, travelling, discPreview;
        Transform disc, platter, armYaw, armLift, grip, cueLever, powerKnob, volumeKnob;
        Transform placementGuide;
        Vector3 travelStart, discTarget;
        AudioSource music;
        public AudioSource MusicSource => music;
        float previousClock;
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<Material> materials = new List<Material>();
        readonly Dictionary<string, Transform> controls = new Dictionary<string, Transform>();
        float TargetRpm => hasPower && power > .95f && seated ? 33.3333f : 0;

        public static RecordPlayerMechanism Create(Transform parent, ShelterView view)
        {
            var root = new GameObject("Vintage record player / physical mechanism"); root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(1.08f, .88f, -4.0f); root.transform.localRotation = Quaternion.Euler(0, 90, 0);
            var actor = root.AddComponent<RecordPlayerMechanism>(); actor.Build(); return actor;
        }
        void Build()
        {
            var prefab = Resources.Load<GameObject>("Environment/RecordPlayer/record_player");
            if (prefab == null) throw new InvalidOperationException("Record player asset missing. Run AfterTheKnock.RecordPlayerAssetImport.Build.");
            var model = Instantiate(prefab, transform); model.name = "Ready model / Poly by Google";
            var black = Surface("Vinyl / black", new Color(.018f, .021f, .023f), .12f, .38f);
            var steel = Surface("Tonearm / brushed steel", new Color(.47f, .48f, .45f), .85f, .44f);
            var ivory = Surface("Vinyl label / aged paper", new Color(.78f, .70f, .50f), 0, .08f);
            var rubber = Surface("Control / rubber", new Color(.032f, .039f, .034f), 0, .18f);
            var wood = ShelterSurfaceMaterials.Create("wood",new Color(.56f,.39f,.24f),1.4f); materials.Add(wood);
            var table = Group(transform, "Record player table", new Vector3(.16f, -.021f, 0));
            Primitive(table, "Table top", PrimitiveType.Cube, Vector3.zero, new Vector3(1.06f, .042f, .64f), wood).AddComponent<BoxCollider>();
            foreach (float x in new[] { -.47f, .47f }) foreach (float z in new[] { -.31f, .31f }) Primitive(table, "Table leg", PrimitiveType.Cube, new Vector3(x, -.436f, z), new Vector3(.055f, .83f, .055f), wood).AddComponent<BoxCollider>();
            armYaw = Group(transform, "Tonearm horizontal bearing", ArmPivot); armLift = Group(armYaw, "Cue lift pivot", Vector3.zero);
            foreach (string name in new[] { "Line003", "Cylinder023", "Cylinder024", "Cylinder029", "Box20191", "Box20195", "Box20197" }) Reparent(model.transform, name, armLift);
            grip = Group(armLift, "Headshell grip", new Vector3(-.1127f, .128f, -.128f) - ArmPivot);
            // Only the headshell belongs to the arm's hit shape, never the entire tube sweep.
            foreach (string name in new[] { "Box20191", "Box20195", "Box20197" })
            { var part = Find(armLift, name); if (part != null) part.SetParent(grip, true); }
            var tip = Primitive(grip, "Diamond stylus / physical contact", PrimitiveType.Cylinder, new Vector3(0, -.01295f, 0), new Vector3(.0012f, .00753f, .0012f), steel);
            tip.transform.localPosition = new Vector3(0, -.01295f, 0);
            powerKnob = Group(transform, "Motor knob pivot", new Vector3(.1754f, .0977f, -.1542f));
            Reparent(model.transform, "Cylinder020", powerKnob); Reparent(model.transform, "Cylinder021", powerKnob);
            volumeKnob = Group(transform, "Volume knob pivot", new Vector3(-.21f, .104f, -.18f));
            Primitive(volumeKnob, "Volume spindle", PrimitiveType.Cylinder, Vector3.zero, new Vector3(.026f, .005f, .026f), rubber);
            Primitive(volumeKnob, "Volume position mark", PrimitiveType.Cube, new Vector3(0, .0057f, -.008f), new Vector3(.002f, .0007f, .006f), ivory);
            Primitive(powerKnob, "Motor position mark", PrimitiveType.Cube, new Vector3(0, .0067f, -.008f), new Vector3(.002f, .0007f, .006f), ivory);
            cueLever = Group(transform, "Cue lever", new Vector3(-.205f, .105f, .135f));
            Primitive(cueLever, "Cue lever handle", PrimitiveType.Cube, new Vector3(0, .011f, -.008f), new Vector3(.007f, .008f, .034f), steel);
            var platterSource = Find(model.transform, "Cylinder022");
            platter = Group(transform, "Motor platter bearing", new Vector3(SeatPosition.x, .0979f, SeatPosition.z));
            if (platterSource != null) platterSource.SetParent(platter, true);
            disc = Group(transform, "Loose vinyl record with spindle hole", TrayPosition);
            var ring = Annulus("Vinyl record / actual open centre", HoleRadius, RecordRadius, Thickness, 128);
            RenderMesh(disc, ring, black); disc.gameObject.AddComponent<MeshCollider>().sharedMesh = ring;
            var label = Group(disc, "Paper label with open centre", new Vector3(0, .0017f, 0)); RenderMesh(label, Annulus("Paper label", HoleRadius, .035f, .00035f, 96), ivory);
            for (int i = 0; i < 17; i++)
            { var groove = Group(disc, "Pressed groove " + i, new Vector3(0, .00151f, 0)); float r = .055f + i * .0058f; RenderMesh(groove, Annulus("Pressed groove", r, r + .00032f, .00012f, 96), black); }
            Primitive(label, "Label printed registration mark", PrimitiveType.Cube, new Vector3(.018f, .00031f, 0), new Vector3(.008f, .0002f, .003f), rubber);
            var tray = Group(transform, "Record sleeve on table", new Vector3(TrayPosition.x, .026f, TrayPosition.z));
            Primitive(tray, "Sleeve / paperboard", PrimitiveType.Cube, Vector3.zero, new Vector3(.335f, .003f, .335f), ivory);
            controls["disc"] = disc; controls["power"] = powerKnob; controls["volume"] = volumeKnob; controls["arm"] = grip; controls["needle"] = cueLever; controls["platter"] = platter; controls["tray"] = tray;
            foreach (var pair in controls) ControlShape(pair.Value);
            var surfaces = new List<Collider>();
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            { var shape = filter.GetComponent<MeshCollider>(); if (shape == null) shape = filter.gameObject.AddComponent<MeshCollider>(); shape.sharedMesh = filter.sharedMesh; surfaces.Add(shape); }
            foreach (var pair in controls) surfaces.AddRange(PartShapes(pair.Key)); Surfaces = surfaces.ToArray();
            placementGuide = Group(transform, "Place record here / illuminated rim", SeatPosition + Vector3.up * .007f);
            var guideMaterial = Surface("Placement rim / warm gold", new Color(.91f,.72f,.30f),0,.08f); guideMaterial.EnableKeyword("_EMISSION"); guideMaterial.SetColor("_EmissionColor",new Color(.55f,.34f,.07f));
            RenderMesh(placementGuide, Annulus("Placement target rim",.166f,.173f,.001f,128),guideMaterial); placementGuide.gameObject.SetActive(false);
            var lamp = Group(transform, "Record player inspection light", new Vector3(.08f, .57f, -.36f)); lamp.LookAt(transform.TransformPoint(new Vector3(0, .10f, 0)));
            InspectionLight = lamp.gameObject.AddComponent<Light>(); InspectionLight.type = LightType.Spot; InspectionLight.range = 2; InspectionLight.spotAngle = 78; InspectionLight.intensity = 1.4f; InspectionLight.color = new Color(1, .88f, .69f); InspectionLight.enabled = false;
            music = gameObject.AddComponent<AudioSource>(); music.clip = Resources.Load<AudioClip>("Audio/RecordPlayer/almost-new-kevin-macleod"); music.loop = true; music.playOnAwake = false; music.spatialBlend = 1; music.minDistance = .8f; music.maxDistance = 12; music.volume = 0;
            previousClock = TesterPresentationPause.Time(this); RenderRig();
        }
        public Transform Part(string part) => controls.TryGetValue(part, out var value) ? value : null;
        public Collider[] PartShapes(string part) => Part(part) == null ? new Collider[0] : Part(part).GetComponentsInChildren<Collider>();
        public void PickUpDisc() { PreviewDisc(disc.localPosition); RenderRig(); }
        public bool IsDiscDropTarget(Camera eye, Vector2 screenCenter, bool install)
        {
            var shape = ControlShape(Part(install ? "platter" : "tray")); var b = shape.bounds;
            Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;
            for(int i=0;i<8;i++){Vector2 p=eye.WorldToScreenPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
            float padding=Mathf.Max(14,Screen.height*.025f);
            return screenCenter.x>=min.x-padding&&screenCenter.x<=max.x+padding&&screenCenter.y>=min.y-padding&&screenCenter.y<=max.y+padding;
        }
        public static Collider ControlShape(Transform target)
        { if (target == null) return null; var mesh = target.GetComponent<MeshCollider>(); return mesh != null ? (Collider)mesh : MainBreakerMechanism.ControlShape(target, .003f); }
        public bool IsReady(string part)
        {
            if (!Application.isPlaying) return true;
            if (part == "volume" || part == "power") return !travelling && !discPreview;
            if (part == "disc" || part == "platter" || part == "tray") return !travelling && Mathf.Abs(arm-targetArm)<.002f && Mathf.Abs(cue-targetCue)<.002f && rpm < .5f;
            if (part == "arm") return IsSettled && cue < .002f;
            return IsSettled;
        }
        public void Apply(Dictionary<string, object> snapshot)
        {
            float nextPower = Endpoint((float)D.F(snapshot, "power")), nextVolume = (float)D.F(snapshot, "volume"), nextArm = Endpoint((float)D.F(snapshot, "arm")), nextCue = Endpoint((float)D.F(snapshot, "needle"));
            // The Host's spoken record is presented by the authored transcript. The ordinary music
            // recording must never play over it or suggest that this is the relaxation disc.
            bool nextHasPower = D.B(snapshot, "has_power"), nextPlaying = D.B(snapshot, "playing")&&D.S(snapshot,"story_source")!="host";
            bool nextSeated = D.F(snapshot, "disc") > .5f;
            // World/model refreshes are frequent; an unchanged snapshot must preserve the active gesture.
            if (known && nextPower == power && nextVolume == volume && nextArm == targetArm && nextCue == targetCue && nextHasPower == hasPower && nextPlaying == playing && nextSeated == seated) return;
            previousClock = TesterPresentationPause.Time(this);
            ClearPreview(); power = nextPower; volume = nextVolume; targetArm = nextArm; targetCue = nextCue; hasPower = nextHasPower; playing = nextPlaying;
            if (!known || !Application.isPlaying) { seated = nextSeated; disc.localPosition = seated ? SeatPosition : TrayPosition; arm = targetArm; cue = targetCue; rpm = !Application.isPlaying ? TargetRpm : 0; travelling = false; }
            else if (nextSeated != seated) Placement(nextSeated);
            known = true; RenderRig(); UpdateAudio(0);
        }
        public void Placement(bool placed)
        { previousClock = TesterPresentationPause.Time(this); seated = placed; discTarget = seated ? SeatPosition : TrayPosition; travelStart = disc.localPosition; travelTime = 0; travelling = Application.isPlaying; discPreview = false; if (!travelling) disc.localPosition = discTarget; }
        public void PreviewPart(string part, float value)
        {
            if (previewArm < 0 && previewCue < 0 && previewPower < 0 && previewVolume < 0) previousClock = TesterPresentationPause.Time(this); value = Mathf.Clamp01(value);
            if (part == "arm") previewArm = value; else if (part == "needle") previewCue = value; else if (part == "power") previewPower = value; else if (part == "volume") previewVolume = value;
            if (!Application.isPlaying) { arm = previewArm >= 0 ? previewArm : targetArm; cue = previewCue >= 0 ? previewCue : targetCue; RenderRig(); }
        }
        public void PreviewDisc(Vector3 local)
        {
            if (!discPreview) previousClock = TesterPresentationPause.Time(this); discPreview = true; travelling = false;
            // The hand carries the record above the raised arm, below the open lid.
            discTarget = new Vector3(Mathf.Clamp(local.x, SeatPosition.x, TrayPosition.x), TravelHeight, Mathf.Clamp(local.z, -.035f, .025f));
            if (!Application.isPlaying) disc.localPosition = discTarget;
        }
        void ClearPreview() { previewArm = previewCue = previewPower = previewVolume = -1; discPreview = false; }
        public void CancelPreview()
        { bool returningDisc = discPreview; ClearPreview(); if (returningDisc) Placement(seated); RenderRig(); }
        public void SetAudioGain(float master, float musicVolume) { masterGain = Mathf.Clamp01(master); musicGain = Mathf.Clamp01(musicVolume); if(masterGain==0||musicGain==0)music.volume=0; }
        void Update()
        { if (TesterPresentationPause.IsPaused(this)) { if (music.isPlaying) music.Pause(); return; } float now = TesterPresentationPause.Time(this); float dt = Mathf.Clamp(now - previousClock, 0, .05f); previousClock = now; Preview(dt); }
        public void Preview(float unscaledSeconds)
        {
            float dt = Mathf.Clamp(unscaledSeconds, 0, .05f), a = previewArm >= 0 ? previewArm : targetArm, c = previewCue >= 0 ? previewCue : targetCue;
            arm = Mathf.MoveTowards(arm, a, dt * 1.45f); cue = Mathf.MoveTowards(cue, c, dt * 1.15f); rpm = Mathf.MoveTowards(rpm, TargetRpm, dt * 30);
            if (travelling) { travelTime = Mathf.Min(1, travelTime + dt / 1.15f); disc.localPosition = Travel(travelStart, discTarget, travelTime); travelling = travelTime < 1; }
            else if (discPreview)
            {
                Vector3 first = disc.localPosition.y < TravelHeight - .0001f ? new Vector3(disc.localPosition.x, TravelHeight, disc.localPosition.z) : discTarget;
                disc.localPosition = Vector3.MoveTowards(disc.localPosition, first, dt * .8f);
            }
            rotation = Mathf.Repeat(rotation + rpm * 6 * dt, 360); platter.localRotation = Quaternion.Euler(0, rotation, 0); if (seated && !travelling && !discPreview) disc.localRotation = Quaternion.Euler(0, rotation, 0);
            RenderRig(); UpdateAudio(dt);
        }
        void RenderRig()
        {
            if(placementGuide!=null){placementGuide.gameObject.SetActive(discPreview);placementGuide.localPosition=(seated?TrayPosition:SeatPosition)+Vector3.up*.007f;}
            armYaw.localRotation = Quaternion.Euler(0, -11 * arm, 0); armLift.localRotation = Quaternion.Euler(6.5f * (1 - cue), 0, 0);
            cueLever.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-20, 32, previewCue >= 0 ? previewCue : cue));
            powerKnob.localRotation = Quaternion.Euler(0, -65 * (previewPower >= 0 ? previewPower : power), 0); volumeKnob.localRotation = Quaternion.Euler(0, -270 * (previewVolume >= 0 ? previewVolume : volume), 0);
        }
        void UpdateAudio(float dt)
        {
            bool contact = seated && !travelling && !discPreview && cue > .995f && arm > .995f && rpm > 30 && hasPower && playing;
            float gain = contact ? volume * masterGain * musicGain * .72f : 0;
            music.volume = dt <= 0 ? gain : Mathf.MoveTowards(music.volume, gain, dt * .8f);
            if (contact && music.clip != null && Application.isPlaying && !music.isPlaying) { music.UnPause(); if (!music.isPlaying) music.Play(); }
            else if (!contact && music.volume < .001f && music.isPlaying) music.Pause();
        }
        static Vector3 Travel(Vector3 from, Vector3 to, float t)
        {
            var upFrom = new Vector3(from.x, TravelHeight, from.z); var upTo = new Vector3(to.x, TravelHeight, to.z);
            if (t < .26f) return Vector3.Lerp(from, upFrom, Smooth(t / .26f));
            if (t < .74f) return Vector3.Lerp(upFrom, upTo, Smooth((t - .26f) / .48f));
            return Vector3.Lerp(upTo, to, Smooth((t - .74f) / .26f));
        }
        static float Smooth(float t) => t * t * (3 - 2 * t);
        static float Endpoint(float value)=>value>=.95f?1:value<=.05f?0:value;
        public bool CheckEnvironmentClearance()
        {
            var world=GetComponentInParent<CorridorWorld>(); if(world==null)return false;
            var bounds=new Bounds(transform.position,Vector3.zero);foreach(var renderer in GetComponentsInChildren<MeshRenderer>())if(!renderer.name.StartsWith("Object contour"))bounds.Encapsulate(renderer.bounds);
            foreach(var pair in world.Points){if(pair.Key=="music"||pair.Value==null)continue;foreach(var shape in pair.Value.GetComponentsInChildren<Collider>())if(shape.enabled&&bounds.Intersects(shape.bounds))return false;}
            // Keep the entire table in front of the wall panelling and its feet on the floorboards.
            return bounds.max.x<1.43f&&bounds.min.y<=.012f&&bounds.min.y>=0;
        }
        public bool CheckClearances()
        {
            if (disc == null || armLift == null || disc.GetComponent<MeshCollider>() == null) return false;
            float top = SeatPosition.y + Thickness * .5f;
            // Sample the actual imported moving vertices, including cartridge, throughout the raised sweep.
            for (int sample = 0; sample <= 100; sample++)
            {
                var matrix = Matrix4x4.TRS(ArmPivot, Quaternion.Euler(0, -11f * sample / 100, 0), Vector3.one) * Matrix4x4.Rotate(Quaternion.Euler(6.5f, 0, 0));
                foreach (var filter in armLift.GetComponentsInChildren<MeshFilter>())
                {
                    if (filter.name.StartsWith("Object contour")) continue;
                    var relative = armLift.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                    foreach (var vertex in filter.sharedMesh.vertices)
                    { Vector3 p = matrix.MultiplyPoint3x4(relative.MultiplyPoint3x4(vertex)); if (Radial(p, SeatPosition) < RecordRadius && p.y < top + .002f) return false; }
                }
            }
            // Spindle is inside the real annulus hole, and the record bottom stays above the platter.
            var spindle = Find(transform, "Cylinder028"); if (spindle == null) return false;
            var sf = spindle.GetComponent<MeshFilter>(); var sm = transform.worldToLocalMatrix * spindle.localToWorldMatrix;
            foreach (var v in sf.sharedMesh.vertices) if (Radial(sm.MultiplyPoint3x4(v), SeatPosition) > HoleRadius - .00045f) return false;
            for (int direction = 0; direction < 2; direction++) for (int sample = 0; sample <= 120; sample++)
            {
                Vector3 p = Travel(direction == 0 ? TrayPosition : SeatPosition, direction == 0 ? SeatPosition : TrayPosition, sample / 120f);
                bool overBody = p.x - RecordRadius < .25f && p.x + RecordRadius > -.25f && p.z - RecordRadius < .2131f && p.z + RecordRadius > -.2131f;
                if (overBody && p.y - Thickness * .5f < .10445f) return false;
                // Central transport corridor remains in front of the leaning open lid.
                if (p.y > .17f && p.z + RecordRadius > .190f) return false;
            }
            // The drag path first lifts in place. It only crosses the body once fully raised.
            foreach (Vector3 start in new[] { TrayPosition, SeatPosition }) for (int i = 0; i <= 100; i++)
            { var p = Vector3.Lerp(start, new Vector3(start.x, TravelHeight, start.z), i / 100f); if (p.x - RecordRadius < .25f && p.y - Thickness * .5f < .10445f) return false; }
            Vector3 contactPoint = ArmPivot + Quaternion.Euler(0, -11, 0) * (StylusHome - ArmPivot);
            return Radial(contactPoint, SeatPosition) < RecordRadius && contactPoint.y >= top && contactPoint.y - top < .0006f;
        }
        static float Radial(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
        Material Surface(string name, Color color, float metal, float gloss)
        { var m = new Material(Shader.Find("Standard")) { name = name, color = color }; m.SetFloat("_Metallic", metal); m.SetFloat("_Glossiness", gloss); materials.Add(m); return m; }
        static Transform Group(Transform parent, string name, Vector3 local)
        { var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = local; t.gameObject.layer = parent.gameObject.layer; return t; }
        static Transform Find(Transform root, string name)
        { foreach (var t in root.GetComponentsInChildren<Transform>()) if (t.name == name) return t; return null; }
        static void Reparent(Transform root, string name, Transform parent) { var t = Find(root, name); if (t != null) t.SetParent(parent, true); }
        static GameObject Primitive(Transform parent, string name, PrimitiveType kind, Vector3 p, Vector3 scale, Material material)
        { var g = GameObject.CreatePrimitive(kind); g.name = name; g.transform.SetParent(parent, false); g.transform.localPosition = p; g.transform.localScale = scale; g.GetComponent<Renderer>().sharedMaterial = material; RoomStage.Dispose(g.GetComponent<Collider>()); return g; }
        static void RenderMesh(Transform target, Mesh mesh, Material material) { target.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; target.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material; }
        Mesh Annulus(string name, float inner, float outer, float depth, int segments)
        {
            var vertices = new List<Vector3>(); var uv = new List<Vector2>(); var indices = new List<int>();
            Action<Vector3, Vector3, Vector3, Vector3> quad = (a, b, c, d) => { int i = vertices.Count; vertices.AddRange(new[] { a, b, c, d }); uv.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }); indices.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); };
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments, b = (i + 1) * Mathf.PI * 2 / segments;
                Vector3 ia = new Vector3(Mathf.Cos(a) * inner, 0, Mathf.Sin(a) * inner), ib = new Vector3(Mathf.Cos(b) * inner, 0, Mathf.Sin(b) * inner), oa = new Vector3(Mathf.Cos(a) * outer, 0, Mathf.Sin(a) * outer), ob = new Vector3(Mathf.Cos(b) * outer, 0, Mathf.Sin(b) * outer), y = Vector3.up * depth * .5f;
                quad(ia + y, ib + y, ob + y, oa + y); quad(oa - y, ob - y, ib - y, ia - y); quad(oa + y, ob + y, ob - y, oa - y); quad(ib + y, ia + y, ia - y, ib - y);
            }
            var mesh = new Mesh { name = name }; mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(indices, 0); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds(); meshes.Add(mesh); return mesh;
        }
        void OnDestroy() { foreach (var mesh in meshes) RoomStage.Dispose(mesh); foreach (var material in materials) RoomStage.Dispose(material); }
    }
}
