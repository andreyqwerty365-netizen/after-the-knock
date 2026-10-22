using System;
using System.Collections.Generic;
using System.IO;

namespace AfterTheKnock
{
    /// <summary>Read-only index of the exact, loaded narrative used by the game.</summary>
    public static class TesterCatalog
    {
        static readonly HashSet<string> TechnicalFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "id", "npc", "guest", "speaker", "type", "category", "path", "resource", "art", "artwork", "portrait",
            "room", "location", "status", "start", "next", "ending", "operation", "event", "topic", "claim", "decision",
            "trigger", "cue", "visual_effect", "source_id", "after_entry", "after_topic", "admission_ending",
            "flags", "effects", "conditions", "hidden_conditions", "requires", "any_requires", "forbids", "event_requires",
            "context_after", "residents", "people", "completed", "contradictions", "adapted_from"
        };
        static readonly HashSet<string> NarrativeFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "title", "name", "subtitle", "introduction", "text", "body", "content", "description", "night_description",
            "opening", "result", "reply", "npc_reply", "answer", "question_text", "door_text", "door_lead", "label",
            "approach", "greeting", "fallback", "fallback_tired", "fallback_isolated", "epilogue", "aftermath", "message",
            "objective", "objective_before", "objective_final", "objective_late", "hint", "clue", "wrong", "quote",
            "completion", "focus", "return_text", "complication", "window_reason", "reward_source", "probe", "note",
            "admit", "refuse", "isolate", "help", "admitted", "refused", "isolated", "questioned", "hungry", "tired",
            "trusted", "conflict", "breath", "calm", "echo", "reflection", "peaceful", "harsh", "defer", "testimony",
            "care", "unresolved", "day", "night", "mirror", "window", "radio", "rats", "remaining_group"
        };
        static readonly Dictionary<string, string> SourceTitles = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "npcs", "Персонажи" }, { "events", "События" }, { "mainline", "Основной сюжет" },
            { "character_stories", "Истории персонажей" }, { "narrative", "Разговоры" }, { "campaign", "Кампания" },
            { "opening", "Пролог" }, { "introduction", "Вступление" }, { "house_memory", "Внутренний голос" },
            { "story_evolution", "Развитие историй" }, { "modernization", "Истории и исходы" },
            { "development", "Жизнь дома" }, { "horror", "Аномалии" }, { "rooms", "Комнаты" },
            { "exterior", "За пределами дома" }, { "journal", "Журнал" }, { "endings", "Концовки" },
            { "weather", "Погода" }, { "tasks", "Работа" }, { "resources", "Припасы" }, { "expedition", "Вылазка" }
        };

        public static List<Dictionary<string, object>> Texts(Dictionary<string, object> content, string query = "")
        {
            var entries = new List<Dictionary<string, object>>();
            if (content == null) return entries;
            var names = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in C.L(content, "npcs"))
            {
                var person = D.Map(item);
                string id = D.S(person, "id"), name = D.S(person, "name");
                if (id.Length > 0 && name.Length > 0) names[id] = name;
            }
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var root in content)
            {
                if (TechnicalFields.Contains(root.Key)) continue;
                string title;
                if (!SourceTitles.TryGetValue(root.Key, out title)) title = "Текст игры";
                Visit(root.Value, root.Key, root.Key, root.Key, title, names, seen, entries);
            }
            string search = (query ?? "").Trim();
            if (search.Length == 0) return entries;
            return entries.FindAll(entry => Contains(D.S(entry, "text"), search) || Contains(D.S(entry, "title"), search) || Contains(D.S(entry, "source"), search));
        }

        public static string ProfileDirectory(string playerProfile)
        {
            if (string.IsNullOrWhiteSpace(playerProfile)) throw new ArgumentException("Player profile directory is required", nameof(playerProfile));
            return Path.Combine(playerProfile, "tester-profile");
        }

        static bool Contains(string value, string search) => value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

        static void Visit(object value, string path, string key, string source, string title,
            Dictionary<string, string> names, HashSet<string> seen, List<Dictionary<string, object>> entries)
        {
            string text = value as string;
            if (text != null)
            {
                if (!Readable(key, text) || !seen.Add(text)) return;
                entries.Add(C.Obj("id", path, "title", title + " · " + path, "text", text, "source", source));
                return;
            }
            var map = value as Dictionary<string, object>;
            if (map != null)
            {
                title = Heading(map, title, names);
                foreach (var pair in map)
                {
                    if (TechnicalFields.Contains(pair.Key)) continue;
                    string person;
                    string childTitle = names.TryGetValue(pair.Key, out person) ? WithTitle(title, person) : title;
                    Visit(pair.Value, path + "." + Escape(pair.Key), pair.Key, source, childTitle, names, seen, entries);
                }
                return;
            }
            var list = value as List<object>;
            if (list != null)
                for (int index = 0; index < list.Count; index++)
                    Visit(list[index], path + "[" + index + "]", key, source, title, names, seen, entries);
        }

        static string Heading(Dictionary<string, object> map, string parent, Dictionary<string, string> names)
        {
            string named;
            if (names.TryGetValue(D.S(map, "npc", D.S(map, "id")), out named)) parent = WithTitle(parent, named);
            string heading = D.S(map, "title", D.S(map, "name"));
            return !string.IsNullOrWhiteSpace(heading) && Readable("title", heading) ? WithTitle(parent, heading) : parent;
        }

        static string WithTitle(string parent, string current)
            => parent == current || parent.EndsWith(" · " + current, StringComparison.Ordinal) ? parent : parent + " · " + current;

        // Escape separators so even arbitrary dictionary keys retain distinct catalog paths.
        static string Escape(string key) => key.Replace("\\", "\\\\").Replace(".", "\\.").Replace("[", "\\[").Replace("]", "\\]");

        static bool Readable(string key, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            if (NarrativeFields.Contains(key)) return true;
            // Dynamic reaction/outcome dictionaries do not share a fixed field schema.
            // Their prose is Russian; technical identifiers and asset paths are not.
            foreach (char letter in text)
                if (letter >= 'А' && letter <= 'я' || letter == 'Ё' || letter == 'ё') return true;
            return false;
        }
    }
}
