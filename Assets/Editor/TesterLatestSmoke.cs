using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UIEventSystem = UnityEngine.EventSystems.EventSystem;

namespace AfterTheKnock.EditorTools
{
    public static class TesterLatestSmoke
    {
        static int checks;
        static void Need(bool condition, string message)
        { checks++; if (!condition) throw new InvalidOperationException("TESTER_LATEST_SMOKE_FAIL: " + message); }
        static object Call(ShelterView view, string name, params object[] arguments)
            => typeof(ShelterView).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Single(m => m.Name == name && m.GetParameters().Length == arguments.Length).Invoke(view, arguments);
        static T Field<T>(ShelterView view, string name)
            => (T)typeof(ShelterView).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);
        static GameObject Modal(ShelterView view) => Field<GameObject>(view, "modalUI");
        static void Scenario(ShelterView view, string id, string panel)
        {
            view.LaunchTesterScenario("latest", id);
            Need(view.TesterCurrentPanel == panel, id + " opens the actual " + panel + " panel");
            Need(Field<string>(view, "testerLastCategory") == "latest" && Field<string>(view, "testerLastId") == id, "feedback and restart retain latest/" + id);
        }
        static void Wood(ShelterView view)
        {
            for (int pass = 0; pass < 3; pass++) { Canvas.ForceUpdateCanvases(); Call(view, "RefreshConversationTextFit"); }
            var panel = Modal(view).GetComponentsInChildren<DialogueWoodPanelGraphic>();
            Need(panel.Any(p => !p.Frame && p.mainTexture.width >= 128) && panel.Any(p => p.Frame), "current production wood surface and carved frame are present");
            var portrait = Modal(view).GetComponentsInChildren<Image>().FirstOrDefault(i => i.name == "Conversation illustration");
            Need(portrait != null && portrait.sprite != null && portrait.sprite.texture.width >= 256, "card uses the packaged large character portrait");
            Need(Modal(view).GetComponentsInChildren<ScrollRect>(true).Length == 0, "current conversation card has no obsolete scrolling panel");
        }
        public static void Run()
        {
            GameObject root = null;
            checks = 0;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                root = new GameObject("Latest tester smoke");
                root.AddComponent<TesterBuildMarker>();
                var view = root.AddComponent<ShelterView>();
                Call(view, "Start");
                if (UIEventSystem.current == null)
                    typeof(UIEventSystem).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UIEventSystem>(), null);

                // This fails before implementation on the actual unprepared breaker,
                // rather than on source text or a missing helper method.
                Scenario(view, "main_breaker", "main_breaker");
                var state = view.Model.MainBreakerSnapshot();
                Need(D.B(state, "enabled") && D.F(state, "cover") == 0 && D.F(state, "lever") == 0 && !D.B(state, "powered"), "closed breaker starts as a fresh physical circuit");
                var breaker = view.World.MainBreaker;
                Need(breaker != null && breaker.Cover != null && breaker.Lever != null && breaker.Cover != breaker.Lever && breaker.transform.position.y > BasementWorld.Floor + 1.5f, "actual mounted metal enclosure stands at the upper basement landing");
                Need(Modal(view).GetComponentsInChildren<MainBreakerPartInput>().Length == 2, "the actual cover and lever drag controls are active");
                Need(!(bool)Call(view, "BreakerPointerMove", "lever", 1f), "closed cover physically blocks the lever");
                Need((bool)Call(view, "BreakerPointerMove", "cover", 1f) && (bool)Call(view, "BreakerPointerMove", "lever", 1f), "real pointer gestures open the cover and connect the house");
                Need(FirstDaysSystem.PowerOn(view.Model.State), "physical lever supplies real house power");

