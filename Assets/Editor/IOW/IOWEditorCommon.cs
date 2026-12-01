using System.Collections.Generic;
using System.IO;
using IslandOfWar.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using static IslandOfWar.UI.IOWUIKit;

namespace IslandOfWar.EditorTools
{
    public sealed class StatsView
    {
        public GameObject root;
        public TMP_Text subtitle, hours, wins, losses, percent;
        public RectTransform matches;
    }

    public sealed class SettingsView
    {
        public GameObject root;
        public Slider musicSlider, effectsSlider;
        public TMP_Text musicValue, effectsValue, nickname;
        public Toggle fullscreen;
        public TMP_Dropdown resolution;
        public Button changeNickname;
    }

    public sealed class RulesView
    {
        public GameObject root;
        public Button pdfButton;
    }

    public static class IOWEditorCommon
    {
        const string ResDir = "Assets/Resources/IOW";
        const string FontDir = "Assets/UI/Fonts";

        // ================================================================ общее
        public static bool CheckTmp()
        {
            if (TMP_Settings.instance != null) return true;
            EditorUtility.DisplayDialog("Island of War UI",
                "Не найдены TMP Essential Resources.\n\nWindow > TextMeshPro > Import TMP Essential Resources, затем запустите команду снова.",
                "OK");
            return false;
        }

        public static GameObject CreateCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(go, "Build Island of War UI");
            go.layer = 5;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return go;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
            var t = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            es.AddComponent(t != null ? t : typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        /// <summary>Спрашивает, отключить ли старые (прототипные) Canvas в сцене.</summary>
        public static void DisableOldCanvases(string exceptName)
        {
            var olds = new List<Canvas>();
            foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (cv == null || !cv.isRootCanvas) continue;
                if (cv.gameObject.name == exceptName) continue;
                olds.Add(cv);
            }
            if (olds.Count == 0) return;

            string names = "";
            foreach (var c in olds) names += "\n • " + c.gameObject.name;
            if (!EditorUtility.DisplayDialog("Island of War UI",
                    "В сцене найдены старые Canvas:" + names + "\n\nОтключить их (SetActive = false)? Их можно удалить вручную позже.",
                    "Отключить", "Оставить"))
                return;

            foreach (var c in olds)
            {
                Undo.RecordObject(c.gameObject, "Disable old canvas");
                c.gameObject.SetActive(false);
            }
        }

