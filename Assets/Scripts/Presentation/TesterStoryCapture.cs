using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        IEnumerator TesterCaptureLatestStories()
        {
            int tested = 0;
            foreach (var scenario in testerStoryScenarios)
            {
                string id = scenario.Key;
                testerCaptureContext = "latest/story/" + id;
                testerCategory = "latest";
                OpenTesterMenu();
                yield return null;
                Canvas.ForceUpdateCanvases();
                var button = modalUI.GetComponentsInChildren<Button>().SingleOrDefault(b => b.name == "Choice: " + scenario.Value);
                if (!TesterCaptureCheck(button != null, "New story is available in the actual latest catalog: " + id)) continue;
                var scroll = button.GetComponentInParent<ScrollRect>();
                if (scroll != null)
                {
                    var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, button.GetComponent<RectTransform>());
                    float delta = scroll.viewport.rect.center.y - bounds.center.y;
                    var shift = scroll.content.parent.InverseTransformVector(scroll.viewport.TransformVector(new Vector3(0, delta, 0)));
                    scroll.content.anchoredPosition += new Vector2(shift.x, shift.y);
                    scroll.velocity = Vector2.zero;
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                }
                if (!TesterCaptureCheck(CaptureClick(button.gameObject), "Real pointer opens latest story " + id)) continue;
                testerCaptureScenarios++;
                yield return new WaitForSecondsRealtime(.6f);
                if (!TesterCapturePanel(testerStoryPanels[id])) continue;
                TesterCaptureCheck(testerLastCategory == "latest" && testerLastId == id, "Restart and feedback retain direct story identity");
                TesterCaptureCheck(Str(Model.State, "ending") == "" && List(Get(Model.Content, "events")).Count > 0, "Direct story remains unfinished and preserves authored events");
                TesterCaptureCheck(CaptureAudioPolicy.Muted, "Story tester output stays muted");
                // A hidden Player has no automatic camera render; exercise the same
                // inspection cameras explicitly, as the dedicated episode captures do.
                if (id.StartsWith("story_hatch_", StringComparison.Ordinal))
                {
                    storyHatchStage?.Render();
                    TesterCaptureStoryImage(storyHatchStage?.Eye, id);
                }
                if (id == "story_pump")
                {
                    storyPumpStage?.Render();
                    TesterCaptureStoryImage(storyPumpStage?.Eye, id);
                }
                yield return TesterCaptureFrame("latest_" + id);
                yield return TesterCaptureLatestFeedback(id);
                tested++;
            }
            testerCaptureCounts["latest_story"] = tested;
            testerCaptureCounts["latest_story_feedback"] = tested;
            TesterCaptureCheck(tested == testerStoryScenarios.Count, "Every new story opens through the actual catalog and resumes after feedback");
        }

        void TesterCaptureStoryImage(Camera eye, string id)
        {
            if (!TesterCaptureCheck(eye != null && eye.enabled && eye.targetTexture != null && eye.targetTexture.IsCreated(), "Actual inspection camera renders " + id)) return;
            var previous = RenderTexture.active;
            var target = eye.targetTexture;
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                pixels.Apply();
                float low = 1, high = 0;
                for (int y = 1; y < 20; y++)
                    for (int x = 1; x < 20; x++)
                    {
                        var color = pixels.GetPixelBilinear(x / 20f, y / 20f);
                        float brightness = color.r * .2126f + color.g * .7152f + color.b * .0722f;
                        low = Mathf.Min(low, brightness); high = Mathf.Max(high, brightness);
                    }
                TesterCaptureCheck(high - low > .03f, "Inspection viewport contains the actual visible object: " + id);
            }
            finally { RenderTexture.active = previous; Destroy(pixels); }
        }
    }
}