                Scenario(view, "main_breaker_on", "main_breaker");
                Need(D.B(view.Model.MainBreakerSnapshot(), "powered") && D.F(view.Model.MainBreakerSnapshot(), "cover") == 1, "lit scenario has its real open enclosure and connected circuit");
                Scenario(view, "main_breaker_off", "main_breaker");
                Need(!FirstDaysSystem.PowerOn(view.Model.State) && D.B(D.Map(D.Get(view.Model.State, "flags")), "generator_started") && D.B(view.Model.MainBreakerSnapshot(), "first_on"), "manual off disconnects lighting while keeping the engine running");
                Scenario(view, "generator_failure", "exterior");
                Need(D.B(D.Map(D.Get(view.Model.State, "flags")), "main_breaker_inspection_failed") && D.S(view.Model.State, "visitor") == "lev" && !FirstDaysSystem.PowerOn(view.Model.State), "actual inspection outage brings Lev to the door");
                Need(Modal(view).GetComponentsInChildren<Button>().Any(b => b.name.StartsWith("Door question:", StringComparison.Ordinal)), "outage exposes real guide questions");
                Scenario(view, "toolbox", "toolbox");
                Need(!D.B(D.Map(D.Get(view.Model.State, "flags")), "generator_wrench_owned") && Modal(view).GetComponentsInChildren<ToolboxPartInput>().Length > 0, "current toolbox presents the actual uncollected wrench");

                Scenario(view, "cistern", "cistern");
                var cisternState = view.Model.CisternInspectionSnapshot();
                Need(D.B(cisternState, "enabled") && D.F(cisternState, "lid") == 0 && D.F(cisternState, "progress") == 0 && !D.B(cisternState, "observed") && !D.B(cisternState, "checked"), "direct cistern starts with a closed lid and unobserved water");
                Need(Modal(view).GetComponentsInChildren<CisternPartInput>().Length == 2 && view.World.Cistern != null && view.World.Cistern.InspectionLight.enabled, "real cistern lid and observation controls are active");
                Need(D.B(D.Map(D.Get(view.Model.State, "flags")), "opening_vera") && OpeningSystem.NextStep(view.Model.State) == "water" && FirstDaysSystem.PowerOn(view.Model.State), "production Vera gate is complete while the water step still awaits the player");
                Need(!(bool)Call(view, "CisternPointerObserve", .8f) && !view.Model.Perform("opening_check_water").Ok, "the closed lid rejects both a water pointer and the textual shortcut");
                Need((bool)Call(view, "CisternPointerMove", .42f) && Math.Abs(D.F(view.Model.CisternInspectionSnapshot(), "lid") - .42) < .01 && !D.B(view.Model.CisternInspectionSnapshot(), "checked"), "real mouse drag partially opens the lid without completing the water step");
                Need((bool)Call(view, "CisternPointerMove", 1f) && (bool)Call(view, "CisternPointerObserve", .3f) && D.F(view.Model.CisternInspectionSnapshot(), "progress") > .2 && !D.B(view.Model.CisternInspectionSnapshot(), "checked"), "brief visible water observation remains an unfinished player action");
                Call(view, "CloseModal");
                Need(!D.B(view.Model.CisternInspectionSnapshot(), "checked"), "closing the direct test cannot auto-complete water inspection");
                view.SelectObject("cistern");
                Need((bool)Call(view, "CisternPointerObserve", .8f) && D.B(view.Model.CisternInspectionSnapshot(), "checked") && OpeningSystem.NextStep(view.Model.State) == "fuel", "only a resumed actual water hold completes the existing story step");
                Need(D.List(D.Get(view.Model.State, "journal")).Select(D.Map).Count(e => D.S(e, "id") == "opening_cistern_check") == 1, "physical inspection commits its production journal record once");