        public static void LayoutAll(params GameObject[] panels)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var p in panels)
                if (p != null) LayoutRebuilder.ForceRebuildLayoutImmediate(p.GetComponent<RectTransform>());
        }

        // ================================================================ sprites
        public static void EnsureSprites()
        {
            EnsureSprite("circle", 64, 64, (x, y) =>
            {
                float dx = x - 31.5f, dy = y - 31.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                return new Color(1f, 1f, 1f, Mathf.Clamp01(31.5f - d + 0.5f));
            }, false);

            // сетка: линия 1px раз в 60px (40 css px * 1.5), золото с alpha 4%
            EnsureSprite("grid", 60, 60, (x, y) =>
            {
                bool line = x == 0 || y == 0;
                return line ? new Color(200f / 255f, 168f / 255f, 75f / 255f, 0.04f) : new Color(0, 0, 0, 0);
            }, true);
        }

        static void EnsureSprite(string name, int w, int h, System.Func<int, int, Color> pixel, bool tiled)
        {
            Directory.CreateDirectory(ResDir);
            string path = ResDir + "/" + name + ".png";
            if (File.Exists(path)) return; // уже есть

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = pixel(x, y);
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.spritePixelsPerUnit = 100f;
            imp.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.filterMode = tiled ? FilterMode.Point : FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(s);
            imp.SaveAndReimport();
        }

        // ================================================================= fonts
        public static void SetupFonts()
        {
            // устаревшие (маленький атлас) шрифты пересоздаём
            if (Directory.Exists(FontDir))
            {
                foreach (var f in Directory.GetFiles(FontDir, "*.asset"))
                {
                    string ap = f.Replace('\\', '/');
                    var old = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ap);
                    if (old != null && old.atlasWidth < 2048) AssetDatabase.DeleteAsset(ap);
                }
            }

            IOWUIKit.Display = FindFont(new[] { "russoone" }, new string[0]);

            IOWUIKit.Mono = FindFont(new[] { "jetbrainsmono", "regular" }, new[] { "italic" });
            if (IOWUIKit.Mono == null)
                IOWUIKit.Mono = FindFont(new[] { "jetbrainsmono" },
                    new[] { "italic", "bold", "thin", "light", "medium", "extra", "semi" });

            IOWUIKit.MonoBold = FindFont(new[] { "jetbrainsmono", "semibold" }, new[] { "italic" });
            if (IOWUIKit.MonoBold == null)
                IOWUIKit.MonoBold = FindFont(new[] { "jetbrainsmono", "bold" }, new[] { "italic", "semi", "extra" });

            var fallback = TMP_Settings.defaultFontAsset;
            if (IOWUIKit.Display == null)
            {
                Debug.LogWarning("[IOW] Шрифт Russo One не найден (положите RussoOne-Regular.ttf в Assets/Fonts). Использую шрифт по умолчанию.");
                IOWUIKit.Display = fallback;
            }
            if (IOWUIKit.Mono == null)
            {
                Debug.LogWarning("[IOW] JetBrains Mono не найден (положите JetBrainsMono-Regular.ttf в Assets/Fonts). Использую шрифт по умолчанию.");
                IOWUIKit.Mono = fallback;
            }
        }

        static string Norm(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char ch in s.ToLowerInvariant())
                if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            return sb.ToString();
        }

        static bool Match(string fileName, string[] include, string[] exclude)
        {
            string n = Norm(fileName);
            for (int i = 0; i < include.Length; i++) if (!n.Contains(include[i])) return false;
            for (int i = 0; i < exclude.Length; i++) if (n.Contains(exclude[i])) return false;
            return true;
        }

        static TMP_FontAsset FindFont(string[] include, string[] exclude)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith("Packages/")) continue;
                if (!Match(Path.GetFileNameWithoutExtension(path), include, exclude)) continue;
                var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (fa != null) return fa;
            }

            foreach (var guid in AssetDatabase.FindAssets("t:Font"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith("Packages/")) continue;
                if (!Match(Path.GetFileNameWithoutExtension(path), include, exclude)) continue;
                var font = AssetDatabase.LoadAssetAtPath<Font>(path);
                if (font == null) continue;
                var created = CreateTmpFont(font, path);
                if (created != null) return created;
            }
            return null;
        }

        static TMP_FontAsset CreateTmpFont(Font font, string fontPath)
        {
            Directory.CreateDirectory(FontDir);
            string baseName = Path.GetFileNameWithoutExtension(fontPath);
            string assetPath = FontDir + "/" + baseName + " SDF.asset";

            var fa = TMP_FontAsset.CreateFontAsset(font, 120, 12, GlyphRenderMode.SDFAA, 2048, 2048,
                AtlasPopulationMode.Dynamic, true);
            if (fa == null) return null;

            fa.name = baseName + " SDF";
            AssetDatabase.CreateAsset(fa, assetPath);
            if (fa.atlasTextures != null)
            {
                for (int i = 0; i < fa.atlasTextures.Length; i++)
                {
                    fa.atlasTextures[i].name = fa.name + " Atlas";
                    AssetDatabase.AddObjectToAsset(fa.atlasTextures[i], fa);
                }
            }
            if (fa.material != null)
            {
                fa.material.name = fa.name + " Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
            }
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[IOW] Создан TMP Font Asset: " + assetPath);
            return fa;
        }

        // ============================================================ окна: Statistics
        public static StatsView BuildStats(Transform canvas)
        {
            var v = new StatsView();
            var m = MakeModal(canvas, "StatisticsPanel", "Statistics", "Commander: Lena", 512f, 16f);
            v.root = m.overlay.gameObject;
            v.subtitle = m.subtitle;

            var grid = MakeRect(m.body, "Grid");
            VBox(grid, 12f);
            var r1 = MakeRect(grid, "Row1");
            HBox(r1, 12f, null, TextAnchor.UpperLeft, true);
            v.hours = MakeStatCard(r1, "HoursCard", "Hours Played");
            v.wins = MakeStatCard(r1, "WinsCard", "Number of Wins");
            var r2 = MakeRect(grid, "Row2");
            HBox(r2, 12f, null, TextAnchor.UpperLeft, true);
            v.losses = MakeStatCard(r2, "LossesCard", "Number of Losses");
            v.percent = MakeStatCard(r2, "PercentCard", "Win Percentage");

            var box = MakeRect(m.body, "RecentMatches");
            VBox(box, 0f);
            var head = MakeImage(box, "Head", cBg);
            HBox(head, 0f, PadXY(12f, 8f), TextAnchor.MiddleLeft);
            MakeText(head.transform, "Title", "Recent Matches", 12f, cMuted).Track(0.1f).Upper();
            MakeDivider(box);
            var list = MakeRect(box, "List");
            VBox(list, 0f);
            v.matches = list;
            AddBorder(box, cLine);

            // заглушки для превью в редакторе (в игре заменяются реальными данными)
            v.hours.text = StatText("0.0", "hrs", cGold);
            v.wins.text = StatText("0", "W", cGreen);
            v.losses.text = StatText("0", "L", cRed);
            v.percent.text = "—";
            FillMatches(list, new List<MatchInfo>());
            return v;
        }

        // ============================================================ окна: Rules
        public static RulesView BuildRules(Transform canvas)
        {
            var v = new RulesView();
            var m = MakeModal(canvas, "RulesPanel", "Game Rules", "Island of War — Field Manual", 448f, 16f);
            v.root = m.overlay.gameObject;

            // правила выведены из логики проекта (GameManager / GamePlayer / MapManager)
            MakeRuleItem(m.body, "Island", "A big island: a central cross, four corner lobes and bridges between them. Up to 4 commanders start in the corner bases.");
            MakeRuleItem(m.body, "Workers", "Send workers to zones you own; moving takes one tick. A base has three slots: wood, food and iron. Hire a worker for 8 wood + 8 food.");
            MakeRuleItem(m.body, "Warriors", "Train an idle worker into a warrior for 5 iron (one tick). Warriors wait in the rear at your base.");
            MakeRuleItem(m.body, "Zones", "Open a zone adjacent to your territory: 15 wood (wood zone), 15 food + 10 wood (food zone), 15 iron + 10 wood (iron zone). Opening any central zone costs 40 wood + 40 food + 40 iron and opens all five. You may garrison warriors from your base instantly.");
            MakeRuleItem(m.body, "Army", "Warriors move between adjacent zones in one tick and don't defend while travelling. Sending them into a zone opened by another commander starts a battle: every warrior kills one defender. If attackers survive (or nobody defends), they capture the zone and its workers flee home.");
            MakeRuleItem(m.body, "Harvest", "Every tick each worker yields 3 food, 1 wood or 1 iron, depending on the zone.");
            MakeRuleItem(m.body, "Hunger", "Each worker and warrior eats 1 food per tick. Without food the population starves.");
            MakeRuleItem(m.body, "Defeat", "A commander with no workers left, or whose base is captured, is eliminated.");

            var wrap = MakeRect(m.body, "Actions");
            VBox(wrap, 16f);
            MakeDivider(wrap);
            v.pdfButton = MakeSecondaryButton(wrap, "OpenPdfButton", "Open full rules (PDF)", 12f, 12f, 12f).button;
            return v;
        }

        // ============================================================ окна: Settings
        public static SettingsView BuildSettings(Transform canvas, bool withProfile)
        {
            var v = new SettingsView();
            var m = MakeModal(canvas, "SettingsPanel", "Settings", "System configuration", 512f, 24f);
            v.root = m.overlay.gameObject;

            var audio = MakeRect(m.body, "Audio");
            VBox(audio, 16f);
            SectionLabel(audio, "Audio");
            var music = MakeSlider(audio, "MusicSlider", "Music Volume", 70);
            var fx = MakeSlider(audio, "EffectsSlider", "Effects Volume", 85);
            v.musicSlider = music.slider;
            v.musicValue = music.value;
            v.effectsSlider = fx.slider;
            v.effectsValue = fx.value;

            MakeDivider(m.body);

            var display = MakeRect(m.body, "Display");
            VBox(display, 16f);
            SectionLabel(display, "Display");

            var fsRow = MakeRect(display, "FullscreenRow");
            HBox(fsRow, 0f, null, TextAnchor.MiddleLeft);
            var fsLabel = MakeText(fsRow, "Label", "Fullscreen Mode", 12f, cMuted).Track(0.1f).Upper();
            Sz(fsLabel, flexW: 1f);
            v.fullscreen = MakeToggle(fsRow, "FullscreenToggle", false);

            var resBox = MakeRect(display, "Resolution");
            VBox(resBox, 6f);
            MakeText(resBox, "Label", "Screen Resolution", 12f, cMuted).Track(0.1f).Upper();
            v.resolution = MakeDropdown(resBox, "ResolutionDropdown", IOWCommon.Resolutions);

            MakeDivider(m.body);
            var lang = MakeRect(m.body, "Language");
            VBox(lang, 12f);
            SectionLabel(lang, "Language");
            MakeLangSelector(lang);

            if (withProfile)
            {
                MakeDivider(m.body);
                var profile = MakeRect(m.body, "Profile");
                VBox(profile, 12f);
                SectionLabel(profile, "Profile");
                var prow = MakeRect(profile, "Row");
                HBox(prow, 0f, null, TextAnchor.MiddleLeft);
                var pcol = MakeRect(prow, "Commander");
                VBox(pcol, 2f);
                Sz(pcol, flexW: 1f);
                MakeText(pcol, "Label", "Commander", 12f, cMuted).Track(0.1f).Upper();
                v.nickname = MakeText(pcol, "Value", "Lena", 14f, cText);
                v.changeNickname = MakeSecondaryButton(prow, "ChangeNicknameButton", "Change Nickname", 12f, 16f, 10f).button;
            }
            return v;
        }
    }
}
