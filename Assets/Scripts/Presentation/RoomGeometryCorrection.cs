using System;
using UnityEngine;

namespace AfterTheKnock
{
    public static class RoomGeometryCorrection
    {
        public static void Install(GameObject model, string room)
        {
            if (model == null) return;
            if (room == "bedroom") { SupportBedsideLamp(model); return; }
            if (room != "storage") return;
            foreach (var child in model.GetComponentsInChildren<Transform>(true))
                if (child.name.Replace('_', ' ').StartsWith("Isolation cloth partition", StringComparison.Ordinal))
                    child.gameObject.SetActive(false);
        }

        static void SupportBedsideLamp(GameObject model)
        {
            var lamps = new System.Collections.Generic.List<Renderer>();
            Bounds lamp = default, cabinet = default; bool foundLamp = false, foundCabinet = false;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                string name = renderer.name.Replace('_',' ');
                if (name.StartsWith("Bedroom ribbed bedside lamp", StringComparison.Ordinal))
                { lamps.Add(renderer); if (!foundLamp) lamp = renderer.bounds; else lamp.Encapsulate(renderer.bounds); foundLamp = true; }
                if (name.StartsWith("Bedroom communal carved cabinet", StringComparison.Ordinal))
                { if (!foundCabinet) cabinet = renderer.bounds; else cabinet.Encapsulate(renderer.bounds); foundCabinet = true; }
            }
            if (!foundLamp || !foundCabinet) return;
            var offset = new Vector3(cabinet.center.x-lamp.center.x,cabinet.max.y-lamp.min.y+.003f,cabinet.center.z-lamp.center.z);
            foreach (var renderer in lamps) renderer.transform.position += offset;
        }

        static void KitchenTimberFloor(GameObject model)
        {
            if (model.transform.Find("FLOOR kitchen timber decking") != null) return;
            Bounds footprint = default;
            Material timber = null;
            bool found = false;
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.name.Replace('_', ' ').StartsWith("FLOOR kitchen", StringComparison.Ordinal)) continue;
                if (!found) { footprint = renderer.bounds; timber = renderer.sharedMaterial; found = true; }
                else footprint.Encapsulate(renderer.bounds);
                renderer.gameObject.SetActive(false);
            }
            if (!found) return;
            // The source contains 49,280 vertices of separately bevelled checker
            // tiles. Replacing its material retains those square seams. A single
            // level timber deck instead receives the already assigned Poly Haven
            // floorboards texture and supports the original furniture at its feet.
            var deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = "FLOOR kitchen timber decking";
            deck.transform.SetParent(model.transform, true);
            deck.transform.position = footprint.center;
            deck.transform.rotation = Quaternion.identity;
            deck.transform.localScale = footprint.size;
            deck.GetComponent<MeshRenderer>().sharedMaterial = timber;
        }
    }
}
