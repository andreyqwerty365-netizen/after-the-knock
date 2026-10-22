using System;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed partial class RoomStage
    {
        RoomObjectTarget roomMedicineCabinet;
        MedicineCabinetMechanism roomMedicineDisplay;

        public void ConfigureMedicineCabinet(Action open, Font font, System.Collections.Generic.Dictionary<string,object> stock=null)
        {
            if (RoomId != "infirmary") return;
            if (roomMedicineCabinet != null) { roomMedicineCabinet.Activate = open; roomMedicineDisplay.SetStockLayout(D.I(stock,"target_index",0)); return; }
            var previous = ObjectTarget("Лекарства");
            if (previous == null) throw new InvalidOperationException("Register the infirmary medicine hotspot before replacing its display.");
            if (font == null) throw new ArgumentNullException(nameof(font));
            Bounds original = previous.Bounds;
            var display = MedicineCabinetMechanism.InstallDisplay(transform, font);
            display.SetStockLayout(D.I(stock,"target_index",0));
            try
            {
                var root = display.transform;
                root.localRotation = Quaternion.identity;
                root.localScale = Vector3.one;
                var anchor = new Vector3(original.center.x, original.min.y + .5f, original.center.z);
                root.position = anchor;
                foreach (var node in root.GetComponentsInChildren<Transform>(true)) node.gameObject.layer = StageLayer;
                Bounds shown = MedicineCabinetVisualBounds(root);
                // Uniform fitting preserves the ready bottles and the clinical cabinet proportions.
                float extentX = Mathf.Max(Mathf.Abs(shown.min.x - anchor.x), Mathf.Abs(shown.max.x - anchor.x));
                float extentZ = Mathf.Max(Mathf.Abs(shown.min.z - anchor.z), Mathf.Abs(shown.max.z - anchor.z));
                float scale = Mathf.Min(1, original.extents.x / Mathf.Max(.0001f, extentX), original.extents.z / Mathf.Max(.0001f, extentZ));
                if (scale <= 0) throw new InvalidOperationException("The original medicine display has no usable footprint.");
                root.localScale = Vector3.one * scale;
                shown = MedicineCabinetVisualBounds(root);
                root.position += Vector3.up * (original.min.y - shown.min.y);
                shown = MedicineCabinetVisualBounds(root);
                const float tolerance = .001f;
                if (shown.min.x < original.min.x - tolerance || shown.max.x > original.max.x + tolerance ||
                    shown.min.z < original.min.z - tolerance || shown.max.z > original.max.z + tolerance ||
                    Mathf.Abs(shown.min.y - original.min.y) > tolerance)
                    throw new InvalidOperationException("Clinical cabinet escaped the original medicine display footprint.");
                var target = root.gameObject.AddComponent<RoomObjectTarget>();
                target.Label = "Лекарства";
                target.Activate = open;
                target.Bounds = shown;
                target.Contour = display.InstallContour(root, .008f);
                previous.SetHover(false);
                // The original imported museum case is a single mesh with no child props.
                // Only its owning object is disabled; other registered room targets stay active.
                previous.gameObject.SetActive(false);
                roomMedicineCabinet = target;
                roomMedicineDisplay = display;
                objectTargets["Лекарства"] = target;
                Physics.SyncTransforms();
                InvalidatePicking();
                Debug.Log("ROOM_MEDICINE_CABINET_OK original=" + original + " replacement=" + shown + " uniformScale=" + scale.ToString("F5"));
            }
            catch
            {
                Dispose(display.gameObject);
                throw;
            }
        }

        static Bounds MedicineCabinetVisualBounds(Transform root)
        {
            bool first = true; Bounds result = default;
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.enabled || renderer.GetComponent<TextMesh>() != null || renderer.name.StartsWith("Object contour", StringComparison.Ordinal)) continue;
                if (first) { result = renderer.bounds; first = false; } else result.Encapsulate(renderer.bounds);
            }
            if (first) throw new InvalidOperationException("Clinical medicine cabinet has no visible geometry.");
            return result;
        }
    }
}
