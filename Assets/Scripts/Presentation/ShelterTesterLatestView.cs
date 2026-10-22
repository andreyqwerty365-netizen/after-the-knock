using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        readonly Dictionary<string, string> testerLatestScenarios = new Dictionary<string, string>
        {
            { "medicine_cabinet", "Шкафчик с лекарствами / дверца, флаконы и этикетки" },
            { "alarm_clock", "Будильник / завод, сигнал и звонок" },
            { "ration_crate", "Пайки / ящик и сортировка упаковок" },
            { "fuel_transfer", "Слив топлива / канистра, фильтр и воронка" },
            { "main_breaker", "Главный рубильник / закрытая крышка и рычаг" },
            { "main_breaker_on", "Главный рубильник / свет включён" },
            { "main_breaker_off", "Главный рубильник / свет выключен" },
            { "cistern", "Цистерна / поднять крышку и осмотреть воду" },
            { "fuel_inspection", "Топливо / пробка и щуп" },
            { "map_inspection", "Карта / зажим, сгибы и метка маршрута" },
            { "prayer_book", "Молитвенник / автоматическое перелистывание" },
            { "record_player", "Проигрыватель / пластинка, игла и громкость" },
            { "generator_failure", "Авария генератора / Лев у двери" },
            { "toolbox", "Ящик с инструментами / действующий ключ" },
            { "dialogue_short", "Деревянная карточка / короткая реплика" },
            { "dialogue_long", "Деревянная карточка / длинная сцена и страницы" },
            { "dialogue_topics", "Деревянная карточка / темы и наведение" }
        };

        void BuildTesterLatest(RectTransform body)
        {
            Small(body, "Новые сюжетные эпизоды открываются сразу в нужной главе. Проходить историю перед проверкой не нужно.", 17, warm);
            foreach (var scenario in testerStoryScenarios)
            {
                string id = scenario.Key;
                MenuButton(body, scenario.Value, () => LaunchTesterScenario("latest", id));
            }
            Small(body, "Обновлённые механики и оформление", 20, warm);
            foreach (var scenario in testerLatestScenarios)
            {
                string id = scenario.Key;
                MenuButton(body, scenario.Value, () => LaunchTesterScenario("latest", id));
            }
            Small(body, "Рубильник стоит у верхней площадки лестницы в подвал. Крышку тянут влево, рукоятку — вверх или вниз. F2 сохраняет замечание о текущем тесте.", 16, sage);
        }

        string TesterBuildStamp()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "tester-build.json");
            if (!File.Exists(path)) return "";
            try
            {
                var manifest = D.Map(Json.Parse(File.ReadAllText(path)));
                DateTime stamp;
                return DateTime.TryParse(D.S(manifest, "built_at_utc"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out stamp)
                    ? "Сборка: " + stamp.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) : "";
            }
            catch (IOException) { return ""; }
            catch (ArgumentException) { return ""; }
        }

        void TesterLatestAction(string action, Dictionary<string, object> arguments = null)
        {
            var result = Model.Perform(action, arguments);
            if (!result.Ok) throw new InvalidOperationException("Не удалось подготовить проверку: " + result.Message);
        }

        void PrepareTesterLatestBreaker(bool fuelInspection = false)
        {
            Model.Changed -= Refresh;
            try
            {
                Model.NewGame();
                TesterLatestAction("opening_start", AfterTheKnock.C.Obj("manual_cycle", true));
                TesterLatestAction("opening_main_breaker_enable");
                if (fuelInspection) TesterLatestAction("opening_fuel_inspection_enable");
                // Skip only the opening's presentation. The circuit still starts in
                // the exact closed/off state returned by the production action.
                var flags = Map(Get(Model.State, "flags"));
                flags["opening_prologue_finished"] = true;
                flags["opening_prologue_step"] = 3;
                flags["cycle_phase"] = "evening";
                Model.State["minute"] = 1080;
            }
            finally { Model.Changed += Refresh; }
            Refresh();
        }

        void OpenTesterLatest(string id)
        {
            if (testerStoryScenarios.ContainsKey(id)) { OpenTesterStory(id); return; }
            if (!testerLatestScenarios.ContainsKey(id)) throw new InvalidOperationException("Неизвестная новая проверка: " + id);
            if (id == "medicine_cabinet") { OpenTesterLatestMedicine(); return; }
            if (id == "alarm_clock") { OpenTesterLatestClock(); return; }
            if (id == "ration_crate") { OpenTesterLatestRationCrate(); return; }
            if (id == "fuel_transfer") { OpenTesterLatestFuelTransfer(); return; }
            if (id == "toolbox")
            {
                Map(Get(Model.State, "flags"))["generator_wrench_owned"] = false;
                World.FocusPointForCapture("basement_tools");
                OpenToolboxInteraction();
                return;
            }
            if (id.StartsWith("dialogue_", StringComparison.Ordinal))
            {
                OpenTesterLatestDialogue(id);
                return;
            }
            if (id == "cistern")
            {
                OpenTesterLatestCistern();
                return;
            }
            if (id == "fuel_inspection")
            {
                OpenTesterLatestFuel();
                return;
            }
            if (id == "map_inspection")
            {
                OpenTesterLatestMap();
                return;
            }
            if (id == "prayer_book")
            {
                OpenTesterLatestBook();
                return;
            }
            if (id == "record_player")
            {
                OpenTesterLatestRecord();
                return;
            }

            PrepareTesterLatestBreaker();
            if (id != "main_breaker")
            {
                TesterLatestAction("main_breaker_move", AfterTheKnock.C.Obj("source", "main_breaker", "part", "cover", "value", 1d));
                TesterLatestAction("main_breaker_move", AfterTheKnock.C.Obj("source", "main_breaker", "part", "lever", "value", 1d));
                if (id == "main_breaker_off") TesterLatestAction("main_breaker_move", AfterTheKnock.C.Obj("source", "main_breaker", "part", "lever", "value", 0d));
            }
            if (id == "generator_failure")
            {
                // The same actual inspection actions that fail the running engine
                // bring the existing guide to the door; no duplicate outage UI.
                TesterLatestAction("conversation_question", AfterTheKnock.C.Obj("npc", "vera", "topic", "sit"));
                TesterLatestAction("conversation_question", AfterTheKnock.C.Obj("npc", "vera", "topic", "plan"));
                TesterLatestAction("opening_check_water");
                TesterLatestAction("opening_check_fuel");
                Refresh();
                World.FocusPointForCapture("door");
                SelectObject("door");
            }
            else
            {
                Refresh();
                World.FocusPointForCapture("main_breaker");
                OpenMainBreakerInteraction();
            }
        }

        void OpenTesterLatestCistern()
        {
            PrepareTesterLatestBreaker();
            TesterLatestAction("opening_cistern_inspection_enable");
            TesterLatestAction("main_breaker_move", AfterTheKnock.C.Obj("source", "main_breaker", "part", "cover", "value", 1d));
            TesterLatestAction("main_breaker_move", AfterTheKnock.C.Obj("source", "main_breaker", "part", "lever", "value", 1d));
            TesterLatestAction("conversation_question", AfterTheKnock.C.Obj("npc", "vera", "topic", "sit"));
            TesterLatestAction("conversation_question", AfterTheKnock.C.Obj("npc", "vera", "topic", "plan"));
            // The production enable action leaves the lid closed and progress at
            // zero. Only the player's actual gesture and water hold finish it.
            Refresh();
            World.SyncCistern(Model.CisternInspectionSnapshot());
            World.FocusPointForCapture("cistern");
            OpenCisternInspection();
        }

        void OpenTesterLatestFuel()
        {
            PrepareTesterLatestBreaker(true);
            TesterLatestAction("main_breaker_move", AfterTheKnock.C.Obj("source", "main_breaker", "part", "cover", "value", 1d));
            TesterLatestAction("main_breaker_move", AfterTheKnock.C.Obj("source", "main_breaker", "part", "lever", "value", 1d));
            TesterLatestAction("conversation_question", AfterTheKnock.C.Obj("npc", "vera", "topic", "sit"));
            TesterLatestAction("conversation_question", AfterTheKnock.C.Obj("npc", "vera", "topic", "plan"));
            TesterLatestAction("opening_check_water");
            Refresh();
            World.SyncFuelInspection(Model.FuelInspectionSnapshot());
            World.FocusPointForCapture("fuel_inspection");
            OpenFuelInspection();
        }

        void OpenTesterLatestMap()
        {
            Model.Changed -= Refresh;
            try
            {
                Model.NewGame();
                Model.State["day"] = 14;
                Model.State["minute"] = 1080;
                var flags = Map(Get(Model.State, "flags"));
                flags["cycle_phase"] = "evening";
                foreach (var resource in Map(Get(Model.State, "resources")).Keys.ToArray()) Map(Get(Model.State, "resources"))[resource] = 100d;
                foreach (var route in List(Get(Map(Get(Model.Campaign, "finale")), "routes")).Select(Map))
                    foreach (var flag in List(Get(Map(Get(route, "requirements")), "flags"))) flags[Convert.ToString(flag)] = true;
                Model.State["generator"] = 90d;
                Map(Get(Model.State, "weather"))["danger"] = false;
            }
            finally { Model.Changed += Refresh; }
            BeginGame();
            ReturnToCorridor();
            World.FocusPointForCapture("map");
            SelectObject("map");
        }

        void OpenTesterLatestBook()
        {
            Model.Changed -= Refresh;
            try
            {
                Model.NewGame();
                TesterLatestAction("opening_start", AfterTheKnock.C.Obj("manual_cycle", true));
                var flags = Map(Get(Model.State, "flags"));
                flags["opening_complete"] = true;
                flags["opening_prologue_finished"] = true;
                foreach (var flag in new[] { "guide_read_rest", "guide_read_watch", "guide_read_radio", "guide_read_window", "opening_vera", "generator_started", "first_night_generator_failed", "opening_radio", "opening_sky", "opening_ration", "opening_prepared", "opening_neighbor_greeted" }) flags[flag] = true;
                flags["cycle_phase"] = "evening";
                Model.State["minute"] = 1080;
            }
            finally { Model.Changed += Refresh; }
            BeginGame();
            OpenRoom("bedroom");
            FocusId = "prayer_book";
            OpenPrayerBook();
        }

        void OpenTesterLatestRecord()
        {
            Model.Changed -= Refresh;
            try
            {
                Model.NewGame();
                Model.State["day"] = 14;
                Model.State["minute"] = 1000;
                Model.State["generator"] = 90d;
                Model.State["sanity"] = 50d;
                Map(Get(Model.State, "resources"))["fuel"] = 20d;
                var flags = Map(Get(Model.State, "flags"));
                flags["electric_lights_on"] = true;
                // This direct scene starts after the earlier story. Preserve the
                // authored event catalog while marking only past arrivals seen.
                int now = (Int(Model.State, "day") - 1) * 1440 + Int(Model.State, "minute");
                foreach (var entry in List(Get(Model.Content, "events")).Select(Map))
                    if (entry.ContainsKey("day") && entry.ContainsKey("minute") && (Int(entry, "day") - 1) * 1440 + Int(entry, "minute") < now)
                        flags["event_" + Str(entry, "id")] = true;
            }
            finally { Model.Changed += Refresh; }
            BeginGame();
            ReturnToCorridor();
            World.FocusPointForCapture("music");
            SelectObject("music");
        }

        void OpenTesterLatestDialogue(string id)
        {
            Model.Changed -= Refresh;
            try
            {
                MainlinePresentationFixture.Work(Model, "pavel_useful");
                Model.State["minute"] = 600;
                var flags = Map(Get(Model.State, "flags"));
                flags["cycle_phase"] = "morning";
                flags["story_active_vera"] = "";
                flags["conversation_last_vera"] = "work";
                var person = Npc("vera");
                person["status"] = "resident";
                person["current_task"] = "";
                person["location"] = "kitchen";
                RoomPlacementSystem.Normalize(Model.State, Model.Content);
            }
            finally { Model.Changed += Refresh; }

            var profile = NarrativeSystem.Profile(Model.State, Model.Content, "vera");
            string source;
            string question;
            if (id == "dialogue_long")
            {
                source = List(Get(MainlineSystem.Definition(TesterContent), "stages")).Select(Map)
                    .SelectMany(s => List(Get(s, "actions")).Select(Map))
                    .Select(a => Str(a, "result")).OrderByDescending(text => text.Length).First();
                question = "latest-long";
            }
            else
            {
                var reply = List(Get(profile, "topics")).Select(Map).Where(t => Str(t, "reply").Length > 20)
                    .OrderBy(t => Str(t, "reply").Length).First();
                source = Str(reply, "reply");
                question = Str(reply, "id");
            }
            testerSelectedTextId = TesterCatalog.Texts(TesterContent).First(e => Str(e, "text") == source)["id"].ToString();
            testerSelectedDialogueScene = "vera/" + (id == "dialogue_long" ? "latest-long" : question);
            testerTextSpeaker = "vera";
            conversationPerson = conversationAnchor = conversationReadReply = conversationShownReply = "";
            Npc("vera")["current_dialogue"] = AfterTheKnock.C.Obj("text", source, "topic", "question", "question_id", question);
            NarrativeSystem.StampCurrentDialogue(Model.State, "vera");
            OpenRoom("kitchen");
            OpenNpc("vera");
            RefreshConversationTextFit();
            if (id == "dialogue_topics")
            {
                CompleteTyping();
                conversationReadReply = conversationShownReply;
                conversationPage = "other";
                conversationOffset = 0;
                RenderNarrativeNpc("vera");
                RefreshConversationTextFit();
            }
        }
    }
}
