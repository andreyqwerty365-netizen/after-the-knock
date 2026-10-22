#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AfterTheKnock
{
    public static class RoomCharacterIntegrationSmoke
    {
        public static void Run()
        {
            GameObject root = null;
            var preferences = GamePreferences.Capture();
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                root = new GameObject("Admitted character model acceptance");
                var view = root.AddComponent<ShelterView>();
                root.SendMessage("Start");
                view.BeginGame();
                view.Model.State["minute"] = 1200;
                foreach (var entry in D.List(D.Get(view.Model.Content, "events")))
                    D.Map(D.Get(view.Model.State, "flags"))["event_" + D.S(D.Map(entry), "id")] = true;
                foreach (string id in new[] { "nina", "mark", "stranger", "lev" })
                {
                    view.Model.State["visitor"] = id;
                    D.Map(D.Get(view.Model.State, "flags"))["visitor_until"] = 999999;
                    var result = view.Model.Perform("door_admit", new Dictionary<string, object>());
                    Need(result.Ok, "can admit " + id + ": " + result.Message);
                }
                string save = ".runtime/character-model-integration.save.json";
                Need(view.Model.SaveGame(save), "can save admitted residents");
                view.Model.NewGame();
                Need(view.Model.LoadGame(save), "can load existing character identities");
                var expected = new Dictionary<string, string> {
                    { "vera", "KindlyWidow" }, { "nina", "KeykeeperNurse" },
                    { "mark", "HollowWayfarer" }, { "stranger", "MourningTailor" }, { "lev", "lev" }
                };
                foreach (var pair in expected)
                {
                    var npc = D.Map(D.Map(D.Get(view.Model.State, "npcs"))[pair.Key]);
                    Need(D.S(npc, "status") == "resident", "admission retained after loading: " + pair.Key);
                    npc["location"] = "infirmary";
                    view.OpenRoom("infirmary");
                    var stage = root.GetComponentInChildren<RoomStage>();
                    var resident = stage.GetComponentsInChildren<RoomResident>().Single(r => r.Id == pair.Key);
                    Need(resident.GetComponentsInChildren<SpriteRenderer>().Length == 0, "admitted " + pair.Key + " must use geometry instead of a 2D sprite");
                    Need(resident.GetComponentsInChildren<MeshFilter>().Length > 0, "has 3D mesh: " + pair.Key);
                    var motion = resident.GetComponentInChildren<RoomCharacterMotion>();
                    Need(motion != null && motion.name.StartsWith(pair.Value, StringComparison.Ordinal), "correct supplied character model: " + pair.Key);
                    Need(resident.GetComponent<BoxCollider>() != null, "3D resident keeps clickable collider: " + pair.Key);
                    view.ReturnToCorridor();
                }
                Debug.Log("ROOM_CHARACTER_INTEGRATION_OK: admitted residents use supplied 3D geometry after save/load");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
            finally { if (root != null) UnityEngine.Object.DestroyImmediate(root); GamePreferences.Restore(preferences); }
        }
        static void Need(bool value, string reason) { if (!value) throw new Exception("ROOM_CHARACTER_INTEGRATION_FAIL: " + reason); }
    }
}
#endif
