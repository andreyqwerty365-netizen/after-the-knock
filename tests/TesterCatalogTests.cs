using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AfterTheKnock;

public static class TesterCatalogTests
{
    static int checks, failures;
    static Type catalog;
    static void Check(bool value, string label)
    {
        checks++;
        if (!value) { failures++; Console.WriteLine("FAIL: " + label); }
    }
    static List<Dictionary<string, object>> Texts(Dictionary<string, object> content, string query = "")
        => (List<Dictionary<string, object>>)catalog.GetMethod("Texts").Invoke(null, new object[] { content, query });
    static string Profile(string directory)
        => (string)catalog.GetMethod("ProfileDirectory").Invoke(null, new object[] { directory });
    static IEnumerable<string> NarrativeLeaves(object value, params string[] fields)
    {
        var map = value as Dictionary<string, object>;
        if (map != null)
        {
            foreach (var pair in map)
            {
                string text = pair.Value as string;
                if (text != null && fields.Contains(pair.Key) && !string.IsNullOrWhiteSpace(text)) yield return text;
                foreach (string nested in NarrativeLeaves(pair.Value, fields)) yield return nested;
            }
        }
        var list = value as List<object>;
        if (list != null) foreach (var item in list) foreach (string text in NarrativeLeaves(item, fields)) yield return text;
    }
    static IEnumerable<string> AllStrings(object value)
    {
        string text = value as string;
        if (text != null) { if (!string.IsNullOrWhiteSpace(text)) yield return text; yield break; }
        var map = value as Dictionary<string, object>;
        if (map != null) foreach (var item in map.Values) foreach (string leaf in AllStrings(item)) yield return leaf;
        var list = value as List<object>;
        if (list != null) foreach (var item in list) foreach (string leaf in AllStrings(item)) yield return leaf;
    }
    static void RealContent()
    {
        var content = GameContent.Load("Assets/StreamingAssets");
        var entries = Texts(content);
        var actual = new HashSet<string>(entries.Select(e => D.S(e, "text")), StringComparer.Ordinal);
        Check(entries.Count > 1000, "catalog contains the full authored content rather than a small preview");
        Check(entries.Select(e => D.S(e, "id")).Distinct().Count() == entries.Count, "every catalog path is unique");
        Check(actual.Count == entries.Count, "identical full text is represented once");
        Check(entries.All(e => !string.IsNullOrWhiteSpace(D.S(e, "title")) && content.ContainsKey(D.S(e, "source")) && D.S(e, "id").StartsWith(D.S(e, "source"), StringComparison.Ordinal)), "entries have usable titles and real root source paths");

        foreach (var person in C.L(content, "npcs").Select(D.Map))
        {
            string name = D.S(person, "name");
            foreach (string text in NarrativeLeaves(D.Get(person, "dialogue"), "text").Concat(AllStrings(D.Get(person, "reactions"))))
                Check(actual.Contains(text), "full dialogue/reaction is available: " + D.S(person, "id"));
            string description = D.S(person, "description");
            if (description != "") Check(entries.Any(e => D.S(e, "text") == description && D.S(e, "title").Contains(name)), "character title identifies " + name);
        }
        var stages = C.L(C.M(content, "mainline"), "stages").Select(D.Map).ToList();
        Check(stages.Count > 20, "real mainline stages loaded");
        foreach (var stage in stages)
        {
            foreach (string text in NarrativeLeaves(stage, "text", "result", "opening", "description", "objective", "reply", "npc_reply"))
                Check(actual.Contains(text), "mainline text/variant/outcome is complete: " + D.S(stage, "id"));
            foreach (var action in C.L(stage, "actions").Select(D.Map))
            {
                string result = D.S(action, "result");
                if (result != "") Check(entries.Any(e => D.S(e, "text") == result && D.S(e, "title").Contains(D.S(stage, "title"))), "outcome title identifies its authored stage: " + D.S(stage, "id"));
            }
        }
        foreach (string root in new[] { "events", "campaign", "narrative", "character_stories", "modernization", "development", "horror", "story_evolution", "house_memory" })
        {
            var expected = NarrativeLeaves(D.Get(content, root), "text", "result", "opening", "body", "epilogue", "npc_reply", "reply", "answer", "approach", "door_text", "fallback", "fallback_tired", "fallback_isolated", "aftermath", "message").Distinct().ToList();
            Check(expected.Count > 0, "authored source loaded: " + root);
            foreach (string text in expected) Check(actual.Contains(text), "complete authored text from " + root);
        }
        var thoughts = NarrativeLeaves(D.Get(content, "house_memory"), "body", "epilogue").Where(s => s.StartsWith("Я ", StringComparison.Ordinal)).ToList();
        Check(thoughts.Count > 20 && thoughts.All(actual.Contains), "loaded inner voice includes full thoughts and choice epilogues");
        var epilogues = AllStrings(C.M(C.M(content, "house_memory"), "mainline_epilogues")).ToList();
        Check(epilogues.Count > 0 && epilogues.All(actual.Contains), "inner voice in keyed mainline epilogues is available");
        Check(!entries.Any(e => D.S(e, "text") == "Art/Events/night_watch" || D.S(e, "text") == "bunker_truth" || D.S(e, "text") == "mainline_round"), "technical ids and asset paths are excluded");
        var filtered = Texts(content, "ПеРеДаТь: ВоДа ЕсТь");
        Check(filtered.Any(e => D.S(e, "text").Contains("Передать: вода есть")), "case insensitive Russian text filter");
        Check(Texts(content, "ДВА СЕАНСА, ОДНО ОБЕЩАНИЕ").Any(e => D.S(e, "text") == D.S(D.Map(C.L(stages[0], "actions")[0]), "result")), "filter also searches stage titles");
        Check(Texts(content, "HOUSE_MEMORY").Count > 20, "filter also searches source names");
        Check(Texts(content, "missing-" + Guid.NewGuid().ToString("N")).Count == 0, "nonmatching filter yields an empty catalog");
    }
    static void StructuredFixture()
    {
        string full = "Полный текст.\n\nВторая строка остаётся целой.";
        var content = C.Obj(
            "npcs", new List<object> { C.Obj("id", "vera", "name", "Вера", "dialogue", new List<object> { C.Obj("text", full) }, "reactions", C.Obj("hungry", "Мне нужна вода.")) },
            "narrative", C.Obj("characters", C.Obj("vera", C.Obj("greeting", full, "reply", "A complete English reply.")), "flags", C.Obj("ignored", "Технический флаг")),
            "opening", new List<object> { C.Obj("title", "Пробуждение", "text", "Я снова слышу дверь.", "id", "opening-id", "room", "Техническая комната", "action", "tune_radio", "resource", "Audio/Voice", "path", "Технический путь") },
            "house_memory", C.Obj("mainline_epilogues", C.Obj("route:choice", "Я помню сделанный выбор.")),
            "modernization", C.Obj("character_epilogues", new List<object> { C.Obj("npc", "vera", "action", "Вера несёт список имён.") }));
        var entries = Texts(content);
        Check(entries.Count(e => D.S(e, "text") == full) == 1, "duplicates preserve the complete original text");
        Check(D.S(entries.First(e => D.S(e, "text") == full), "source") == "npcs" && D.S(entries.First(e => D.S(e, "text") == full), "title").Contains("Вера"), "first useful character heading survives duplicate overlays");
        Check(entries.Any(e => D.S(e, "text") == "A complete English reply."), "explicit narrative fields support text without Cyrillic");
        Check(entries.Any(e => D.S(e, "text") == "Я снова слышу дверь." && D.S(e, "title").Contains("Пробуждение")), "opening title and full first person text are available");
        Check(entries.Any(e => D.S(e, "text") == "Я помню сделанный выбор."), "arbitrary outcome keys can contain inner voice");
        Check(entries.Any(e => D.S(e, "text") == "Вера несёт список имён."), "epilogue action is prose rather than a technical command");
        Check(!entries.Any(e => D.S(e, "text").StartsWith("Техническ", StringComparison.Ordinal) || D.S(e, "text") == "tune_radio" || D.S(e, "text") == "opening-id" || D.S(e, "text") == "Audio/Voice" || D.S(e, "text") == "vera"), "technical fields and flag subtrees never become prose");
        Check(Texts(content, "  ПОЛНЫЙ ТЕКСТ  ").Count == 1, "search trims incidental whitespace");
        Check(Texts(null).Count == 0 && Texts(C.Obj()).Count == 0, "empty content is safe");
        Check(Texts(content, null).Count == entries.Count, "null search behaves as an empty search");
    }
    static void IsolatedProfile()
    {
        string root = Path.Combine(Path.GetTempPath(), "tester-profile-check-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            string playerSave = Path.Combine(root, "save.json");
            File.WriteAllText(playerSave, "original-player-save");
            string tester = Profile(root);
            Check(tester == Path.Combine(root, "tester-profile"), "tester profile is a separate fixed child directory");
            Check(Profile(root + Path.DirectorySeparatorChar) == tester, "a trailing separator does not change the profile");
            Directory.CreateDirectory(tester);
            File.WriteAllText(Path.Combine(tester, "save.json"), "independent-tester-save");
            Check(File.ReadAllText(playerSave) == "original-player-save" && File.ReadAllText(Path.Combine(tester, "save.json")) == "independent-tester-save", "tester writes cannot overwrite the player save");
        }
        finally { Directory.Delete(root, true); }
    }
    public static int Main()
    {
        catalog = typeof(GameContent).Assembly.GetType("AfterTheKnock.TesterCatalog");
        Check(catalog != null, "TesterCatalog API is implemented");
        if (catalog != null) { RealContent(); StructuredFixture(); IsolatedProfile(); }
        Console.WriteLine("Tester catalog: " + checks + " checks, " + failures + " failures");
        return failures == 0 ? 0 : 1;
    }
}
