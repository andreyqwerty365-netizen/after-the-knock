using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        readonly Dictionary<string, string> testerStoryScenarios = new Dictionary<string, string>
        {
            { "story_medicine", "Сюжет / Нина: лекарство для раны Марка" },
            { "story_rations", "Сюжет / Вера: пайки перед первой сменой" },
            { "story_fuel", "Сюжет / Вера: чистое топливо перед первой сменой" },
            { "story_map", "Сюжет / Лев и Вера: верхняя тропа и опоры" },
            { "story_map_route", "Сюжет / Вера: остаться или проверить путь" },
            { "story_toolbox", "Сюжет / Лев: ящик перед ремонтом генератора" },
            { "story_radio_arrival", "Сюжет / Радио: первый отчёт в бункер" },
            { "story_radio_bunker", "Сюжет / Радио: второй сеанс и ответ Денису" },
            { "story_alarm_evening", "Сюжет / Будильник: подготовка первой смены" },
            { "story_alarm_night", "Сюжет / Будильник: сон после ремонта" },
            { "story_alarm_day", "Сюжет / Будильник: дневной отдых до 16:20" },
            { "story_record_host", "Сюжет / Проигрыватель: запись Хозяина" },
            { "story_record_music", "Сюжет / Проигрыватель: отдых под музыку" },
            { "story_record_dispute", "Сюжет / Запись Дениса: спор об источнике и дате" },
            { "story_temperature_evening", "Сюжет / Термометр: перед ночной сменой" },
            { "story_temperature_route", "Сюжет / Термометр: перед решением о выходе" },
            { "story_mirror", "Сюжет / Вера: проверка отражения" },
            { "story_rats_weather", "Сюжет / Крысы: первое наблюдение" },
            { "story_rats_route", "Сюжет / Крысы: признаки перед выходом" },
            { "story_rats_stock", "Сюжет / Павел: следы перед учётом запасов" },
            { "story_window_map", "Сюжет / Окно: двор перед сверкой карты" },
            { "story_window_route", "Сюжет / Окно: двор перед решением о выходе" },
            { "story_neighbor_quiet", "Сюжет / Соседи: тихий дом в первый день" },
            { "story_neighbor_map", "Сюжет / Соседи: наблюдение перед сверкой карты" },
            { "story_neighbor_route", "Сюжет / Соседи: ответ перед решением о выходе" },
            { "story_peephole_visitor", "Сюжет / Глазок: Марк за закрытой дверью" },
            { "story_peephole_empty", "Сюжет / Глазок: пустое крыльцо" },
            { "story_peephole_host", "Сюжет / Глазок: первая встреча с Хозяином" },
            { "story_peephole_returning", "Сюжет / Глазок: возвращение Веры с вылазки" },
            { "story_prayer_night", "Сюжет / Молитвенник: перед ночной сменой" },
            { "story_prayer_route", "Сюжет / Молитвенник: перед решением о выходе" },
            { "story_bolt_visitor", "Сюжет / Засов: подготовка перед впуском гостя" },
            { "story_bolt_night", "Сюжет / Засов: проверка перед ночной сменой" },
            { "story_bolt_bandit", "Сюжет / Засов: давление у двери" },
            { "story_bolt_returning", "Сюжет / Засов: перед впуском вернувшейся Веры" },
            { "story_water", "Сюжет / Вера: питьевая вода перед первой ночью" },
            { "story_pump", "Сюжет / Вера: ручная подкачка перед первой ночью" },
            { "story_hatch_night", "Сюжет / Люк: проверка перед ночной сменой" },
            { "story_hatch_bandit", "Сюжет / Люк: проверка при давлении у двери" }
        };

        readonly Dictionary<string, string> testerStoryPanels = new Dictionary<string, string>
        {
            { "story_medicine", "medicine_cabinet" }, { "story_rations", "night_preparation" },
            { "story_fuel", "night_preparation" }, { "story_map", "map_inspection" }, { "story_map_route", "mainline" },
            { "story_toolbox", "toolbox" }, { "story_radio_arrival", "item" }, { "story_radio_bunker", "item" },
            { "story_alarm_evening", "alarm_clock" }, { "story_alarm_night", "alarm_clock" },
            { "story_alarm_day", "alarm_clock" },
            { "story_record_host", "record_player" }, { "story_record_music", "record_player" },
            { "story_record_dispute", "mainline" },
            { "story_temperature_evening", "story_temperature" }, { "story_temperature_route", "story_temperature" },
            { "story_mirror", "mirror" }, { "story_rats_weather", "story_rats" }, { "story_rats_route", "story_rats" }, { "story_rats_stock", "story_rats" },
            { "story_window_map", "exterior" }, { "story_window_route", "exterior" },
            { "story_neighbor_quiet", "exterior" }, { "story_neighbor_map", "exterior" }, { "story_neighbor_route", "exterior" },
            { "story_peephole_visitor", "story_peephole" }, { "story_peephole_empty", "story_peephole" },
            { "story_peephole_host", "story_peephole" }, { "story_peephole_returning", "story_peephole" },
            { "story_prayer_night", "story_prayer" }, { "story_prayer_route", "story_prayer" },
            { "story_bolt_visitor", "story_bolt" }, { "story_bolt_night", "story_bolt" }, { "story_bolt_bandit", "story_bolt" },
            { "story_bolt_returning", "story_bolt" },
            { "story_water", "story_water" }, { "story_pump", "story_pump" },
            { "story_hatch_night", "story_hatch" }, { "story_hatch_bandit", "story_hatch" }
        };

        Dictionary<string, object> TesterStoryFlags => Map(Get(Model.State, "flags"));

        void DisableTesterStoryGates()
        {
            foreach (string key in TesterStoryFlags.Keys.Where(k => k.StartsWith("story_", StringComparison.Ordinal) && k.EndsWith("_flow", StringComparison.Ordinal)).ToArray())
                TesterStoryFlags[key] = false;
            TesterStoryFlags["night_preparation_flow"] = false;
        }

        // These are earlier authored checkpoints, never completed interactions in the selected episode.
        // Event definitions stay intact; only arrivals preceding the checkpoint are marked as seen.
        void FinishTesterStoryFixture()
        {
            var flags = TesterStoryFlags;
            flags["energy"] = flags["energy_limit"] = 10d;
            flags["energy_day"] = Int(Model.State, "day");
            flags["mainline_host_waiting"] = flags["mainline_host_deferred"] = false;
            flags["cycle_rain_forecast"] = false;
            flags["house_condition"] = 100d;
            Model.State["generator"] = 100d;
            Model.State["pending_event"] = AfterTheKnock.C.Obj();
            Model.State["tasks"] = new List<object>();
            foreach (string key in Map(Get(Model.State, "resources")).Keys.ToArray()) Map(Get(Model.State, "resources"))[key] = 100d;
            int now = AfterTheKnock.C.Now(Model.State);
            foreach (var entry in List(Get(Model.Content, "events")).Select(Map))
                if (entry.ContainsKey("day") && (Int(entry, "day") - 1) * 1440 + Int(entry, "minute") <= now)
                    flags["event_" + Str(entry, "id")] = true;
            EventSystem.Weather(Model.State, Model.Content);
            RoomPlacementSystem.Normalize(Model.State, Model.Content);
        }

        void TesterStoryFirstEvening()
        {
            Model.NewGame();
            TesterLatestAction("opening_start", AfterTheKnock.C.Obj("manual_cycle", true));
            DisableTesterStoryGates();
            foreach (string key in new[] { "opening_prologue_finished", "opening_vera", "opening_vera_known", "opening_water_checked", "opening_fuel_checked", "generator_started", "opening_arrival_reported", "opening_radio", "opening_sky", "window_closed", "neighbor_closed" })
                TesterStoryFlags[key] = true;
            TesterStoryFlags["opening_complete"] = false;
            TesterStoryFlags["mainline_enabled"] = false;
            TesterStoryFlags["cycle_phase"] = "evening";
            Model.State["day"] = 1; Model.State["minute"] = 1000; Model.State["visitor"] = "";
        }

        void TesterStoryMainline(string stage)
        {
            MainlinePresentationFixture.Opening(Model);
            DisableTesterStoryGates();
            if (stage == "early_facts")
                foreach (string key in new[] { "mainline_clue_lev", "mainline_clue_nina", "mainline_clues_compared" }) TesterStoryFlags[key] = true;
            if (stage == "bunker_windows") MainlinePresentationFixture.Radio(Model);
            else if (stage == "denis_recording" || stage == "recording_dispute") MainlinePresentationFixture.LateHost(Model, stage);
            else if (stage == "host_first") MainlinePresentationFixture.Host(Model, stage);
            else if (stage == "delayed_departure")
            {
                MainlinePresentationFixture.Host(Model, "host_first");
                Map(Get(Model.State, "mainline_state"))["stage"] = stage;
                Model.State["minute"] = 1230;
            }
            else MainlinePresentationFixture.Work(Model, stage);
        }

        void TesterStoryDoor(bool visitor, bool bandit, bool evening)
        {
            TesterStoryFirstEvening();
            TesterLatestAction("mainline_start");
            TesterStoryFlags["opening_complete"] = TesterStoryFlags["opening_visitor_resolved"] = true;
            TesterStoryFlags["cycle_phase"] = evening ? "evening" : "night";
            TesterStoryFlags["visitor_until"] = 100000;
            TesterStoryFlags["door_questions"] = 0;
            TesterStoryFlags["campaign_encounter"] = "arrival_mark_d2";
            TesterStoryFlags["campaign_meeting"] = 1;
            Model.State["day"] = bandit || evening ? 8 : 5;
            Model.State["minute"] = evening ? 1080 : 1200;
            Model.State["visitor"] = visitor ? "mark" : "";
            if (visitor) Npc("mark")["status"] = "outside";
            if (!bandit) return;
            Map(Get(Model.State, "mainline_state"))["stage"] = "bandit_stand";
            foreach (string person in new[] { "vera", "lev", "nina", "mark", "pavel" }) Npc(person)["status"] = "resident";
            foreach (var key in List(Get(MainlineSystem.Stage(Model.State, Model.Content), "requires"))) TesterStoryFlags[Convert.ToString(key)] = true;
        }

        void TesterStoryReturning()
        {
            // Match the verified episode's actual expedition completion, retaining its generated identity.
            // The shortcut skips elapsed campaign time; the player still has not inspected or admitted this return.
            Model.State["day"] = 2; Model.State["minute"] = 480; Model.State["visitor"] = "";
            TesterStoryFlags["cycle_phase"] = "morning";
            TesterStoryFlags["energy_day"] = 2;
            // The verified standalone return belongs to the shelter campaign, before mainline_start.
            // Its regular expedition must not inherit the rescue chapter from the shared door fixture.
            TesterStoryFlags["mainline_enabled"] = false;
            var vera = Npc("vera");
            vera["status"] = "resident"; vera["location"] = "kitchen"; vera["current_task"] = "";
            vera["fatigue"] = 0d; vera["health"] = 100d;
            EventSystem.Weather(Model.State, Model.Content);
            TesterLatestAction("expedition_prepare", AfterTheKnock.C.Obj("npc", "vera", "password", "Синяя чашка", "detail", "cup"));
            TesterLatestAction("expedition", AfterTheKnock.C.Obj("npc", "vera"));
            var task = List(Get(Model.State, "tasks")).Select(Map).First(t => Str(t, "npc") == "vera");
            int finish = Int(task, "finish_at");
            Model.State["day"] = finish / 1440 + 1; Model.State["minute"] = finish % 1440;
            TaskSystem.Finish(Model.State, Model.Content); ReturningSystem.Tick(Model.State, Model.Content);
            if (Model.ReturningEncounter().Count == 0) throw new InvalidOperationException("Tester expedition did not create a returning encounter");
        }

        void OpenTesterStory(string id)
        {
            if (!testerStoryScenarios.ContainsKey(id)) throw new InvalidOperationException("Unknown tester story: " + id);
            CloseModal(); ReturnToCorridor();
            Model.Changed -= Refresh;
            try
            {
                if (id == "story_medicine" || id == "story_map" || id == "story_window_map" || id == "story_neighbor_map")
                    TesterStoryMainline(id == "story_medicine" ? "early_facts" : "upper_route");
                else if (id.EndsWith("_route", StringComparison.Ordinal)) TesterStoryMainline("delayed_departure");
                else if (id == "story_radio_bunker" || id == "story_rats_weather") TesterStoryMainline("bunker_windows");
                else if (id == "story_rats_stock") TesterStoryMainline("pavel_useful");
                else if (id == "story_record_host") TesterStoryMainline("denis_recording");
                else if (id == "story_record_dispute") TesterStoryMainline("recording_dispute");
                else if (id == "story_peephole_host") TesterStoryMainline("host_first");
                else if (id.StartsWith("story_bolt_", StringComparison.Ordinal) || id.StartsWith("story_peephole_", StringComparison.Ordinal) || id == "story_hatch_bandit")
                    TesterStoryDoor(id.EndsWith("_visitor", StringComparison.Ordinal), id.EndsWith("_bandit", StringComparison.Ordinal), id == "story_bolt_night");
                else TesterStoryFirstEvening();

                string family = id.Substring(6).Split('_')[0];
                string gate = family == "medicine" || family == "map" ? "story_item_flow" : family == "rations" || family == "fuel" || family == "toolbox" ? "night_preparation_flow" : "story_" + family + "_flow";
                TesterStoryFlags[gate] = true;

                if (id == "story_medicine")
                    foreach (string key in new[] { "mainline_clue_lev", "mainline_clue_nina", "mainline_clues_compared" }) TesterStoryFlags[key] = true;
                if (family == "alarm") TesterStoryFlags["opening_ration"] = true;
                if (id == "story_alarm_day")
                {
                    Model.State["day"] = 2; Model.State["minute"] = 480;
                    TesterStoryFlags["cycle_phase"] = "morning";
                    TesterStoryFlags["opening_complete"] = TesterStoryFlags["opening_visitor_resolved"] = TesterStoryFlags["first_night_generator_failed"] = TesterStoryFlags["first_night_generator_fixed"] = true;
                }
                if (id == "story_alarm_night" || id == "story_toolbox")
                {
                    TesterStoryFlags["cycle_phase"] = "night";
                    TesterStoryFlags["opening_visitor_resolved"] = TesterStoryFlags["lev_guide_admitted"] = true;
                    Model.State["minute"] = id == "story_toolbox" ? 1320 : 1220;
                    if (id == "story_alarm_night")
                        TesterStoryFlags["first_night_generator_failed"] = TesterStoryFlags["first_night_generator_fixed"] = true;
                    else
                    {
                        TesterStoryFlags["opening_prepared"] = TesterStoryFlags["lev_generator_guidance_heard"] = TesterStoryFlags["basement_unlocked"] = true;
                        TesterStoryFlags["generator_wrench_owned"] = false;
                        Npc("lev")["status"] = "resident"; Npc("lev")["location"] = "basement";
                    }
                }
                if (id == "story_radio_arrival")
                {
                    TesterStoryFlags["opening_arrival_reported"] = false;
                    TesterStoryFlags["opening_bunker_contact_count"] = 0;
                    TesterStoryFlags["opening_bunker_contact_day"] = -1;
                }
                if (id == "story_mirror")
                {
                    Model.State["day"] = 2; Model.State["minute"] = 520;
                    TesterStoryFlags["opening_complete"] = TesterStoryFlags["opening_visitor_resolved"] = TesterStoryFlags["radio_checked"] = TesterStoryFlags["reflection_narrative_lead"] = true;
                    TesterStoryFlags["cycle_phase"] = "morning";
                }
                if (family == "prayer" && id == "story_prayer_night")
                {
                    TesterLatestAction("mainline_start");
                    Map(Get(Model.State, "mainline_state"))["stage"] = "viktor_visit";
                    Model.State["day"] = 3; Model.State["minute"] = 1080;
                    TesterStoryFlags["opening_complete"] = TesterStoryFlags["mainline_upper_route_available"] = true;
                    foreach (string person in new[] { "vera", "lev", "nina" }) Npc(person)["status"] = "resident";
                }
                if (id == "story_record_host") TesterStoryFlags["electric_lights_on"] = true;
                if (id == "story_record_dispute")
                {
                    TesterStoryFlags["story_record_host_committed"] = true;
                    TesterStoryFlags["story_record_host_progress"] = 1d;
                }
                if (family == "record") Model.State["sanity"] = 65d;
                if (id == "story_hatch_night")
                { Model.State["minute"] = 1100; TesterStoryFlags["opening_visitor_resolved"] = true; }
                FinishTesterStoryFixture();
                if (id.EndsWith("_returning", StringComparison.Ordinal)) TesterStoryReturning();
                if (id == "story_peephole_host")
                {
                    TesterStoryFlags["mainline_world_flow"] = TesterStoryFlags["mainline_host_waiting"] = true;
                    storyPeepholeConversationStamp = "";
                }
                if (id == "story_toolbox") OpeningSystem.FirstNightFailure(Model.State);
            }
            finally { Model.Changed += Refresh; }

            BeginGame(); ReturnToCorridor();
            if (id == "story_medicine") { OpenRoom("infirmary"); OpenStoryItem("medicine"); }
            else if (id == "story_map") { World.FocusPointForCapture("map"); OpenStoryItem("map"); }
            else if (id == "story_map_route") { World.FocusPointForCapture("map"); OpenMainlinePoint("map"); }
            else if (id == "story_rations" || id == "story_fuel")
            { if (id == "story_rations") OpenRoom("kitchen"); else World.FocusPointForCapture("generator"); TryOpenNightPreparation(id == "story_rations" ? "rations" : "fuel"); }
            else if (id == "story_toolbox") { World.FocusPointForCapture("basement_tools"); OpenToolboxInteraction(); }
            else if (id.StartsWith("story_radio_", StringComparison.Ordinal)) { World.FocusPointForCapture("radio"); OpenItemInteraction("radio"); }
            else if (id.StartsWith("story_alarm_", StringComparison.Ordinal)) { OpenRoom("bedroom"); OpenAlarmClock(); }
            else if (id == "story_record_dispute") { OpenRoom("kitchen"); OpenMainlinePoint("kitchen"); }
            else if (id.StartsWith("story_record_", StringComparison.Ordinal)) { World.FocusPointForCapture(id == "story_record_host" ? "radio" : "music"); OpenRecordPlayer(id == "story_record_host" ? "host" : "music"); }
            else if (id.StartsWith("story_temperature_", StringComparison.Ordinal)) { World.FocusPointForCapture("thermometer"); OpenStoryTemperature(); }
            else if (id == "story_mirror") { World.FocusPointForCapture("mirror"); OpenStoryMirror(); }
            else if (id.StartsWith("story_rats_", StringComparison.Ordinal)) { World.FocusPointForCapture("rats"); OpenStoryRats(); }
            else if (id.StartsWith("story_window_", StringComparison.Ordinal)) { World.FocusPointForCapture("window"); RenderExterior("window"); }
            else if (id.StartsWith("story_neighbor_", StringComparison.Ordinal)) { World.FocusPointForCapture("neighbor"); RenderExterior("neighbor"); }
            else if (id.StartsWith("story_peephole_", StringComparison.Ordinal)) { World.FocusPointForCapture("door"); OpenStoryPeephole(() => { if (id == "story_peephole_returning") ShowReturningEncounter(); else if (id == "story_peephole_host") OpenMainlinePoint("door"); else RenderExterior("door"); }); }
            else if (id.StartsWith("story_prayer_", StringComparison.Ordinal)) { OpenRoom("bedroom"); OpenStoryPrayer(); }
            else if (id.StartsWith("story_bolt_", StringComparison.Ordinal)) { World.FocusPointForCapture("door"); OpenStoryBolt(id == "story_bolt_visitor" || id == "story_bolt_returning" ? "open" : "closed", () => { if (id == "story_bolt_night") OpenManualSleep(); else if (id == "story_bolt_returning") ShowReturningEncounter(); else RenderExterior("door"); }, id == "story_bolt_night"); }
            else if (id == "story_water") { World.FocusPointForCapture("cistern"); OpenStoryWater(); }
            else if (id == "story_pump") { World.FocusPointForCapture("pump"); OpenStoryPump(); }
            else if (id.StartsWith("story_hatch_", StringComparison.Ordinal)) { World.FocusPointForCapture("basement_hatch"); OpenStoryHatch(); }
        }
    }
}
