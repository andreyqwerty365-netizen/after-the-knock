using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AfterTheKnock.EditorTools
{
    public static class TesterStorySmoke
    {
        static int checks;
        static void Need(bool ok, string message)
        { checks++; if (!ok) throw new InvalidOperationException("TESTER_STORY_SMOKE_FAIL: " + message); }
        static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static object Call(ShelterView view, string name, params object[] args)
            => typeof(ShelterView).GetMethods(Hidden | BindingFlags.Public).Single(m => m.Name == name && m.GetParameters().Length == args.Length).Invoke(view, args);
        public static void Run()
        {
            GameObject root = null;
            float previousVolume = AudioListener.volume;
            AudioListener.volume = 0;
            checks = 0;
            try
            {
                Need(typeof(ShelterView).GetMethod("OpenTesterStory", Hidden) != null, "direct story entry API exists");
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                root = new GameObject("Direct tester story smoke");
                root.AddComponent<TesterBuildMarker>();
                var view = root.AddComponent<ShelterView>();
                Call(view, "Start");
                var scenarios = (Dictionary<string, string>)typeof(ShelterView).GetField("testerStoryScenarios", Hidden).GetValue(view);
                var panels = (Dictionary<string, string>)typeof(ShelterView).GetField("testerStoryPanels", Hidden).GetValue(view);
                foreach (string family in new[] { "medicine", "rations", "fuel", "map", "toolbox", "radio", "alarm", "record", "temperature", "mirror", "rats", "window", "neighbor", "peephole", "prayer", "bolt", "water", "pump", "hatch" })
                    Need(scenarios.Keys.Any(id => id == "story_" + family || id.StartsWith("story_" + family + "_", StringComparison.Ordinal)), "catalog includes " + family);
                Need(scenarios.Count == panels.Count, "each story entry declares its exact production panel");
                var failures = new List<string>();
                foreach (string id in scenarios.Keys)
                {
                    try
                    {
                        view.LaunchTesterScenario("latest", id);
                        Need(view.TesterCurrentPanel == panels[id], id + " opens exact production panel " + panels[id] + ", got " + view.TesterCurrentPanel);
                        var flags = D.Map(D.Get(view.Model.State, "flags"));
                        Need(D.B(flags, Gate(id)), id + " enables its actual story gate");
                        Need(!flags.Any(pair => pair.Key.StartsWith("story_", StringComparison.Ordinal) && pair.Key.EndsWith("_flow", StringComparison.Ordinal) && pair.Key != Gate(id) && D.B(flags, pair.Key)), id + " enables only its target story");
                        Need(D.S(view.Model.State, "ending") == "", id + " leaves the story unfinished");
                        Need(D.List(D.Get(view.Model.Content, "events")).Count > 0, id + " preserves production event definitions");
                        Unfinished(view, id);
                    }
                    catch (Exception error) { failures.Add(id + ": " + error.GetBaseException().Message); }
                }
                Need(failures.Count == 0, string.Join("\n", failures));
                Debug.Log("TESTER_STORY_SMOKE_OK: " + checks + " checks; " + scenarios.Count + " direct unfinished production episodes");
            }
            finally { if (root != null) UnityEngine.Object.DestroyImmediate(root); AudioListener.volume = previousVolume; }
        }
        static string Gate(string id)
        {
            string family = id.Substring("story_".Length).Split('_')[0];
            return family == "medicine" || family == "map" ? "story_item_flow" : family == "rations" || family == "fuel" || family == "toolbox" ? "night_preparation_flow" : "story_" + family + "_flow";
        }
        static void Unfinished(ShelterView view, string id)
        {
            var flags = D.Map(D.Get(view.Model.State, "flags"));
            if (id == "story_medicine") Need(D.I(view.Model.MedicineCabinetSnapshot(), "selected", -1) == -1 && !D.B(flags, "story_items_medicine_used"), "medicine is still unselected and unused");
            else if (id == "story_map") Need(!D.B(flags, "story_items_map_upper_trail") && !D.B(flags, "story_items_map_unchecked_supports"), "both map notes await the player");
            else if (id.StartsWith("story_radio_", StringComparison.Ordinal)) Need(D.F(view.Model.InteractionSnapshot(), "stability") == 0 && D.S(view.Model.InteractionSnapshot(), "story_episode") == (id == "story_radio_arrival" ? "opening_contact" : "bunker_windows"), "radio opens the requested unreceived story episode");
            else if (id.StartsWith("story_alarm_", StringComparison.Ordinal)) Need(D.I(view.Model.AlarmClockSnapshot(), "target_minute") == (id == "story_alarm_day" ? 980 : 480) && !D.B(view.Model.AlarmClockSnapshot(), "ready"), "clock starts unprepared for its distinct authored wake time");
            else if (id == "story_record_dispute") Need(D.S(view.Model.MainlineSnapshot(), "id") == "recording_dispute" && D.List(D.Get(view.Model.MainlineSnapshot(), "actions")).Select(D.Map).Select(a => D.S(a, "id")).SequenceEqual(new[] { "cling_to_recording", "agree_to_check_source" }), "original recording dispute retains both undecided alternatives");
            else if (id == "story_peephole_host") Need(D.S(view.Model.PeepholeObservationSnapshot(), "kind") == "host" && !D.B(view.Model.PeepholeObservationSnapshot(), "fresh"), "authored host awaits an actual new observation");
            else if (id.EndsWith("_returning", StringComparison.Ordinal)) Need(!view.Model.MainlineEnabled && view.Model.ReturningEncounter().Count > 0 && D.S(view.Model.PeepholeObservationSnapshot(), "kind") == "returning" && !D.B(view.Model.PeepholeObservationSnapshot(), "fresh"), "actual unadmitted shelter-campaign return awaits inspection");
            else if (id.StartsWith("story_rats_", StringComparison.Ordinal)) Need(!D.B(view.Model.RatsSnapshot(), "has_observation"), "rat observation awaits the player");
            else if (id.StartsWith("story_window_", StringComparison.Ordinal)) Need(!D.B(view.Model.WindowObservationSnapshot(), "has_observation"), "window observation awaits the player");
            else if (id.StartsWith("story_neighbor_", StringComparison.Ordinal)) Need(!D.B(view.Model.NeighborObservationSnapshot(), "has_observation"), "neighbor observation awaits the player");
            else if (id.StartsWith("story_prayer_", StringComparison.Ordinal)) Need(D.I(view.Model.PrayerBookSnapshot(), "pages_read") == 0 && !D.B(view.Model.PrayerBookSnapshot(), "ready"), "prayer pages await the player");
            else if (id == "story_water") Need(!D.B(view.Model.StoryWaterSnapshot(), "ready") && !D.B(view.Model.StoryWaterSnapshot(), "done"), "water is unprepared");
            else if (id == "story_pump") Need(D.I(view.Model.StoryPumpSnapshot(), "strokes") == 0 && !D.B(view.Model.StoryPumpSnapshot(), "done"), "pump strokes await the player");
            else if (id.StartsWith("story_hatch_", StringComparison.Ordinal)) Need(!D.B(view.Model.StoryHatchSnapshot(), "ready"), "hatch observation awaits the player");
        }
    }
}