                Scenario(view, "fuel_inspection", "fuel_inspection");
                var fuelState = view.Model.FuelInspectionSnapshot();
                Need(D.B(fuelState, "enabled") && D.F(fuelState, "cap") == 0 && D.F(fuelState, "rod") == 0 && !D.B(fuelState, "observed") && !D.B(fuelState, "checked"), "direct fuel starts sealed with an unobserved probe");
                Need(Modal(view).GetComponentsInChildren<FuelPartInput>().Length == 2 && view.World.FuelInspection.InspectionLight.enabled && OpeningSystem.NextStep(view.Model.State) == "fuel", "fuel uses actual cap and probe at the production story gate");
                Need(!(bool)Call(view, "FuelPointerMove", "rod", 1f) && !view.Model.Perform("opening_check_fuel").Ok, "sealed fuel rejects probe and textual shortcut");
                Need((bool)Call(view, "FuelPointerMove", "cap", .46f) && Math.Abs(D.F(view.Model.FuelInspectionSnapshot(), "cap") - .46f) < .03f, "real circular drag partly unscrews the cap");
                Call(view, "CloseModal");
                view.SelectObject("fuel_inspection");
                Need(Math.Abs(D.F(view.Model.FuelInspectionSnapshot(), "cap") - .46f) < .03f && !D.B(view.Model.FuelInspectionSnapshot(), "checked"), "leaving preserves partial fuel inspection");
                Need((bool)Call(view, "FuelPointerMove", "cap", 1f) && (bool)Call(view, "FuelPointerMove", "rod", 1f) && D.B(view.Model.FuelInspectionSnapshot(), "observed") && FirstDaysSystem.PowerOn(view.Model.State), "probe reveals fuel before the outage");
                Need(!(bool)Call(view, "FuelPointerMove", "cap", -1f), "raised probe blocks sealing");
                Need((bool)Call(view, "FuelPointerMove", "rod", -1f) && (bool)Call(view, "FuelPointerMove", "cap", -1f) && D.B(view.Model.FuelInspectionSnapshot(), "checked") && !FirstDaysSystem.PowerOn(view.Model.State) && D.S(view.Model.State, "visitor") == "lev", "returned probe and sealed cap commit existing outage and Lev");
                Need(D.List(D.Get(view.Model.State, "journal")).Select(D.Map).Count(e => D.S(e, "id") == "opening_fuel_check") == 1, "fuel journal commits once");

                Scenario(view, "map_inspection", "map_inspection");
                var mapState = view.Model.MapInspectionSnapshot();
                Need(D.B(mapState, "enabled") && D.F(mapState, "clip") == 0 && D.F(mapState, "first") == 0 && D.F(mapState, "second") == 0 && D.S(mapState, "route") == "", "direct map starts folded and unplanned");
                Need(Modal(view).GetComponentsInChildren<MapPartInput>().Length == 4 && !OpeningSystem.Active(view.Model.State), "direct map exposes real gestures and both story-ready routes");
                int mapMinute = D.I(view.Model.State, "minute"); double mapEnergy = view.Model.Energy;
                Need(!(bool)Call(view, "MapPointerMove", "first", 1f) && !(bool)Call(view, "MapPointerSelect", "boardwalk"), "secured map blocks folding and route shortcuts");
                Need((bool)Call(view, "MapPointerMove", "clip", 1f) && (bool)Call(view, "MapPointerMove", "first", .38f), "real map gestures release clip and partially open paper");
                Call(view, "CloseModal");view.SelectObject("map");
                Need(Math.Abs(D.F(view.Model.MapInspectionSnapshot(), "first") - .38) < .03, "map reopens at the same partial fold");
                Need((bool)Call(view, "MapPointerMove", "first", 1f) && (bool)Call(view, "MapPointerMove", "second", 1f) && (bool)Call(view, "MapPointerSelect", "boardwalk"), "unfolded map accepts physical route marker");
                Need((bool)Call(view, "MapPointerSelect", "service_hatch") && D.S(view.Model.MapInspectionSnapshot(), "route") == "service_hatch" && view.Model.FinaleSnapshot().Count == 0, "second route is selectable without automatic departure");
                Need(D.I(view.Model.State, "minute") == mapMinute && view.Model.Energy == mapEnergy, "map gestures add no time or energy");

