using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed class PeepholeLens : MonoBehaviour
    {
        public float DistortionStrength { get; private set; } = .095f;
        public float EdgeBlur { get; private set; } = 2.2f;
        public float MotionAmount { get; private set; }
        public float CharacterScale { get; private set; } = 1f;
        public Vector2 CharacterOffset { get; private set; }
        public bool IsActive => target != null && lensMaterial != null && target.material == lensMaterial && lensMaterial.shader != null && lensMaterial.shader.isSupported;
        Image target;
        Material lensMaterial;
        readonly Vector4 viewport = new Vector4(.035f, .06f, .58f, .95f);

        public void Configure(Image image, string characterId = null)
        {
            target = image;
            var shader = Resources.Load<Shader>("Shaders/Peephole");
            if (shader == null) throw new System.InvalidOperationException("Missing peephole shader");
            lensMaterial = new Material(shader) { name = "Door peephole optics" };
            image.material = lensMaterial;
            image.preserveAspect = false;
            image.color = Color.white;
            lensMaterial.SetFloat("_Strength", DistortionStrength);
            lensMaterial.SetFloat("_EdgeBlur", EdgeBlur);
            lensMaterial.SetVector("_Viewport", viewport);
            if (string.IsNullOrEmpty(characterId))
            {
                var scene = GetComponentInParent<ExteriorSceneView>();
                if (scene != null && scene.ViewId == "door") characterId = scene.VisitorId;
            }
            Vector4 frame = CharacterArtwork.DoorFrame(characterId);
            CharacterScale = Mathf.Max(1f, frame.x);
            CharacterOffset = new Vector2(frame.y, frame.z);
            lensMaterial.SetVector("_Frame", frame);
            UpdateGeometry();
        }
        void UpdateGeometry()
        {
            if (target == null || lensMaterial == null) return;
            var rect = target.rectTransform.rect;
            lensMaterial.SetFloat("_LensAspect", Mathf.Max(.1f, rect.width * (viewport.z - viewport.x) / Mathf.Max(1, rect.height * (viewport.w - viewport.y))));
            if (target.sprite != null) lensMaterial.SetFloat("_SourceAspect", target.sprite.rect.width / target.sprite.rect.height);
        }
        void OnRectTransformDimensionsChange() { UpdateGeometry(); }
        void Update()
        {
            if (lensMaterial == null) return;
            UpdateGeometry();
            float t = TesterPresentationPause.Time(this);
            var offset = new Vector2(Mathf.Sin(t * .68f) * .0011f, Mathf.Sin(t * 1.17f) * .0014f)*GamePreferences.MotionScale;
            lensMaterial.SetVector("_EyeOffset", new Vector4(offset.x, offset.y, 0, 0));
            MotionAmount = offset.magnitude;
        }
        void OnDestroy()
        {
            if (lensMaterial == null) return;
            if (Application.isPlaying) Destroy(lensMaterial); else DestroyImmediate(lensMaterial);
        }
    }
}
