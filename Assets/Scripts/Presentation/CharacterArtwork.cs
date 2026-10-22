using UnityEngine;

namespace AfterTheKnock
{
    public static class CharacterArtwork
    {
        public static string VisualId(string id)
        {
            switch(id){case "denis":return "roman";case "mikhail":return "ilya";case "olga":return "anya";case "sergey":return "grigory";case "raisa":return "tamara";case "viktor":return "arkady";default:return id;}
        }
        public static string DoorPath(string id, string mood = "neutral")
        {
            id=VisualId(id);
            if (id == "host") return HostPosePath(1);
            string original = "Art/Characters/Door/" + id;
            string reply = original + "_alert";
            return mood == "alert" && Resources.Load<Texture2D>(reply) != null ? reply : original;
        }
        public static string RoomPath(string id, string mood = "neutral")
        {
            id=VisualId(id);
            string original = "Art/Characters/Room/" + id;
            string alert = original + "_alert";
            return mood == "alert" && Resources.Load<Texture2D>(alert) != null ? alert : original;
        }

        public static bool IsHost(string id) => string.Equals(id, "host", System.StringComparison.OrdinalIgnoreCase);
        public static float RoomHeight(string id)
        {
            switch(id){case "asya":return .72f;case "anya":case "vera":case "efim":return .92f;case "savva":return .95f;case "arkady":case "roman":case "pavel":return 1.06f;default:return 1f;}
        }

        public static string HostPosePath(int pose)
        {
            pose = Mathf.Clamp(pose, 1, 8);
            return "Art/Characters/Door/host_" + pose.ToString("00");
        }

        /// <summary>Maps conversation threat [0,1] to the eight supplied arrival poses.</summary>
        public static int HostPoseForThreat(float threat)
        {
            if (threat < .14f) return 1; // formal arrival
            if (threat < .29f) return 3; // faint, polite smile
            if (threat < .43f) return 6; // curious head tilt
            if (threat < .58f) return 5; // offered hand
            if (threat < .72f) return 4; // measured lean toward the peephole
            if (threat < .86f) return 7; // unsettling grin
            if (threat < .96f) return 2; // very close, cold stare
            return 8; // stillness with hands hidden behind the back
        }

        /// <summary>
        /// Source-space peephole framing: uniform sample scale, then X/Y UV offset.
        /// Scales above one show more of the prepared porch composition around the person.
        /// The common vertical offset keeps faces near the existing eye line while bringing
        /// the lower figure upward into the lens. Unknown/future archive IDs use the neutral frame.
        /// </summary>
        public static Vector4 DoorFrame(string id)
        {
            switch ((id ?? "").ToLowerInvariant())
            {
                case "vera": return new Vector4(1.14f, 0f, -.024f, 0f);
                case "lev": return new Vector4(1.11f, 0f, -.022f, 0f);
                case "nina": return new Vector4(1.13f, 0f, -.023f, 0f);
                case "mark": return new Vector4(1.12f, 0f, -.022f, 0f);
                case "stranger": return new Vector4(1.08f, 0f, -.018f, 0f);
                case "arkady": return new Vector4(1.05f, 0f, -.012f, 0f); // tall
                case "asya": return new Vector4(1.19f, 0f, -.030f, 0f); // child, head lower in aperture
                case "tamara": return new Vector4(1.12f, 0f, -.021f, 0f); // stocky, medium height
                case "savva": return new Vector4(1.17f, 0f, -.028f, 0f); // bent older priest
                case "pavel": return new Vector4(1.05f, 0f, -.012f, 0f); // tall
                case "efim": return new Vector4(1.16f, 0f, -.027f, 0f); // bent older man
                case "stepan": return new Vector4(1.10f, 0f, -.020f, 0f); // medium
                case "roman": return new Vector4(1.05f, 0f, -.012f, 0f); // tall
                case "ilya": return new Vector4(1.10f, 0f, -.020f, 0f); // medium
                case "anya": return new Vector4(1.13f, 0f, -.023f, 0f); // below average
                case "grigory": return new Vector4(1.11f, 0f, -.021f, 0f); // stocky, medium height
                case "host": return new Vector4(1.08f, 0f, -.018f, 0f);
                default:
                    if (id != null && (id.IndexOf("child", System.StringComparison.OrdinalIgnoreCase) >= 0 || id.IndexOf("student", System.StringComparison.OrdinalIgnoreCase) >= 0 || id.IndexOf("young", System.StringComparison.OrdinalIgnoreCase) >= 0))
                        return new Vector4(1.17f, 0f, -.028f, 0f);
                    if (id != null && (id.IndexOf("old", System.StringComparison.OrdinalIgnoreCase) >= 0 || id.IndexOf("pilgrim", System.StringComparison.OrdinalIgnoreCase) >= 0))
                        return new Vector4(1.12f, 0f, -.022f, 0f);
                    return new Vector4(1f, 0f, 0f, 0f);
            }
        }
    }
}
