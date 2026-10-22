using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        IEnumerator CaptureCharacterModels(string dir)
        {
            Directory.CreateDirectory(dir);
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(1);
            BeginGame();
            foreach (string id in new[] { "nina", "mark", "stranger", "lev" })
            {
                ReturnToCorridor();
                Model.NewGame();
                foreach (var entry in List(Get(Model.Content, "events")))
                    Map(Get(Model.State, "flags"))["event_" + Str(Map(entry), "id")] = true;
                DiagnosticTime(2, 1260);
                Model.State["visitor"] = id;
                Map(Get(Model.State, "flags"))["visitor_until"] = AfterTheKnock.C.Now(Model.State) + 180;
                Refresh();
                SelectObject("door");
                yield return new WaitForSecondsRealtime(.5f);
                CompleteTyping();
                yield return null;
                yield return null;
                yield return new WaitForEndOfFrame();
                yield return new WaitForSecondsRealtime(.3f);
                CaptureBasementFrame(Path.Combine(dir, id + "_before_admission.png"));
                yield return new WaitForEndOfFrame();
                if (!CaptureCheck(CaptureClick(CaptureButton("Choice: Впустить")?.gameObject), "admit " + id + " with actual pointer")) yield break;
                yield return new WaitForSecondsRealtime(.7f);
                if (!CaptureCheck(Str(Npc(id), "status") == "resident", "visitor admitted " + id)) yield break;
                string room = Str(Npc(id), "location");
                Model.State["minute"] = 720;
                OpenRoom(room);
                yield return new WaitForSecondsRealtime(.7f);
                var resident = roomStage.GetComponentsInChildren<RoomResident>().Single(r => r.Id == id);
                if (!CaptureCheck(resident.GetComponentsInChildren<SpriteRenderer>().Length == 0 && resident.GetComponentsInChildren<MeshFilter>().Length > 0, "actual 3D resident " + id)) yield break;
                CaptureBasementFrame(Path.Combine(dir, id + "_" + room + ".png"));
                yield return new WaitForEndOfFrame();
                if (!CaptureCheck(CaptureClick(CaptureNode("Resident in room: " + id)), "3D resident remains clickable " + id)) yield break;
                yield return null;
                if (!CaptureCheck(FocusId == "npc:" + id, "correct conversation identity " + id)) yield break;
                CloseModal();
                if (id == "nina")
                {
                    Model.State["minute"] = 1260;
                    roomStage.SetState(Model.State);
                    yield return new WaitForSecondsRealtime(.3f);
                    CaptureBasementFrame(Path.Combine(dir, "nina_infirmary_night.png"));
                }
            }
            ReturnToCorridor();
            Model.NewGame();
            Model.State["minute"] = 720;
            OpenRoom("bedroom");
            yield return new WaitForSecondsRealtime(.5f);
            var vera = roomStage.GetComponentsInChildren<RoomResident>().Single(r => r.Id == "vera");
            if (!CaptureCheck(vera.GetComponentsInChildren<SpriteRenderer>().Length == 0 && vera.GetComponentsInChildren<MeshFilter>().Length > 0, "Vera uses supplied 3D model")) yield break;
            CaptureBasementFrame(Path.Combine(dir, "vera_bedroom.png"));
            yield return new WaitForEndOfFrame();
            ReturnToCorridor();
            RestoreCapturePreferences();
            Debug.Log("CHARACTER_MODEL_PLAYER_OK: actual admissions; 5 room models; clickable conversations; day and night nurse renders");
            Application.Quit(0);
        }
    }
}