                Scenario(view, "record_player", "record_player");
                var recordState = view.Model.RecordPlayerSnapshot();
                Need(D.B(recordState,"enabled") && D.B(recordState,"has_power") && D.F(recordState,"disc")==0 && D.F(recordState,"power")==0 && D.F(recordState,"arm")==0 && D.F(recordState,"needle")==0 && !D.B(recordState,"charged"), "direct record starts empty and parked with actual house power");
                Need(Modal(view).GetComponentsInChildren<RecordPartInput>().Length==5, "record scene uses all five actual physical controls");
                int recordMinute=D.I(view.Model.State,"minute");double recordSanity=D.F(view.Model.State,"sanity");
                Need(!(bool)Call(view,"RecordPointerMove","needle",1f) && (bool)Call(view,"RecordPointerPlace",true), "empty record rejects cue drop and actual pointer seats vinyl");
                Need((bool)Call(view,"RecordPointerMove","power",1f) && (bool)Call(view,"RecordPointerMove","arm",1f) && (bool)Call(view,"RecordPointerMove","needle",1f), "actual motor arm and cue activate the original music");
                Need(D.B(view.Model.RecordPlayerSnapshot(),"playing") && D.I(view.Model.State,"minute")-recordMinute==20 && D.F(view.Model.State,"sanity")-recordSanity==6, "record invokes the original music effect and duration once");
                bool recordMuted=(bool)Call(view,"RecordPointerMove","volume",-1f), recordResumed=(bool)Call(view,"RecordPointerMove","volume",.65f);
                Debug.Log("TESTER_RECORD_DIAGNOSTIC: muted="+recordMuted+" resumed="+recordResumed+" minute="+D.I(view.Model.State,"minute")+" sanity="+D.F(view.Model.State,"sanity")+" snapshot="+Json.Stringify(view.Model.RecordPlayerSnapshot())+" panel="+view.TesterCurrentPanel);
                Need(recordMuted && recordResumed && D.I(view.Model.State,"minute")==recordMinute+20 && D.F(view.Model.State,"sanity")==recordSanity+6, "mute and resume never repeat the music effect");

                Scenario(view, "dialogue_short", "npc");
                Wood(view);
                string shortSource = Field<string>(view, "dialogueSource");
                Need(shortSource.Length > 20 && Field<List<string>>(view, "dialoguePages").Count == 1, "short authored line fits the real wooden card");
                Scenario(view, "dialogue_long", "npc");
                Wood(view);
                string source = Field<string>(view, "dialogueSource"), sourceId = Field<string>(view, "testerSelectedTextId");
                var content = (Dictionary<string, object>)typeof(ShelterView).GetProperty("TesterContent", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);
                Need(source.Length > shortSource.Length * 3 && TesterCatalog.Texts(content).Any(e => D.S(e, "id") == sourceId && D.S(e, "text") == source), "long scene preserves its exact authored text and source path");
                Need(Field<List<string>>(view, "dialoguePages").Count > 1 && string.Concat(Field<List<string>>(view, "dialoguePages")) == source, "production fitted pagination preserves all authored characters");
                Scenario(view, "dialogue_topics", "npc");
                Wood(view);
                var answer = Modal(view).GetComponentsInChildren<Button>().FirstOrDefault(b => b.name.StartsWith("Conversation question:", StringComparison.Ordinal) && b.IsInteractable());
                Need(answer != null, "current production profile questions are exposed for hover");
                var knot = answer.GetComponentsInChildren<Image>().FirstOrDefault(i => i.name == "Conversation answer knot");
                Need(knot != null && knot.sprite != null, "real answer contains its diamond hover marker");
                ExecuteEvents.Execute(answer.gameObject, new PointerEventData(UIEventSystem.current), ExecuteEvents.pointerEnterHandler);
                Need(knot.color.a > .9f, "real hover reveals the production diamond");
                ExecuteEvents.Execute(answer.gameObject, new PointerEventData(UIEventSystem.current), ExecuteEvents.pointerExitHandler);
                Need(knot.color.a < .1f, "leaving the answer hides its diamond");

                view.LaunchTesterScenario("mechanics", "main_breaker");
                Need(view.TesterCurrentPanel == "main_breaker", "mechanics also exposes the main breaker");
                view.LaunchTesterScenario("mechanics", "cistern");
                Need(view.TesterCurrentPanel == "cistern" && !D.B(view.Model.CisternInspectionSnapshot(), "checked"), "mechanics alias also resets to the real unfinished cistern");
                view.OpenTesterMenu();
                Need(Modal(view).GetComponentsInChildren<Button>().Any(b => b.GetComponentInChildren<Text>()?.text == "Новое"), "latest category is a clear catalog entry");
                Field<Dictionary<string, string>>(view, "testerMechanics").TryGetValue("main_breaker", out string label);
                Need(!string.IsNullOrWhiteSpace(label), "mechanics label includes the actual main breaker");
                Debug.Log("TESTER_LATEST_SMOKE_OK: " + checks + " checks; real breaker, power, outage/Lev, current toolbox, cistern lid/player observation, wooden short/long/pages/hover, scenario metadata");
                UnityEngine.Object.DestroyImmediate(root);
                EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
                EditorApplication.Exit(1);
            }
        }
    }
}
