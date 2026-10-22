using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class CampaignContentTests
{
    static int checks, failures;

    public static int Main()
    {
        try
        {
            var content = GameContent.Load("Assets/StreamingAssets");
            var campaign = M(content, "campaign");
            var events = L(content, "events").Select(M).ToList();
            var stories = L(content, "character_stories").Select(M).ToList();
            Check(campaign.Count > 0, "GameContent.Load overlays a campaign payload");
            Check(events.Count > 0 && stories.Count == 16, "Loaded runtime content has events and 16 personal stories");
            ValidateNoHiddenTruth(campaign, "campaign");
            ValidateEvents(content, events);
            ValidateVisitorSlots(content, campaign);
            ValidateStories(content, stories);
            ValidateArtwork(content);
            ValidateBranches(campaign, events, stories);
            ValidateFinale(campaign);
        }
        catch (Exception error)
        {
            Fail("unexpected exception: " + error);
        }
        Console.WriteLine("Campaign content checks: " + checks + "; failures: " + failures);
        return failures == 0 ? 0 : 1;
    }

    static Dictionary<string, object> M(Dictionary<string, object> map, string key)
    { return map.ContainsKey(key) ? D.Map(map[key]) : new Dictionary<string, object>(); }
    static Dictionary<string, object> M(object value) { return D.Map(value); }
    static List<object> L(Dictionary<string, object> map, string key)
    { return map.ContainsKey(key) ? D.List(map[key]) : new List<object>(); }
    static string S(Dictionary<string, object> map, string key, string fallback = "")
    { return D.S(map, key, fallback); }
    static int I(Dictionary<string, object> map, string key, int fallback = 0)
    { return D.I(map, key, fallback); }
    static bool B(Dictionary<string, object> map, string key)
    { return D.B(map, key); }
    static void Check(bool condition, string label)
    { checks++; if (!condition) Fail(label); }
    static void Fail(string label)
    { failures++; Console.WriteLine("FAIL: " + label); }

    static void ValidateEvents(Dictionary<string, object> content, List<Dictionary<string, object>> events)
    {
        var ids = events.Select(x => S(x, "id")).ToList();
        Check(ids.All(x => x != "") && ids.Distinct(StringComparer.Ordinal).Count() == ids.Count,
            "Overlay and legacy event IDs are nonempty and unique");
        var npcIds = L(content, "npcs").Select(M).Select(x => S(x, "id")).ToHashSet(StringComparer.Ordinal);
        var resourceIds = M(content, "resources").Keys.ToHashSet(StringComparer.Ordinal);
        foreach (var entry in events)
        {
            string id = S(entry, "id");
            if (S(entry, "type") == "visitor")
            {
                Check(npcIds.Contains(S(entry, "npc")), id + " visitor points to a known NPC");
                continue;
            }
            var choices = L(entry, "choices").Select(M).ToList();
            if (choices.Count == 0) continue; // Authored observation-only entries are valid.
            Check(choices.All(x => S(x, "text") != ""), id + " choices have player-facing text");
            var sceneResidents = L(M(entry, "conditions"), "residents").Select(Convert.ToString).ToHashSet(StringComparer.Ordinal);
            foreach (var choice in choices)
                Check(M(M(choice, "effects"), "npcs").Keys.All(sceneResidents.Contains),
                    id + " only applies character effects to residents present in its scene");
            foreach (var choice in choices) ValidateEffects(M(choice, "effects"), npcIds, resourceIds, id + "/choice");
            ValidateNoHiddenTruth(entry, id);
        }
    }

    static void ValidateEffects(Dictionary<string, object> effects, HashSet<string> npcIds,
        HashSet<string> resourceIds, string context)
    {
        var known = new HashSet<string>(new[] { "resources", "flags", "sanity", "npcs" }, StringComparer.Ordinal);
        Check(effects.Keys.All(known.Contains), context + " uses only supported effect groups");
        foreach (var pair in M(effects, "resources"))
            Check(resourceIds.Contains(pair.Key) && Number(pair.Value), context + " uses known numeric resource " + pair.Key);
        foreach (var pair in M(effects, "flags"))
            Check(pair.Key != "" && (pair.Value is bool || pair.Value is string || Number(pair.Value)), context + " uses serializable flag " + pair.Key);
        if (effects.ContainsKey("sanity")) Check(Number(effects["sanity"]), context + " sanity delta is numeric");
        foreach (var npc in M(effects, "npcs"))
        {
            var changes = D.Map(npc.Value);
            var attributes = new HashSet<string>(new[] { "health", "fatigue", "trust", "hunger" }, StringComparer.Ordinal);
            Check(npcIds.Contains(npc.Key) && changes.Count > 0 && changes.Keys.All(attributes.Contains)
                && changes.Values.All(Number), context + " uses known numeric NPC effects for " + npc.Key);
        }
    }

    static bool Number(object value)
    {
        if (value == null || value is bool) return false;
        try { Convert.ToDouble(value); return true; } catch { return false; }
    }

    static void ValidateVisitorSlots(Dictionary<string, object> content, Dictionary<string, object> campaign)
    {
        var arrivals = L(campaign, "arrivals").Select(M).ToList();
        Check(arrivals.Count > 0, "Campaign has scheduled visitor slots");
        Check(arrivals.Select(x => S(x, "id")).All(x => x != "")
            && arrivals.Select(x => S(x, "id")).Distinct(StringComparer.Ordinal).Count() == arrivals.Count,
            "Visitor arrivals have unique IDs");
        var npcIds = L(content, "npcs").Select(M).Select(x => S(x, "id")).ToHashSet(StringComparer.Ordinal);
        Check(arrivals.All(x => npcIds.Contains(S(x, "npc"))), "Every scheduled visitor exists in the loaded NPC roster");
        Check(arrivals.All(x => { int minute = I(x, "minute", -1); return minute >= 0 && (minute < 420 || minute >= 1200); }),
            "Every visitor slot is in the authored overnight window");
        Check(arrivals.All(x => I(x, "day") >= 1 && I(x, "slot", -1) >= 0), "Arrival day and slot are valid");
        Check(arrivals.GroupBy(x => I(x, "day") + ":" + I(x, "slot")).All(g => g.Count() == 1),
            "A night slot never contains two arrivals");

        int perNight = Math.Max(1, I(M(campaign, "rules"), "max_ordinary_per_night", 2));
        var ordinaryCounts = arrivals.Where(x => !B(x, "host"))
            .GroupBy(x => I(x, "day")).Select(g => g.Count());
        Check(ordinaryCounts.All(x => x <= perNight), "Ordinary visitor arrivals respect the campaign nightly limit");
    }

    static void ValidateStories(Dictionary<string, object> content, List<Dictionary<string, object>> stories)
    {
        var npcIds = L(content, "npcs").Select(M).Select(x => S(x, "id")).ToHashSet(StringComparer.Ordinal);
        Check(stories.Select(x => S(x, "npc")).Distinct(StringComparer.Ordinal).Count() == 16,
            "The 16 story arcs belong to distinct NPCs");
        Check(stories.All(x => npcIds.Contains(S(x, "npc"))), "Every personal story points to a known NPC");
        Check(stories.All(x => S(x, "voice") != "")
            && stories.Select(x => S(x, "voice")).Distinct(StringComparer.Ordinal).Count() == 16,
            "Each of the 16 characters has an individual voice description");
        foreach (var story in stories)
        {
            string npc = S(story, "npc");
            var scenes = L(story, "scenes").Select(M).ToList();
            var sceneIds = scenes.Select(x => S(x, "id")).ToHashSet(StringComparer.Ordinal);
            Check(sceneIds.Count == scenes.Count && sceneIds.All(x => x != ""), npc + " scene IDs are unique and present");
            var produced = new HashSet<string>(StringComparer.Ordinal);
            foreach (var scene in scenes)
            {
                produced.Add("story_done_" + npc + "_" + S(scene, "id"));
                foreach (var choice in L(scene, "choices").Select(M))
                {
                    var effects = M(choice, "effects");
                    ValidateEffects(effects, npcIds, M(content, "resources").Keys.ToHashSet(StringComparer.Ordinal), npc + "/story");
                    foreach (var flag in M(effects, "flags").Keys) produced.Add(flag);
                    string next = S(choice, "next");
                    Check(next == "" || sceneIds.Contains(next), npc + " choice next target is reachable: " + next);
                }
            }
            foreach (var scene in scenes)
                foreach (var required in L(scene, "requires").Select(Convert.ToString))
                    Check(produced.Contains(required), npc + " scene requirement has a producing branch: " + required);
            foreach (var scene in scenes) ValidateNoHiddenTruth(scene, npc + "/" + S(scene, "id"));
        }
    }

    static void ValidateArtwork(Dictionary<string, object> content)
    {
        int references = 0;
        foreach (var entry in L(content, "events").Select(M))
        {
            string path = S(entry, "artwork");
            if (path == "") continue;
            references++;
            Check(File.Exists(Path.Combine("Assets/Resources", path.Replace('/', Path.DirectorySeparatorChar) + ".png")),
                "Event artwork exists as a Resources PNG: " + path);
        }
        var exterior = M(content, "exterior");
        foreach (string view in new[] { "garden", "neighbor" })
            foreach (var stage in L(exterior, view).Select(M))
            {
                string path = S(stage, "art");
                if (path == "") continue;
                references++;
                Check(!path.StartsWith("Art/Exterior/", StringComparison.Ordinal),
                    "Exterior art is a basename because ExteriorSystem adds its folder prefix: " + path);
                string full = Path.Combine("Assets/Resources/Art/Exterior", path.Replace('/', Path.DirectorySeparatorChar) + ".png");
                Check(File.Exists(full), "Exterior artwork exists as a Resources PNG: " + path);
            }
        Check(references > 0, "Loaded runtime content exposes artwork references for validation");
    }

    static void ValidateBranches(Dictionary<string, object> campaign, List<Dictionary<string, object>> events,
        List<Dictionary<string, object>> stories)
    {
        var expansionRoot = D.Map(Json.Parse(File.ReadAllText("Assets/StreamingAssets/expanded-events.json")));
        var expandedIds = L(expansionRoot, "events").Select(M).Select(x => S(x, "id")).ToHashSet(StringComparer.Ordinal);
        var producers = new List<Dictionary<string, object>>();
        foreach (var entry in events)
        {
            var effects = L(entry, "choices").Select(M).Select(x => M(x, "effects"));
            producers.AddRange(effects.Select(x => M(x, "flags")));
            foreach (var key in L(entry, "flags_set").Select(Convert.ToString)) producers.Add(new Dictionary<string, object> { [key] = true });
        }
        // A gated scene must have at least one authored effect that can satisfy its exact flag value.
        foreach (var entry in events.Where(x => expandedIds.Contains(S(x, "id"))))
        {
            foreach (var condition in M(M(entry, "conditions"), "flags"))
                Check(producers.Any(x => x.ContainsKey(condition.Key) && Equals(x[condition.Key], condition.Value)),
                    S(entry, "id") + " condition has a reachable flag-setting choice: " + condition.Key);
            foreach (var required in L(entry, "flags_required").Select(Convert.ToString))
                Check(producers.Any(x => x.ContainsKey(required)), S(entry, "id") + " required flag has a producer: " + required);
        }
        Check(expandedIds.Count > 0 && expandedIds.All(id => events.Any(x => S(x, "id") == id)),
            "Every expanded event is present after GameContent overlay loading");

        var storyFlags = new HashSet<string>(StringComparer.Ordinal);
        foreach (var story in stories)
            foreach (var scene in L(story, "scenes").Select(M))
                foreach (var choice in L(scene, "choices").Select(M))
                    foreach (var flag in M(M(choice, "effects"), "flags").Keys) storyFlags.Add(flag);
        Check(storyFlags.Count > 0, "Personal story choices produce path flags for later scenes");
        Check(L(campaign, "arrivals").Count > 0, "Campaign overlay reaches the scheduled visitor branch");
    }

    static void ValidateFinale(Dictionary<string, object> campaign)
    {
        var finale = M(campaign, "finale");
        Check(I(finale, "start_day", 99) >= 12 && I(finale, "start_day", 99) <= 14
            && I(finale, "end_day", 0) >= 12, "Finale gate starts no earlier than day 12");
        Check(L(finale, "routes").Count >= 2, "Finale offers at least two routes");
        var state = C.Obj("day", I(finale, "start_day", 12), "flags", C.Obj(), "resources", C.Obj(), "player", C.Obj("health", 100));
        var result = CampaignSystem.Finale(state, campaign);
        Check(B(result, "available"), "CampaignSystem exposes the finale from its configured start day");
    }

    static void ValidateNoHiddenTruth(Dictionary<string, object> value, string context)
    {
        foreach (var pair in value)
        {
            string key = pair.Key.ToLowerInvariant();
            Check(key != "hidden_truth" && key != "truth_revealed" && key != "reveal_entity" && key != "true_identity",
                context + " does not contain an explicit hidden-truth payload");
            if (pair.Value is Dictionary<string, object>) ValidateNoHiddenTruth(D.Map(pair.Value), context);
            else if (pair.Value is List<object>)
                foreach (var item in D.List(pair.Value))
                    if (item is Dictionary<string, object>) ValidateNoHiddenTruth(D.Map(item), context);
        }
    }
}
