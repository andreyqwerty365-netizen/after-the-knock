using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    /// <summary>
    /// Data-driven 14-16 day campaign layer. It deliberately does not own NPC admission,
    /// action time, food consumption, or UI; the host GameModel applies those core rules.
    /// </summary>
    public static class CampaignSystem
    {
        const string StateKey = "campaign_state";

        /// <summary>Inject campaign visitor schedules and balance hints into a runtime content clone.</summary>
        public static Dictionary<string, object> ApplyContent(Dictionary<string, object> content)
        {
            var campaign = C.M(content, "campaign");
            if (campaign.Count == 0) return C.Obj("applied", false, "reason", "campaign payload missing");
            var events = C.L(content, "events");
            events.RemoveAll(item => D.S(D.Map(item), "type") == "visitor");
            foreach (var arrival in C.L(campaign, "arrivals").Select(D.Map))
            {
                string id = D.S(arrival, "npc");
                string arrivalId = D.S(arrival, "id", "campaign_" + id + "_d" + D.I(arrival, "day") + "_" + D.I(arrival, "slot"));
                var flags = new List<object> { "campaign_arrival_" + arrivalId };
                var ev = C.Obj("id", arrivalId, "category", D.B(arrival, "host") ? "antagonist" : "visitors",
                    "type", "visitor", "day", D.I(arrival, "day"), "minute", D.I(arrival, "minute", 1200),
                    "npc", id, "title", D.S(arrival, "title", "Стук в ночи"),
                    "text", D.S(arrival, "approach", "Кто-то ждёт за дверью."),
                    "deadline", D.I(arrival, "deadline", 240), "campaign_slot", D.I(arrival, "slot"),
                    "campaign_meeting", D.I(arrival, "meeting"),
                    "ordinary", !D.B(arrival, "host"), "conditions", C.Obj("once", true),
                    "weight", 1, "time_cost", 0, "participants", new List<object> { id },
                    "flags_required", new List<object>(), "flags_set", flags,
                    "choices", new List<object>(), "consequences", C.Obj("visitor", id),
                    "delayed_consequences", new List<object>(), "image", D.S(arrival, "image", "event_" + id + "_door"));
                events.Add(ev);
            }
            content["events"] = events;
            // These are runtime-only overrides. The checked-in base content stays suitable
            // for legacy saves/tests; GameContent.Load applies these to its fresh clone.
            var balance = C.M(campaign, "balance");
            var pacing = C.M(balance, "pacing");
            if (pacing.Count > 0) content["pacing"] = D.Clone(pacing);
            foreach (var resource in C.M(balance, "resources"))
            {
                var target = C.M(content, "resources");
                var entry = C.M(target, resource.Key);
                if (entry.Count == 0) entry = C.Obj();
                foreach (var field in D.Map(resource.Value)) entry[field.Key] = field.Value;
                target[resource.Key] = entry;
                content["resources"] = target;
            }
            foreach (var task in C.M(balance, "tasks"))
            {
                var tasks = C.M(content, "tasks");
                var entry = C.M(tasks, task.Key);
                if (entry.Count == 0) entry = C.Obj();
                foreach (var field in D.Map(task.Value)) entry[field.Key] = field.Value;
                tasks[task.Key] = entry;
                content["tasks"] = tasks;
            }
            if (C.L(balance, "weather").Count > 0) content["weather"] = C.L(balance, "weather").Select(x => Json.Parse(Json.Stringify(x))).ToList();
            return C.Obj("applied", true, "arrival_count", C.L(campaign, "arrivals").Count,
                "ordinary_per_night_max", D.I(C.M(campaign, "rules"), "max_ordinary_per_night", 2));
        }

        /// <summary>Initialize new games; on legacy saves seed campaign state without replaying old visitors.</summary>
        public static void Initialize(Dictionary<string, object> state, Dictionary<string, object> campaign)
        {
            if (state == null || campaign == null || campaign.Count == 0) return;
            if (state.ContainsKey(StateKey) && D.Map(state[StateKey]).Count > 0) return;
            int day = D.I(state, "day", 1);
            var arrivals = new List<object>();
            var outcomes = C.Obj();
            var eventFlags = C.M(state, "flags");
            state["flags"] = eventFlags;
            foreach (var arrival in C.L(campaign, "arrivals").Select(D.Map))
            {
                string id = D.S(arrival, "npc");
                if (D.I(arrival, "day") < day || ExistingOutcome(C.Npc(state, id)))
                {
                    arrivals.Add(D.S(arrival, "id"));
                    eventFlags["event_" + D.S(arrival, "id")] = true;
                    if (ExistingOutcome(C.Npc(state, id))) outcomes[id] = D.S(C.Npc(state, id), "status");
                }
            }
            state[StateKey] = C.Obj("chapter", ChapterFor(day), "objective", ObjectiveFor(campaign, day),
                "day", day, "claimed_arrivals", arrivals, "outcomes", outcomes,
                "resolved_days", C.Obj(), "aftermath_done", new List<object>(), "work_day", day,
                "work_done", new List<object>(), "host_meetings", 0, "host_refusals", 0);
        }

        static bool ExistingOutcome(Dictionary<string, object> npc)
        { string status = D.S(npc, "status"); return status == "resident" || status == "isolated" || status == "refused" || status == "dead" || status == "away"; }

        /// <summary>Update chapter/day state, process delayed outcomes and expose the current schedule objective.</summary>
        public static Dictionary<string, object> OnAdvance(Dictionary<string, object> state, Dictionary<string, object> campaign, int absoluteMinute)
        {
            Initialize(state, campaign);
            var progress = C.M(state, StateKey);
            int day = Math.Max(1, absoluteMinute / 1440 + 1), minute = absoluteMinute % 1440;
            // Keep the campaign-facing clock and GameModel's persisted clock coherent even
            // when integrations call this hook with an absolute time before copying fields.
            state["day"] = day; state["minute"] = minute;
            if (D.I(progress, "day") != day)
            { progress["day"] = day; progress["work_day"] = day; progress["work_done"] = new List<object>(); }
            int chapter = ChapterFor(day);
            progress["chapter"] = chapter;
            progress["objective"] = ObjectiveFor(campaign, day);
            ApplyDueAftermath(state, campaign, day, progress);
            var offers = IsDay(minute) ? DailyWork(state, campaign, day) : new List<Dictionary<string, object>>();
            string dailyFocus = IsDay(minute) ? DailyFocus(campaign, day) : "";
            return C.Obj("day", day, "minute", minute, "chapter", chapter, "chapter_title", ChapterTitle(campaign, chapter),
                "is_day", IsDay(minute), "objective", D.S(progress, "objective"), "daily_focus", dailyFocus, "work_offers", offers.Cast<object>().ToList(),
                "finale", Finale(state, campaign));
        }

        /// <summary>Alias for integrations that name their per-time-step hook Advance.</summary>
        public static Dictionary<string, object> Advance(Dictionary<string, object> state, Dictionary<string, object> campaign, int absoluteMinute)
        { return OnAdvance(state, campaign, absoluteMinute); }

        /// <summary>Pure lookup by campaign day and night slot. Slots are chronological event positions.</summary>
        public static Dictionary<string, object> DoorEncounter(Dictionary<string, object> campaign, int day, int slot)
        {
            var match = C.L(campaign, "arrivals").Select(D.Map)
                .Where(x => D.I(x, "day") == day && D.I(x, "slot") == slot)
                .OrderBy(x => D.I(x, "minute")).FirstOrDefault();
            return match == null ? C.Obj() : D.Clone(match);
        }

        /// <summary>Claim the next due campaign encounter; caller sets State["visitor"] and presents the returned scene.</summary>
        public static Dictionary<string, object> DoorEncounter(Dictionary<string, object> state, Dictionary<string, object> campaign)
        {
            Initialize(state, campaign);
            if (D.S(state, "visitor") != "") return C.Obj();
            int day = D.I(state, "day", 1), minute = D.I(state, "minute", 480);
            if (!IsNight(minute)) return C.Obj();
            var progress = C.M(state, StateKey); var claimed = C.L(progress, "claimed_arrivals");
            var next = C.L(campaign, "arrivals").Select(D.Map)
                .Where(x => D.I(x, "day") == day && D.I(x, "minute", 1200) <= minute && !claimed.Contains(D.S(x, "id")))
                .OrderBy(x => D.I(x, "minute")).FirstOrDefault();
            if (next == null) return C.Obj();
            claimed.Add(D.S(next, "id"));
            return D.Clone(next);
        }

        /// <summary>Return the three night questions defined for a visitor.</summary>
        public static List<Dictionary<string, object>> QuestionOptions(Dictionary<string, object> campaign, string npcId)
        { return QuestionOptions(campaign, npcId, 0); }

        /// <summary>Return visit-specific host questions when meeting is supplied (1..4).</summary>
        public static List<Dictionary<string, object>> QuestionOptions(Dictionary<string, object> campaign, string npcId, int hostMeeting)
        {
            var visitor = C.L(campaign, "visitors").Select(D.Map).FirstOrDefault(x => D.S(x, "id") == npcId);
            if (visitor == null && D.S(campaign, "host_id", "host") == npcId)
            {
                var visit = C.L(C.M(campaign, "host_arc"), "visits").Select(D.Map).FirstOrDefault(x => D.I(x, "meeting") == hostMeeting);
                visitor = visit ?? C.M(campaign, "host_arc");
            }
            return visitor == null ? new List<Dictionary<string, object>>() : C.L(visitor, "questions").Select(D.Map).Select(D.Clone).ToList();
        }

        public static Dictionary<string, object> HostEncounter(Dictionary<string, object> campaign, int day)
        { return C.L(C.M(campaign, "host_arc"), "visits").Select(D.Map).FirstOrDefault(x => D.I(x, "day") == day) ?? C.Obj(); }

        /// <summary>Record outcome and return its effects. Does not change NPC status; GameModel owns admit/refuse/isolate.</summary>
        public static Dictionary<string, object> Resolve(Dictionary<string, object> state, Dictionary<string, object> campaign, string npcId, string decision)
        {
            Initialize(state, campaign);
            if (!new[] { "admit", "refuse", "help", "isolate" }.Contains(decision))
                return C.Obj("ok", false, "message", "Неизвестное решение кампании.");
            var progress = C.M(state, StateKey); var outcomes = C.M(progress, "outcomes");
            int day = D.I(state, "day", 1), host = npcId == D.S(campaign, "host_id", "host") ? 1 : 0;
            outcomes[npcId] = decision; progress["outcome_day_" + npcId] = day; progress["outcome_at_" + npcId] = C.Now(state);
            var flags = C.M(state, "flags"); flags["campaign_" + decision + "_" + npcId] = true;
            if (host != 0)
            {
                var activeArrival = D.S(C.M(state, "flags"), "campaign_encounter");
                var scheduled = C.L(campaign, "arrivals").Select(D.Map).FirstOrDefault(x => D.S(x, "id") == activeArrival);
                int meeting = scheduled == null ? D.I(progress, "host_meetings") + 1 : D.I(scheduled, "meeting", D.I(progress, "host_meetings") + 1);
                progress["host_meetings"] = Math.Max(D.I(progress, "host_meetings"), meeting);
                if (decision == "refuse") progress["host_refusals"] = D.I(progress, "host_refusals") + 1;
                if (decision == "admit")
                {
                    state["ending"] = D.S(C.M(campaign, "host_arc"), "admission_ending", "host_takeover");
                    state["ending_reason"] = "intrusion";
                    return C.Obj("ok", true, "decision", decision, "ending", D.S(state, "ending"), "meeting", meeting,
                        "message", "Хозяин переступает порог. Дверь закрывается за ним.");
                }
                flags["host_refused_visit_" + meeting] = decision == "refuse";
                return C.Obj("ok", true, "decision", decision, "meeting", meeting,
                    "pose_lines", HostPoseLines(campaign, meeting).Cast<object>().ToList(), "message", D.S(C.M(C.M(campaign, "host_arc"), "responses"), decision));
            }
            var profile = C.L(campaign, "visitors").Select(D.Map).FirstOrDefault(x => D.S(x, "id") == npcId);
            if (profile == null) return C.Obj("ok", false, "message", "Персонаж не найден в кампании.");
            var aftermath = D.Map(D.Get(C.M(profile, "aftermath"), decision));
            return C.Obj("ok", true, "decision", decision, "npc", npcId, "day", day,
                "aftermath", D.Clone(aftermath), "message", D.S(C.M(profile, "decision_lines"), decision));
        }

        public static List<string> HostPoseLines(Dictionary<string, object> campaign, int meeting)
        {
            var visits = C.L(C.M(campaign, "host_arc"), "visits").Select(D.Map);
            var encounter = visits.FirstOrDefault(x => D.I(x, "meeting") == meeting);
            return encounter == null ? new List<string>() : C.L(encounter, "pose_lines").Select(Convert.ToString).ToList();
        }

        /// <summary>Get today's two or three daytime chores; none are available between 20:00 and 08:00.</summary>
        public static List<Dictionary<string, object>> DailyWork(Dictionary<string, object> state, Dictionary<string, object> campaign, int day)
        {
            if (!IsDay(D.I(state, "minute", 480))) return new List<Dictionary<string, object>>();
            var schedule = C.L(campaign, "daily_work").Select(D.Map).FirstOrDefault(x => D.I(x, "day") == day);
            if (schedule == null) schedule = C.L(campaign, "daily_work").Select(D.Map).FirstOrDefault(x => D.I(x, "day") == ((day - 1) % 14) + 1);
            if (schedule == null) return new List<Dictionary<string, object>>();
            var done = C.L(C.M(state, StateKey), "work_done");
            return C.L(schedule, "offers").Select(D.Map).Where(x => !done.Contains(D.S(x, "id"))).Select(D.Clone).ToList();
        }

        public static string DailyFocus(Dictionary<string, object> campaign, int day)
        {
            var schedule = C.L(campaign, "daily_work").Select(D.Map).FirstOrDefault(x => D.I(x, "day") == day);
            if (schedule == null) schedule = C.L(campaign, "daily_work").Select(D.Map).FirstOrDefault(x => D.I(x, "day") == ((day - 1) % 16) + 1);
            return D.S(schedule, "focus");
        }

        /// <summary>Complete one offered chore and return its concrete action time cost.</summary>
        public static Dictionary<string, object> CompleteDayWork(Dictionary<string, object> state, Dictionary<string, object> campaign, string workId)
        {
            Initialize(state, campaign);
            int day = D.I(state, "day", 1), minute = D.I(state, "minute", 480);
            if (!IsDay(minute)) return C.Obj("ok", false, "message", "Дневные поручения доступны с 08:00 до 20:00.");
            var offer = DailyWork(state, campaign, day).FirstOrDefault(x => D.S(x, "id") == workId);
            if (offer == null) return C.Obj("ok", false, "message", "Это поручение сегодня недоступно или уже выполнено.");
            int duration = D.I(offer, "duration", 120);
            if (!StoryProgressionSystem.Enabled(state)&&minute + duration > 1200) return C.Obj("ok", false, "message", "До ночи не успеть закончить эту работу. Выберите дело покороче.");
            var resources = C.M(state, "resources"); var cost = C.M(offer, "cost");
            foreach (var item in cost) if (D.F(resources, item.Key) < Convert.ToDouble(item.Value))
                return C.Obj("ok", false, "message", "Не хватает припасов для этой работы.");
            foreach (var item in cost) C.Add(resources, item.Key, -Convert.ToDouble(item.Value), 0, 100000);
            foreach (var item in C.M(offer, "reward"))
                if (C.Number(item.Value)) C.Add(resources, item.Key, Convert.ToDouble(item.Value), 0, 100000);
            var flags = C.M(state, "flags");
            foreach (var flag in C.L(offer, "flags_set")) flags[Convert.ToString(flag)] = true;
            foreach (var effect in C.M(offer, "effects"))
            {
                if (effect.Key == "generator") C.Add(state, "generator", Convert.ToDouble(effect.Value), 0, 100);
                else if (effect.Key == "sanity") C.Add(state, "sanity", Convert.ToDouble(effect.Value), 0, 100);
            }
            var progress = C.M(state, StateKey); C.L(progress, "work_done").Add(workId);
            return C.Obj("ok", true, "id", workId, "day", day, "time_cost", duration,
                "message", D.S(offer, "completion"), "reward", D.Clone(C.M(offer, "reward")));
        }

        /// <summary>Final chapter gate, with two routes that require no named NPC's admission.</summary>
        public static Dictionary<string, object> Finale(Dictionary<string, object> state, Dictionary<string, object> campaign)
        {
            int day = D.I(state, "day", 1); var gate = C.M(campaign, "finale");
            // end_day is the intended dramatic window, not a hard cutoff. Keep the reserve
            // exit available afterward so a cautious/under-resourced player cannot softlock.
            bool window = day >= D.I(gate, "start_day", 14);
            var paths = new List<Dictionary<string, object>>();
            foreach (var raw in C.L(gate, "routes"))
            {
                var route = D.Map(raw); var requirements = D.Map(D.Get(route, "requirements")); bool ready = window;
                foreach (var flag in C.L(requirements, "flags"))
                {
                    string name = Convert.ToString(flag);
                    bool set;
                    if (name == "safe_weather") set = EventSystem.SafeWeather(state);
                    else if (name == "generator_repaired")
                        set = D.B(C.M(state, "flags"), name) && D.F(state, "generator") > 10 && D.F(C.M(state, "resources"), "fuel") > 0;
                    else set = D.B(C.M(state, "flags"), name);
                    if (!set) ready = false;
                }
                foreach (var res in C.M(requirements, "resources")) if (D.F(C.M(state, "resources"), res.Key) < Convert.ToDouble(res.Value)) ready = false;
                ready = ready && D.F(C.M(state, "player"), "health", 100) >= D.F(requirements, "player_health", 0);
                paths.Add(C.Obj("id", D.S(route, "id"), "title", D.S(route, "title"), "ready", ready,
                    "requirements", D.Clone(requirements), "description", D.S(route, "description")));
            }
            bool routeReady = paths.Any(x => D.B(x, "ready"));
            bool late = day > D.I(gate, "end_day", 16);
            bool forecastReceived = D.B(C.M(state,"flags"), OpeningSystem.Profile(state) ? "flood_forecast_received" : "radio_checked");
            string objective = !window ? forecastReceived
                ? "По радио усадьбы передали: вода спадёт на четырнадцатое утро. Подготовьте маршрут и припасы."
                : "Паводок перекрыл выход. Проверьте радио усадьбы: нужен прогноз спада воды. Пока можно подготовить маршрут."
                : late ? D.S(gate,"objective_late",D.S(gate,"objective_final")) : D.S(gate,"objective_final");
            return C.Obj("available", window, "ready", window && routeReady, "late", late, "start_day", D.I(gate, "start_day", 14),
                "end_day", D.I(gate, "end_day", 16), "objective", objective,
                "routes", paths.Cast<object>().ToList());
        }

        /// <summary>Commit an available evacuation route. Requirements are rechecked atomically.</summary>
        public static Dictionary<string, object> ResolveFinale(Dictionary<string, object> state, Dictionary<string, object> campaign, string routeId)
        {
            var summary = Finale(state, campaign);
            if (!D.B(summary, "available")) return C.Obj("ok", false, "message", "Уйти можно будет не раньше четырнадцатого дня.");
            var route = C.L(C.M(campaign, "finale"), "routes").Select(D.Map).FirstOrDefault(x => D.S(x, "id") == routeId);
            if (route == null) return C.Obj("ok", false, "message", "Такого пути нет.");
            bool ready = false;
            foreach (var check in C.L(summary, "routes").Select(D.Map)) if (D.S(check, "id") == routeId) ready = D.B(check, "ready");
            if (!ready) return C.Obj("ok", false, "message", "Этот путь пока не готов. Проверьте маршрут, погоду и припасы.");
            foreach (var item in C.M(D.Map(D.Get(route, "requirements")), "resources")) C.Add(C.M(state, "resources"), item.Key, -Convert.ToDouble(item.Value), 0, 100000);
            state["ending"] = D.S(C.M(campaign, "finale"), "ending", "evacuation");
            state["ending_reason"] = "";
            C.M(state, "flags")["campaign_ending_" + routeId] = true;
            JournalSystem.Note(state, D.S(route, "completion", "Выбранный путь ведёт наружу. Группа покидает усадьбу."));
            return C.Obj("ok", true, "route", routeId, "ending", D.S(state, "ending"));
        }

        /// <summary>Validate the campaign save payload before SaveStore writes or accepts it.</summary>
        public static bool Validate(Dictionary<string, object> state, Dictionary<string, object> campaign)
        {
            var progress = D.Map(D.Get(state, StateKey));
            if (progress.Count == 0) return true; // legacy save, Initialize will migrate it
            int day = D.I(progress, "day", -1), chapter = D.I(progress, "chapter", -1);
            if (day < 1 || day > 10000 || chapter < 1 || chapter > 4) return false;
            int workDay = D.I(progress, "work_day", -1);
            if (workDay < 1 || workDay > 10000) return false;
            if (!(D.Get(progress, "objective") is string)) return false;
            if (D.I(progress, "host_meetings", -1) < 0 || D.I(progress, "host_meetings") > 4 ||
                D.I(progress, "host_refusals", -1) < 0 || D.I(progress, "host_refusals") > 4) return false;
            foreach (string key in new[] { "claimed_arrivals", "aftermath_done", "work_done" })
                if (!(D.Get(progress, key) is List<object>) || C.L(progress, key).Any(x => !(x is string))) return false;
            if (!(D.Get(progress, "resolved_days") is Dictionary<string, object>)) return false;
            var outcomes = D.Map(D.Get(progress, "outcomes"));
            var validIds = new HashSet<string>(C.L(campaign, "visitors").Select(D.Map).Select(x => D.S(x, "id")));
            validIds.Add(D.S(campaign, "host_id", "host"));
            var validOutcomes = new HashSet<string>(new[] { "admit", "refuse", "help", "isolate", "resident", "isolated", "refused", "dead", "away" });
            foreach (var pair in outcomes)
                if (!validIds.Contains(pair.Key) || !(pair.Value is string) || !validOutcomes.Contains(Convert.ToString(pair.Value))) return false;
            foreach (var pair in progress.Where(x => x.Key.StartsWith("outcome_day_", StringComparison.Ordinal)))
                if (D.I(progress, pair.Key, -1) < 1 || D.I(progress, pair.Key) > 10000) return false;
            foreach (var pair in progress.Where(x => x.Key.StartsWith("outcome_at_", StringComparison.Ordinal)))
                if (!C.Number(pair.Value) || Convert.ToDouble(pair.Value) < 0 || Convert.ToDouble(pair.Value) > C.Now(state) || Convert.ToDouble(pair.Value) != Math.Floor(Convert.ToDouble(pair.Value))) return false;
            return true;
        }

        static void ApplyDueAftermath(Dictionary<string, object> state, Dictionary<string, object> campaign, int day, Dictionary<string, object> progress)
        {
            var outcomes = C.M(progress, "outcomes"); var done = C.L(progress, "aftermath_done");
            foreach (var visitor in C.L(campaign, "visitors").Select(D.Map))
            {
                string id = D.S(visitor, "id"); if (!outcomes.ContainsKey(id)) continue;
                string decision = D.S(outcomes, id), key = id + ":" + decision;
                if (done.Contains(key)) continue;
                int resolvedDay = D.I(progress, "outcome_day_" + id, day);
                var effect = D.Map(D.Get(C.M(visitor, "aftermath"), decision));
                if (effect.Count == 0 || day < resolvedDay + D.I(effect, "day_offset", 1)) continue;
                foreach (var res in C.M(effect, "resources")) if (C.Number(res.Value)) C.Add(C.M(state, "resources"), res.Key, Convert.ToDouble(res.Value), 0, 100000);
                if (effect.ContainsKey("sanity")) C.Add(state, "sanity", D.F(effect, "sanity"));
                foreach (var flag in C.L(effect, "flags")) C.M(state, "flags")[Convert.ToString(flag)] = true;
                JournalSystem.Note(state, D.S(effect, "message", "Позднее последствие решения у двери.") );
                done.Add(key);
            }
        }

        static int ChapterFor(int day) { return day <= 3 ? 1 : day <= 7 ? 2 : day <= 11 ? 3 : 4; }
        static string ChapterTitle(Dictionary<string, object> campaign, int chapter)
        { return C.L(campaign, "chapters").Select(D.Map).Where(x => D.I(x, "chapter") == chapter).Select(x => D.S(x, "title")).FirstOrDefault() ?? "Усадьба"; }
        static string ObjectiveFor(Dictionary<string, object> campaign, int day)
        {
            var chapter = C.L(campaign, "chapters").Select(D.Map).FirstOrDefault(x => day >= D.I(x, "start_day") && day <= D.I(x, "end_day"));
            return chapter == null ? "Дожить до рассвета и сохранить силы." : D.S(chapter, "objective");
        }
        static bool IsDay(int minute) { return minute >= 480 && minute < 1200; }
        static bool IsNight(int minute) { return minute < 420 || minute >= 1200; }
    }
}
