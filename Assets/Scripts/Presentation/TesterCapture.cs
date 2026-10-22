using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string testerCaptureDirectory, testerCaptureContext;
        int testerCaptureChecks, testerCaptureScenarios;
        readonly List<object> testerCaptureFailures = new List<object>();
        readonly List<string> testerCaptureImages = new List<string>();
        readonly Dictionary<string, object> testerCaptureCounts = new Dictionary<string, object>();

        // Drive nested test iterators ourselves so an exception cannot silently abandon
        // the player process. Unity still owns frame and real-time yield instructions.
        IEnumerator CaptureTester(string directory)
        {
            testerCaptureDirectory = directory;
            testerCaptureContext = "startup";
            testerCaptureChecks = testerCaptureScenarios = 0;
            testerCaptureFailures.Clear();
            testerCaptureImages.Clear();
            testerCaptureCounts.Clear();
            var stack = new Stack<IEnumerator>();
            stack.Push(CaptureTesterSteps());
            while (stack.Count > 0)
            {
                object next = null;
                bool advanced = false;
                Exception failure = null;
                try
                {
                    advanced = stack.Peek().MoveNext();
                    if (advanced) next = stack.Peek().Current;
                }
                catch (Exception error) { failure = error; }
                if (failure != null)
                {
                    TesterCaptureCheck(false, "Unexpected exception: " + failure);
                    TesterCaptureFinish();
                    yield break;
                }
                if (!advanced) { stack.Pop(); continue; }
                var nested = next as IEnumerator;
                if (nested != null && !(next is CustomYieldInstruction)) stack.Push(nested);
                else yield return next;
            }
        }

        bool TesterCaptureCheck(bool condition, string message)
        {
            testerCaptureChecks++;
            if (condition) return true;
            testerCaptureFailures.Add(AfterTheKnock.C.Obj("context", testerCaptureContext, "message", message,
                "panel", TesterCurrentPanel, "focus", FocusId, "mainline", Model == null ? AfterTheKnock.C.Obj() : Model.MainlineSnapshot()));
            Debug.LogWarning("TESTER_CHECK_FAIL: " + testerCaptureContext + ": " + message);
            return false;
        }

        bool TesterCapturePanel(string expected = "", bool requirePanel = true)
        {
            bool panel = TesterCurrentPanel != "tester_error";
            if (expected.Length > 0) panel &= TesterCurrentPanel == expected;
            if (requirePanel) panel &= modalUI != null && TesterCurrentPanel.Length > 0 && TesterCurrentPanel != "tester";
            bool populated = !requirePanel || modalUI != null && modalUI.GetComponentsInChildren<Text>().Any(t => t.gameObject.activeInHierarchy && t.text.Length > 10);
            return TesterCaptureCheck(panel && populated,
                "Expected " + (expected.Length > 0 ? expected : requirePanel ? "a populated scenario panel" : "a world scenario") + "; got " + TesterCurrentPanel);
        }

        void TesterCaptureFinish()
        {
            testerCaptureCounts["checks"] = testerCaptureChecks;
            testerCaptureCounts["scenarios"] = testerCaptureScenarios;
            testerCaptureCounts["screenshots"] = testerCaptureImages.Count;
            testerCaptureCounts["failures"] = testerCaptureFailures.Count;
            try
            {
                if (!string.IsNullOrWhiteSpace(testerCaptureDirectory))
                {
                    Directory.CreateDirectory(testerCaptureDirectory);
                    var evidence = AfterTheKnock.C.Obj("counts", testerCaptureCounts, "failures", testerCaptureFailures,
                        "context", testerCaptureContext, "panel", TesterCurrentPanel, "focus", FocusId,
                        "screenshots", testerCaptureImages.Select(s => (object)s).ToList(),
                        "state", Model == null ? AfterTheKnock.C.Obj() : Model.State,
                        "visible_buttons", modalUI == null ? new List<object>() : modalUI.GetComponentsInChildren<Button>().Select(b => (object)b.name).ToList());
                    File.WriteAllText(Path.Combine(testerCaptureDirectory, testerCaptureFailures.Count > 0 ? "tester-diagnostic.json" : "tester-results.json"), Json.Stringify(evidence));
                }
            }
            catch (Exception error)
            {
                testerCaptureFailures.Add(AfterTheKnock.C.Obj("context", "diagnostic", "message", error.ToString()));
                Debug.LogError("TESTER_DIAGNOSTIC_FAIL: " + error);
            }
            if (testerCaptureFailures.Count > 0)
            {
                Debug.LogError("TESTER_PLAYER_FAIL: " + testerCaptureFailures.Count + " failures; " + Json.Stringify(testerCaptureCounts));
                Application.Quit(1);
            }
            else
            {
                Debug.Log("TESTER_PLAYER_OK: " + Json.Stringify(testerCaptureCounts));
                Application.Quit(0);
            }
        }

        IEnumerator TesterCaptureFrame(string name)
        {
            Canvas.ForceUpdateCanvases();
            yield return null;
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(testerCaptureDirectory, name + ".png");
            CaptureBasementFrame(path);
            yield return null;
            yield return null;
            yield return new WaitForSecondsRealtime(.25f);
            for (int attempt = 0; attempt < 20 && (!File.Exists(path) || new FileInfo(path).Length < 1024); attempt++)
                yield return new WaitForSecondsRealtime(.15f);
            if (!TesterCaptureCheck(File.Exists(path) && new FileInfo(path).Length > 1024, "Screenshot saved: " + name)) yield break;
            byte[] bytes = File.ReadAllBytes(path);
            bool png = TesterCaptureCheck(bytes.Length > 8 && bytes[0] == 137 && bytes[1] == 80 && bytes[2] == 78 && bytes[3] == 71, "Screenshot is a real PNG: " + name);
            if (png && TesterCaptureVisibleImage(bytes, name)) testerCaptureImages.Add(name + ".png");
        }

        bool TesterCaptureVisibleImage(byte[] bytes, string name)
        {
            var decoded = new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                if (!TesterCaptureCheck(decoded.LoadImage(bytes) && decoded.width == Screen.width && decoded.height == Screen.height, "Screenshot decodes at the render resolution: " + name)) return false;
                float darkest = 1f, lightest = 0f;
                int bright = 0, samples = 0;
                for (int y = 0; y < decoded.height; y += Math.Max(1, decoded.height / 80))
                    for (int x = 0; x < decoded.width; x += Math.Max(1, decoded.width / 120))
                    {
                        var pixel = decoded.GetPixel(x, y);
                        float luminance = pixel.r * .2126f + pixel.g * .7152f + pixel.b * .0722f;
                        darkest = Mathf.Min(darkest, luminance);
                        lightest = Mathf.Max(lightest, luminance);
                        if (luminance > .12f) bright++;
                        samples++;
                    }
                float fraction = (float)bright / Math.Max(1, samples), contrast = lightest - darkest;
                return TesterCaptureCheck(fraction >= .002f && contrast >= .06f,
                    "Screenshot contains a visible, nonflat image: " + name + "; bright=" + fraction.ToString("F4") + "; contrast=" + contrast.ToString("F4"));
            }
            finally { Destroy(decoded); }
        }

        object TesterCaptureFeedbackCall(string methodName, params object[] arguments)
        {
            var method = typeof(ShelterView).GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (!TesterCaptureCheck(method != null, "Feedback API is available: " + methodName)) return null;
            return method.Invoke(this, arguments);
        }

        bool TesterCaptureFeedbackImages(string screenshotPath, string annotatedPath, Rect area)
        {
            if (!TesterCaptureCheck(Path.IsPathRooted(screenshotPath) && Path.IsPathRooted(annotatedPath) && File.Exists(screenshotPath) && File.Exists(annotatedPath), "Feedback stores both PNG files at absolute paths")) return false;
            byte[] originalBytes = File.ReadAllBytes(screenshotPath), annotatedBytes = File.ReadAllBytes(annotatedPath);
            using (var hash = SHA256.Create())
                TesterCaptureCheck(!hash.ComputeHash(originalBytes).SequenceEqual(hash.ComputeHash(annotatedBytes)), "The annotation changes the screenshot SHA256");
            bool originalVisible = TesterCaptureVisibleImage(originalBytes, "feedback/screenshot");
            bool annotatedVisible = TesterCaptureVisibleImage(annotatedBytes, "feedback/annotated");
            var original = new Texture2D(2, 2, TextureFormat.RGB24, false);
            var annotated = new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                if (!original.LoadImage(originalBytes) || !annotated.LoadImage(annotatedBytes)) return TesterCaptureCheck(false, "Feedback images can be decoded for the highlight comparison");
                if (!TesterCaptureCheck(original.width == annotated.width && original.height == annotated.height, "Original and annotated feedback images have equal dimensions")) return false;
                int left = Mathf.Clamp(Mathf.FloorToInt(area.xMin * annotated.width), 0, annotated.width - 1);
                int right = Mathf.Clamp(Mathf.CeilToInt(area.xMax * annotated.width), 0, annotated.width - 1);
                int bottom = Mathf.Clamp(Mathf.FloorToInt(area.yMin * annotated.height), 0, annotated.height - 1);
                int top = Mathf.Clamp(Mathf.CeilToInt(area.yMax * annotated.height), 0, annotated.height - 1);
                int highlighted = 0;
                for (int y = bottom; y <= top; y += 2)
                    for (int x = left; x <= right; x += 2)
                    {
                        Color before = original.GetPixel(x, y), after = annotated.GetPixel(x, y);
                        if (after.r > .9f && after.g < .1f && after.b < .1f && Mathf.Abs(before.r - after.r) + Mathf.Abs(before.g - after.g) + Mathf.Abs(before.b - after.b) > .1f) highlighted++;
                    }
                bool highlight = TesterCaptureCheck(highlighted >= 20, "The selected bottom-left rectangle contains visible red highlight pixels: " + highlighted);
                return originalVisible && annotatedVisible && highlight;
            }
            finally { Destroy(original); Destroy(annotated); }
        }

        IEnumerator TesterCaptureFeedback()
        {
            testerCaptureContext = "feedback/generator";
            LaunchTesterScenario("mechanics", "generator");
            testerCaptureScenarios++;
            yield return null;
            yield return new WaitForSecondsRealtime(.15f);
            TesterCapturePanel("item");
            ItemInput("isolate");
            Map(Get(Model.State,"flags"))["generator_wrench_owned"]=true;
            ItemInput("tool",Payload("tool","wrench"));
            ItemInput("turn",Payload("delta",35));
            TesterCaptureCheck(Math.Abs(Float(Model.InteractionSnapshot(),"tightening")-35)<.001,"Feedback fixture has actual unfinished generator work");
            var panelObjectBefore=modalUI;
            var cameraPositionBefore=World.Eye.transform.position;
            var cameraRotationBefore=World.Eye.transform.rotation;
            float cameraFovBefore=World.Eye.fieldOfView,presentationTimeBefore=TesterPresentationTime;
            string categoryBefore = testerLastCategory, idBefore = testerLastId;
            string stateBefore = Json.Stringify(Model.State), panelBefore = TesterCurrentPanel, focusBefore = FocusId;
            var open = typeof(ShelterView).GetMethod("OpenTesterFeedback", BindingFlags.Instance | BindingFlags.Public);
            if (!TesterCaptureCheck(open != null, "Public feedback editor API exists")) yield break;
            var feedbackButton=testerToolbar.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Choice: Замечание · F2");
            if(!TesterCaptureCheck(feedbackButton!=null&&CaptureClick(feedbackButton.gameObject),"Feedback opens through its real toolbar button"))yield break;
            yield return null;
            bool editorOpen = TesterCapturePanel("tester_feedback");
            TesterCaptureCheck(!enabled, "Feedback freezes ShelterView while the capture coroutine remains active");
            TesterCaptureCheck(testerLastCategory == categoryBefore && testerLastId == idBefore && Json.Stringify(Model.State) == stateBefore, "Opening feedback preserves the selected scenario and exact game state");
            if (editorOpen) yield return TesterCaptureFrame("feedback_editor");

            const string comment = "QA: проверить выделенную область генератора/текста";
            var area = new Rect(.25f, .25f, .3f, .25f);
            var screenshot=testerFeedbackUI.GetComponentsInChildren<RawImage>().First(i=>i.name=="Tester feedback screenshot");
            var imageRect=screenshot.rectTransform.rect;
            var selectionPointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){button=UnityEngine.EventSystems.PointerEventData.InputButton.Left};
            selectionPointer.position=RectTransformUtility.WorldToScreenPoint(null,screenshot.rectTransform.TransformPoint(new Vector3(imageRect.xMin+imageRect.width*area.xMin,imageRect.yMin+imageRect.height*area.yMin)));
            testerFeedbackRegion.OnPointerDown(selectionPointer);
            selectionPointer.position=RectTransformUtility.WorldToScreenPoint(null,screenshot.rectTransform.TransformPoint(new Vector3(imageRect.xMin+imageRect.width*area.xMax,imageRect.yMin+imageRect.height*area.yMax)));
            testerFeedbackRegion.OnPointerUp(selectionPointer);
            testerFeedbackComment.text=comment;
            yield return new WaitForSecondsRealtime(.45f);
            TesterCaptureCheck(Json.Stringify(Model.State)==stateBefore&&Math.Abs(TesterPresentationTime-presentationTimeBefore)<.001,"Note editing freezes game state and presentation time across real frames");
            var saveButton=testerFeedbackUI.GetComponentsInChildren<Button>().First(b=>b.name=="Choice: Сохранить и продолжить");
            TesterCaptureCheck(CaptureClick(saveButton.gameObject),"Feedback saves and resumes through the actual UI button");
            string reportPath=TesterLastFeedbackPath;
            TesterCaptureCheck(!TesterFeedbackActive&&enabled&&ReferenceEquals(modalUI,panelObjectBefore),"Saving automatically resumes the original live panel");
            TesterCaptureCheck(Json.Stringify(Model.State)==stateBefore&&Math.Abs(Float(Model.InteractionSnapshot(),"tightening")-35)<.001,"Saving keeps unfinished generator work and all resources");
            TesterCaptureCheck(World.Eye.transform.position==cameraPositionBefore&&World.Eye.transform.rotation==cameraRotationBefore&&World.Eye.fieldOfView==cameraFovBefore,"Saving preserves the exact camera view");
            TesterCaptureCheck(GUIUtility.systemCopyBuffer.Contains(reportPath),"Saving copies the report request for the chat");
            bool saved = TesterCaptureCheck(!string.IsNullOrWhiteSpace(reportPath) && Path.IsPathRooted(reportPath) && File.Exists(reportPath), "Saving feedback returns an existing absolute report.json");
            if (saved)
            {
                var report = D.Map(Json.Parse(File.ReadAllText(reportPath)));
                var context = AfterTheKnock.C.M(report, "context");
                var rectangle = AfterTheKnock.C.M(report, "normalized_rect");
                TesterCaptureCheck(D.S(report, "comment") == comment, "Feedback preserves the complete tester comment");
                TesterCaptureCheck(D.S(report, "selected_id") == idBefore && D.S(context, "tester_category") == categoryBefore && D.S(context, "tester_id") == idBefore, "Report identifies the scenario selected before opening feedback");
                TesterCaptureCheck(D.S(context, "modal_kind") == panelBefore && D.S(context, "focus_id") == focusBefore, "Report captures the original panel and focus rather than the feedback overlay");
                TesterCaptureCheck(Json.Stringify(D.Get(report, "state_snapshot")) == stateBefore && Json.Stringify(Model.State) == stateBefore, "Report contains the exact frozen state and saving leaves the game unchanged");
                TesterCaptureCheck(D.S(rectangle, "origin") == "bottom_left" && Math.Abs(D.F(rectangle, "x") - area.x) < .001 && Math.Abs(D.F(rectangle, "y") - area.y) < .001 && Math.Abs(D.F(rectangle, "width") - area.width) < .001 && Math.Abs(D.F(rectangle, "height") - area.height) < .001, "Feedback preserves the selected normalized rectangle");
                var lastPath = typeof(ShelterView).GetProperty("TesterLastFeedbackPath", BindingFlags.Instance | BindingFlags.Public);
                TesterCaptureCheck(lastPath != null && (string)lastPath.GetValue(this, null) == reportPath, "Feedback exposes the saved report path");
                testerCaptureCounts["feedback"] = TesterCaptureFeedbackImages(D.S(report, "screenshot_path"), D.S(report, "annotated_path"), area) ? 1 : 0;
                testerCaptureCounts["feedback_report"] = reportPath;
            }
            TesterCaptureFeedbackCall("CloseTesterFeedback");
            yield return null;
            TesterCaptureCheck(enabled && TesterCurrentPanel != "tester_feedback" && testerLastCategory == categoryBefore && testerLastId == idBefore, "Closing feedback resumes the same tester scenario");
            TesterCapturePanel("item");
            yield return TesterCaptureFeedbackResume();
        }

        IEnumerator TesterCaptureFeedbackResume()
        {
            testerCaptureContext="feedback/cinematic-resume";testerCaptureScenarios++;
            LaunchTesterScenario("animation","cinematic");
            yield return new WaitForSecondsRealtime(.08f);
            var original=modalUI;string visible=cinematicText.text;bool revealed=cinematicRevealed;
            OpenTesterFeedback();yield return new WaitForSecondsRealtime(.5f);
            TesterCaptureCheck(cinematicText.text==visible&&cinematicRevealed==revealed,"Cinematic text stays at the same character during feedback");
            CloseTesterFeedback();
            TesterCaptureCheck(ReferenceEquals(original,modalUI)&&cinematicText.text==visible&&cinematicActive,"Cinematic resumes without replacing its card");
            yield return new WaitForSecondsRealtime(.15f);
            TesterCaptureCheck(cinematicText.text.Length>visible.Length,"Cinematic text continues after closing feedback");

            testerCaptureContext="feedback/dialogue-resume";testerCaptureScenarios++;
            LaunchTesterScenario("animation","vera");
            string longReply=string.Join("\n\n",Enumerable.Repeat("Это длинная проверочная реплика Веры. Нужно сохранить текущую страницу, напечатанные буквы и возможность дочитать разговор после замечания. ",30));
            MakeDialogue(typingLine,"vera",longReply);
            // The real wooden dialogue fits pages in LateUpdate after layout.
            yield return null;yield return null;CompleteTyping();AdvanceDialogue();
            yield return new WaitForSecondsRealtime(.08f);
            original=modalUI;var lineBefore=typingLine;int pageBefore=dialoguePage;visible=CurrentDialogueText;
            TesterCaptureCheck(pageBefore>0&&DialogueTyping,"Fixture is typing on a later dialogue page");
            OpenTesterFeedback();yield return new WaitForSecondsRealtime(.5f);
            TesterCaptureCheck(ReferenceEquals(lineBefore,typingLine)&&CurrentDialogueText==visible&&dialoguePage==pageBefore,"Dialogue page and partially typed text freeze during feedback");
            CloseTesterFeedback();
            TesterCaptureCheck(ReferenceEquals(original,modalUI)&&ReferenceEquals(lineBefore,typingLine)&&CurrentDialogueText==visible&&dialoguePage==pageBefore,"Closing feedback restores the exact dialogue page and text");
            yield return new WaitForSecondsRealtime(.2f);
            TesterCaptureCheck(CurrentDialogueText.Length>visible.Length,"The suspended dialogue coroutine continues typing");

            testerCaptureContext="feedback/radio-resume";testerCaptureScenarios++;
            LaunchTesterScenario("mechanics","radio");yield return new WaitForSecondsRealtime(.1f);
            original=modalUI;string state=Json.Stringify(Model.State);float signalElapsed=Float(Model.InteractionSnapshot(),"signal_elapsed");
            OpenTesterFeedback();yield return new WaitForSecondsRealtime(.5f);
            TesterCaptureCheck(Json.Stringify(Model.State)==state,"Radio tick does not advance while editing feedback");
            CloseTesterFeedback();
            TesterCaptureCheck(ReferenceEquals(original,modalUI)&&Json.Stringify(Model.State)==state,"Radio resumes from its exact tuning and elapsed progress");
            yield return new WaitForSecondsRealtime(.2f);
            TesterCaptureCheck(Float(Model.InteractionSnapshot(),"signal_elapsed")>signalElapsed,"Radio simulation resumes after feedback");

            testerCaptureContext="feedback/held-input-resume";testerCaptureScenarios++;
            LaunchTesterScenario("mechanics","neighbor_signal");yield return null;
            var heldInput=PhysicalInput("Physical neighbor signal input");int releases=0;float heldSeconds=-1;
            var release=heldInput.Released;heldInput.Released=seconds=>{releases++;heldSeconds=seconds;release?.Invoke(seconds);};
            heldInput.OnPointerDown(PhysicalPointer(heldInput));yield return new WaitForSecondsRealtime(.18f);
            TesterCaptureCheck(heldInput.PointerActivated,"The real neighbor control is held before opening feedback");
            OpenTesterFeedback();yield return new WaitForSecondsRealtime(.6f);
            TesterCaptureCheck(releases==0,"Pausing a held control does not release or settle it during feedback");
            CloseTesterFeedback();yield return null;yield return null;
            TesterCaptureCheck(releases==1&&heldSeconds>=.15f&&heldSeconds<.5f,"A released mouse resumes with one release excluding the time spent writing feedback");

            testerCaptureContext="feedback/door-animation-resume";testerCaptureScenarios++;
            LaunchTesterScenario("world","day");World.BeginDoor("bedroom");yield return new WaitForSecondsRealtime(.15f);
            float angle=World.DoorAngle("bedroom");var position=World.Eye.transform.position;
            OpenTesterFeedback();yield return new WaitForSecondsRealtime(.85f);
            TesterCaptureCheck(World.DoorMoving&&Math.Abs(World.DoorAngle("bedroom")-angle)<.001&&World.Eye.transform.position==position,"Door animation and camera stay at the captured frame while paused");
            CloseTesterFeedback();yield return new WaitForSecondsRealtime(1f);
            TesterCaptureCheck(!World.DoorMoving&&RoomOverlayActive&&currentRoomId=="bedroom","Suspended door transition finishes into the requested room");

            testerCaptureContext="feedback/text-scroll-resume";testerCaptureScenarios++;
            OpenTesterText(TesterCatalog.Texts(TesterContent).OrderByDescending(e=>Str(e,"text").Length).First());
            yield return null;Canvas.ForceUpdateCanvases();
            original=modalUI;var scroll=modalUI.GetComponentInChildren<ScrollRect>();scroll.verticalNormalizedPosition=.42f;scroll.velocity=Vector2.zero;
            yield return null;float scrollBefore=scroll.verticalNormalizedPosition;var scrollPosition=scroll.content.anchoredPosition;scroll.velocity=new Vector2(0,140);
            OpenTesterFeedback();yield return new WaitForSecondsRealtime(.2f);
            TesterCaptureCheck(scroll.content.anchoredPosition==scrollPosition,"Text scroll inertia freezes while feedback is open");
            CloseTesterFeedback();
            TesterCaptureCheck(ReferenceEquals(original,modalUI)&&Math.Abs(scroll.verticalNormalizedPosition-scrollBefore)<.001,"Reading resumes at the same text and scroll position");
            TesterCaptureCheck(scroll.velocity==new Vector2(0,140),"Closing feedback preserves the suspended scroll velocity");
            testerCaptureCounts["feedback_resume"]=6;
        }

        IEnumerator CaptureTesterSteps()
        {
            if (string.IsNullOrWhiteSpace(testerCaptureDirectory)) testerCaptureDirectory = Path.Combine(Application.persistentDataPath, "tester-profile", "captures");
            Directory.CreateDirectory(testerCaptureDirectory);
            int width = Screen.width, height = Screen.height;
            string[] args = Environment.GetCommandLineArgs();
            for (int index = 0; index < args.Length - 1; index++)
            {
                int requested;
                if (args[index] == "-screen-width" && int.TryParse(args[index + 1], out requested)) width = requested;
                if (args[index] == "-screen-height" && int.TryParse(args[index + 1], out requested)) height = requested;
            }
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.8f);
            if (!TesterCaptureCheck(TesterMode && Model != null && TesterCurrentPanel == "tester", "Tester player starts directly in its catalog")) { TesterCaptureFinish(); yield break; }
            var saveField = typeof(GameModel).GetField("saveDirectory", BindingFlags.Instance | BindingFlags.NonPublic);
            string saveDirectory = saveField == null ? "" : saveField.GetValue(Model) as string;
            int captureIndex = Array.IndexOf(args, "-captureDir");
            string playerProfile = captureIndex >= 0 && captureIndex < args.Length - 1 ? Path.Combine(args[captureIndex + 1], "isolated-profile") : Application.persistentDataPath;
            string expectedDirectory = TesterCatalog.ProfileDirectory(playerProfile);
            if (!TesterCaptureCheck(!string.IsNullOrWhiteSpace(saveDirectory) && Path.GetFullPath(saveDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) == Path.GetFullPath(expectedDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), "Player uses the separate tester-profile save directory")) { TesterCaptureFinish(); yield break; }
            TesterCaptureCheck(Screen.width == width && Screen.height == height, "Requested screenshot resolution is active");

            // Take definitions before fixtures mutate the live campaign.
            var stages = AfterTheKnock.C.L(AfterTheKnock.C.M(TesterContent, "mainline"), "stages").Select(D.Map).Select(D.Clone).ToList();
            var events = AfterTheKnock.C.L(TesterContent, "events").Select(D.Map).Select(D.Clone).ToList();
            var people = AfterTheKnock.C.L(TesterContent, "npcs").Select(D.Map).Select(D.Clone).ToList();
            TesterCaptureCheck(stages.Count > 20 && events.Count > 0 && people.Count > 5, "The complete authored scenario catalog is loaded");

            var categories = new[] { new[] { "mechanics", "Механики" }, new[] { "animation", "Анимации" }, new[] { "dialogues", "Диалоги" }, new[] { "texts", "Все тексты" }, new[] { "story", "Сюжет и события" }, new[] { "world", "Комнаты и свет" }, new[] { "latest", "Новое" } };
            foreach (var category in categories)
            {
                testerCaptureContext = "category/" + category[0];
                var button = CaptureButton("Choice: " + category[1]);
                TesterCaptureCheck(button != null && button.IsInteractable() && CaptureClick(button.gameObject), "Category is reachable through a real pointer click");
                yield return null;
                TesterCaptureCheck(TesterCurrentPanel == "tester" && testerCategory == category[0], "The selected catalog category opened");
                yield return TesterCaptureFrame("category_" + category[0]);
            }
            testerCaptureCounts["categories"] = categories.Length;

            string[] photographedMechanics = { "toolbox", "generator", "pump", "radio", "neighbor_signal", "storage", "infirmary" };
            string[] objectMechanics = { "window", "neighbor", "mirror", "journal", "map", "door" };
            foreach (string id in testerMechanics.Keys.ToArray())
            {
                testerCaptureContext = "mechanics/" + id;
                LaunchTesterScenario("mechanics", id);
                testerCaptureScenarios++;
                yield return null;
                yield return null;
                string expected = id == "toolbox" ? "toolbox" : photographedMechanics.Contains(id) ? "item" : "";
                TesterCapturePanel(expected, !objectMechanics.Contains(id));
                if (objectMechanics.Contains(id)) TesterCaptureCheck(modalUI != null || roomUI != null || World != null && playing, "Object mechanic has an active game presentation");
                if (photographedMechanics.Contains(id)) yield return TesterCaptureFrame("mechanic_" + id);
            }
            testerCaptureCounts["mechanics"] = testerMechanics.Count;

            int physicalCount = 0;
            foreach (var stage in stages.Where(s => AfterTheKnock.C.L(s, "actions").Select(D.Map).Any(a => MainlineWorkSystem.Kind(D.S(s, "id"), D.S(a, "id")) != "")))
            {
                string id = D.S(stage, "id");
                testerCaptureContext = "work/" + id;
                LaunchTesterScenario("work", id);
                testerCaptureScenarios++;
                physicalCount++;
                yield return null;
                if (TesterCapturePanel("mainline_work") && physicalCount == 1) yield return TesterCaptureFrame("physical_work");
                TesterCaptureCheck(modalUI != null && modalUI.GetComponentsInChildren<Button>().Any(b => b.name == "Physical mainline finish"), "Physical work includes its actual finish control");
            }
            testerCaptureCounts["physical_work"] = physicalCount;
            TesterCaptureCheck(physicalCount > 0, "Physical mainline work scenarios were exercised");

            foreach (var stage in stages)
            {
                testerCaptureContext = "stage/" + D.S(stage, "id");
                LaunchTesterScenario("stage", D.S(stage, "id"));
                testerCaptureScenarios++;
                yield return null;
                TesterCapturePanel();
                TesterCaptureCheck(D.S(Model.MainlineSnapshot(), "id") == D.S(stage, "id"), "The requested stage is the active stage");
            }
            testerCaptureCounts["stages"] = stages.Count;

            foreach (var ev in events)
            {
                testerCaptureContext = "event/" + D.S(ev, "id");
                LaunchTesterScenario("event", D.S(ev, "id"));
                testerCaptureScenarios++;
                yield return null;
                TesterCapturePanel("event");
                TesterCaptureCheck(D.S(AfterTheKnock.C.M(Model.State, "pending_event"), "id") == D.S(ev, "id"), "The requested event is the actual pending event");
            }
            testerCaptureCounts["events"] = events.Count;

            testerCaptureContext = "animation/host";
            LaunchTesterScenario("animation", "host");
            testerCaptureScenarios++;
            yield return null;
            bool hostReady = TesterCapturePanel("npc") && TesterCaptureCheck(activePortrait != null && activePortrait.isActiveAndEnabled && activePortrait.IsHostDoor && activePortrait.IsAnimated, "Host has an active animated portrait");
            if (hostReady)
                for (int pose = 1; pose <= 8; pose++)
                {
                    testerCaptureContext = "animation/host/" + pose;
                    var button = CaptureButton("Choice: Поза " + pose);
                    TesterCaptureCheck(button != null && button.IsInteractable() && CaptureClick(button.gameObject), "Host pose is reachable through its pointer control");
                    yield return new WaitForSecondsRealtime(.45f);
                    TesterCaptureCheck(activePortrait != null && activePortrait.ActiveHostPose == pose && activePortrait.ArtworkPath == CharacterArtwork.HostPosePath(pose) && activePortrait.IsAnimated, "Host pose uses the corresponding imported artwork");
                    if (pose == 1 || pose == 8) yield return TesterCaptureFrame("host_pose_" + pose);
                }
            testerCaptureCounts["host_poses"] = hostReady ? 8 : 0;

            int dialogueCount = 0;
            foreach (var person in people.Where(p => D.S(p, "id") != "host"))
            {
                string id = D.S(person, "id");
                testerCaptureContext = "dialogues/" + id;
                LaunchTesterScenario("dialogues", id);
                testerCaptureScenarios++;
                dialogueCount++;
                yield return null;
                if (!TesterCapturePanel("tester_dialogues")) continue;
                TesterCaptureCheck(modalUI.GetComponentsInChildren<Text>().Any(t => t.text == D.S(person, "name")), "The dialogue catalog identifies the selected character");
                var scenes = AfterTheKnock.C.L(Model.PersonalStoryDefinition(id), "scenes").Select(D.Map).ToList();
                var scene = scenes.FirstOrDefault(s => D.S(s, "opening", D.S(s, "text")).Length > 0);
                if (scene != null)
                {
                    OpenTesterDialogueScene(id, scene);
                    yield return null;
                    TesterCapturePanel("npc");
                    TesterCaptureCheck(CurrentDialogueText.Length > 0, "The character's authored dialogue is displayed");
                }
            }
            testerCaptureCounts["dialogues"] = dialogueCount;

            int worldCount = 0;
            foreach (string room in new[] { "kitchen", "bedroom", "infirmary", "storage" })
            {
                testerCaptureContext = "room/" + room;
                LaunchTesterScenario("room", room);
                testerCaptureScenarios++;
                worldCount++;
                yield return null;
                TesterCapturePanel("", false);
                TesterCaptureCheck(roomUI != null && roomUI.activeInHierarchy && roomStage != null && currentRoomId == room, "The requested furnished room is active");
            }
            foreach (string id in new[] { "basement", "day", "evening", "night" })
            {
                testerCaptureContext = "world/" + id;
                LaunchTesterScenario("world", id);
                testerCaptureScenarios++;
                worldCount++;
                yield return null;
                TesterCapturePanel("", false);
                TesterCaptureCheck(World != null && playing, "The live world is active");
                if (id == "basement") TesterCaptureCheck(World.Basement != null && World.Controller.transform.position.y < -2f, "The player is actually placed in the basement");
                else TesterCaptureCheck(Int(Model.State, "minute") == (id == "night" ? 1260 : id == "evening" ? 1080 : 600), "The requested time of day is active");
            }
            testerCaptureCounts["world"] = worldCount;

            testerCaptureContext = "texts/search";
            testerCategory = "texts";
            testerQuery = "";
            testerPage = 0;
            OpenTesterMenu();
            yield return null;
            var searchInput=modalUI.GetComponentInChildren<InputField>();
            TesterCaptureCheck(searchInput!=null,"Search has a real input control");
            searchInput.text="Настраиваю переносную рацию";
            searchInput.onEndEdit.Invoke(searchInput.text);
            yield return null;
            yield return null;
            TesterCaptureCheck(testerQuery=="Настраиваю переносную рацию","Search applies the exact words entered in its field");
            var expectedTexts = TesterCatalog.Texts(TesterContent, testerQuery.ToUpperInvariant());
            TesterCaptureCheck(expectedTexts.Count > 0 && testerTexts != null && expectedTexts.Select(t => D.S(t, "id")).SequenceEqual(testerTexts.Select(t => D.S(t, "id"))), "The search UI uses the complete, case insensitive TesterCatalog result");
            TesterCaptureCheck(modalUI.GetComponentInChildren<InputField>() != null, "Text catalog has its real search field");
            testerCaptureCounts["texts"] = TesterCatalog.Texts(TesterContent).Count;
            if (expectedTexts.Count > 0)
            {
                var entry = expectedTexts[0];
                var row = CaptureButton("Choice: " + TesterCaption(D.S(entry, "title")));
                TesterCaptureCheck(row != null && CaptureClick(row.gameObject), "Text entry opens through a real catalog pointer click");
                yield return null;
                if (TesterCapturePanel("tester_text"))
                {
                    TesterCaptureCheck(modalUI.GetComponentsInChildren<Text>().Any(t => t.text == D.S(entry, "text")), "Full text is displayed without truncation");
                    var preview = CaptureButton("Choice: Как в игре / печать и страницы");
                    TesterCaptureCheck(preview != null && CaptureClick(preview.gameObject), "The paced text preview opens through its real control");
                    yield return new WaitForSecondsRealtime(.35f);
                    TesterCapturePanel("npc");
                    TesterCaptureCheck(CurrentDialogueText.Length > 0 && (DialogueTyping || DialogueHasNext || CurrentDialogueText.Length > 20), "Preview uses actual dialogue text and pacing");
                    yield return TesterCaptureFrame("text_preview");
                }
            }
            yield return TesterCaptureFeedback();
            yield return TesterCaptureLatest();
            testerCaptureContext = "finish";
            TesterCaptureCheck(testerCaptureImages.Count == 68 + testerStoryScenarios.Count, "All original, latest mechanism and direct story screenshots were saved");
            TesterCaptureFinish();
        }
    }
}

