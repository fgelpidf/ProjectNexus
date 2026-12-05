using ProjectNexus.Core;
using ProjectNexus.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = ProjectNexus.EditorTools.UiFactory;

namespace ProjectNexus.EditorTools
{
    /// <summary>Generates the in-game HUD: one module per component, each on its own canvas and saved as a prefab.</summary>
    public static class HudBuilder
    {
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 Top = new Vector2(0.5f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 BottomLeft = Vector2.zero;
        private static readonly Vector2 BottomRight = new Vector2(1f, 0f);
        private static readonly Vector2 Left = new Vector2(0f, 0.5f);
        private static readonly Vector2 Right = new Vector2(1f, 0.5f);

        private static UiTheme T => F.Theme;
        private static UiColors C => T.colors;
        private static UiSprites S => T.sprites;
        private static float Margin => T.spacing.screenMargin;

        public static void Build(Canvas canvas, RunController run)
        {
            var presenter = canvas.gameObject.AddComponent<HudPresenter>();
            var root = F.Stretch(canvas.transform, "Root");
            var dim = GroupOf(root);

            // Draw order: damage feedback below everything, notifications above.
            var crosshair = Crosshair(root, run);
            var frame = F.Layer(root, "VisorFrame");
            F.Visor(frame);
            var mission = Mission(root, run);
            var compass = Compass(root, run);
            var rank = Rank(root, run);
            var radar = Radar(root, run);
            var vitals = Vitals(root, run);
            var weapon = Weapon(root, run);
            var boss = Boss(root, run);
            var notifications = Notifications(root, run);

            F.SavePrefab(frame.gameObject, "PF_UI_VisorFrame");
            F.SavePrefab(crosshair, "PF_UI_Crosshair");
            F.SavePrefab(mission.gameObject, "PF_UI_MissionPanel");
            F.SavePrefab(compass, "PF_UI_Compass");
            F.SavePrefab(rank, "PF_UI_RankPanel");
            F.SavePrefab(radar, "PF_UI_Radar");
            F.SavePrefab(vitals.gameObject, "PF_UI_HealthShield");
            F.SavePrefab(weapon.gameObject, "PF_UI_WeaponHud");
            F.SavePrefab(boss.gameObject, "PF_UI_BossBar");
            F.SavePrefab(notifications.gameObject, "PF_UI_Notifications");

            AssetUtil.Set(presenter, "_run", run);
            AssetUtil.Set(presenter, "_root", root.gameObject);
            AssetUtil.Set(presenter, "_dim", dim);
            AssetUtil.Set(presenter, "_mission", mission);
            AssetUtil.Set(presenter, "_health", vitals);
            AssetUtil.Set(presenter, "_weapon", weapon);
            AssetUtil.Set(presenter, "_boss", boss);
            AssetUtil.Set(presenter, "_notifications", notifications);
        }

        private static T1 Module<T1>(GameObject host, RunController run) where T1 : HudModule
        {
            var module = host.AddComponent<T1>();
            AssetUtil.Set(module, "_run", run);
            AssetUtil.Set(module, "_theme", T);
            return module;
        }

        private static CanvasGroup Group(Transform parent, string name)
        {
            var group = F.Stretch(parent, name).gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
        }

        private static CanvasGroup GroupOf(RectTransform rect)
        {
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
        }

        private static GameObject Crosshair(Transform parent, RunController run)
        {
            var layer = F.Layer(parent, "Crosshair");
            var module = Module<CrosshairController>(layer.gameObject, run);

            var flash = Group(layer, "DamageFlash");
            var tint = UiTheme.WithAlpha(C.danger, 0.6f);
            Edge(flash.transform, new Vector2(0.5f, 0f), new Vector2(0f, 70f), 3000f, 0f, tint);
            Edge(flash.transform, Top, new Vector2(0f, -70f), 3000f, 180f, tint);
            Edge(flash.transform, Left, new Vector2(70f, 0f), 2200f, -90f, tint);
            Edge(flash.transform, Right, new Vector2(-70f, 0f), 2200f, 90f, tint);

            var direction = Group(layer, "DamageDirection");
            var arrow = F.Icon(direction.transform, "Arrow", S.chevron, C.danger, Center, new Vector2(0f, 200f), 62f);
            arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            F.Image(direction.transform, "Bar", S.white, C.danger, Center, new Vector2(0f, 176f), new Vector2(120f, 4f));

            var bars = new RectTransform[4];
            for (var i = 0; i < 4; i++)
                bars[i] = F.Image(layer, $"Cross_{i}", S.white, C.text, Center, Vector2.zero,
                    i < 2 ? new Vector2(2f, 10f) : new Vector2(10f, 2f)).rectTransform;
            F.Image(layer, "Dot", S.white, C.cyan, Center, Vector2.zero, new Vector2(3f, 3f));

            var marker = Group(layer, "HitMarker");
            var markerBars = new Graphic[4];
            for (var i = 0; i < 4; i++)
            {
                var angle = 45f + i * 90f;
                var offset = (Vector2)(Quaternion.Euler(0f, 0f, angle) * new Vector3(18f, 0f, 0f));
                var bar = F.Image(marker.transform, $"Bar_{i}", S.white, C.text, Center, offset, new Vector2(14f, 3f));
                bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                markerBars[i] = bar;
            }

            var reload = F.Rect(layer, "ReloadBar", Center, new Vector2(0f, -70f), new Vector2(200f, 8f));
            var fill = F.ProgressBar(reload, "Track", Center, Vector2.zero, new Vector2(200f, 8f), C.warning);

            var prompt = F.Rect(layer, "Prompt", Center, new Vector2(0f, -150f), new Vector2(900f, 40f));
            var plate = F.Image(prompt, "Plate", S.softGlow, UiTheme.WithAlpha(C.background, 0.9f), Center, Vector2.zero,
                new Vector2(900f, 76f));
            var text = F.Label(prompt, "Text", "", UiTextStyle.Data, Center, Vector2.zero, new Vector2(900f, 40f), color: C.warning);
            var icon = F.Icon(prompt, "Icon", S.warning, C.warning, Center, new Vector2(0f, 30f), 24f);

            AssetUtil.Set(module, "_crosshair", bars);
            AssetUtil.Set(module, "_hitMarker", marker);
            AssetUtil.Set(module, "_hitMarkerBars", markerBars);
            AssetUtil.Set(module, "_reloadBar", reload.gameObject);
            AssetUtil.Set(module, "_reloadFill", fill);
            AssetUtil.Set(module, "_prompt", text);
            AssetUtil.Set(module, "_promptIcon", icon.gameObject);
            AssetUtil.Set(module, "_promptPlate", plate.gameObject);
            AssetUtil.Set(module, "_damageFlash", flash);
            AssetUtil.Set(module, "_damageDirection", (RectTransform)direction.transform);
            AssetUtil.Set(module, "_damageDirectionGroup", direction);
            return layer.gameObject;
        }

        private static void Edge(Transform parent, Vector2 anchor, Vector2 position, float length, float angle, Color color)
        {
            var image = F.Image(parent, "Edge", S.edgeFade, color, anchor, position, new Vector2(length, 140f));
            var rect = image.rectTransform;
            rect.pivot = Center;
            rect.anchoredPosition = position;
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private static MissionPanelController Mission(Transform parent, RunController run)
        {
            var layer = F.Layer(parent, "MissionPanel");
            var module = Module<MissionPanelController>(layer.gameObject, run);
            var panel = F.HoloPanel(layer, "Panel", TopLeft, new Vector2(Margin, -Margin), new Vector2(400f, 172f));
            F.Label(panel, "Heading", "MISSION UPDATE", UiTextStyle.Data, TopLeft, new Vector2(20f, -12f), new Vector2(250f, 26f),
                TextAlignmentOptions.MidlineLeft, C.cyan);
            var status = F.Label(panel, "Status", "", UiTextStyle.Caption, TopRight, new Vector2(-20f, -12f), new Vector2(140f, 26f),
                TextAlignmentOptions.MidlineRight, C.cyan);
            F.Separator(panel, Top, new Vector2(0f, -42f), 360f);

            var objectiveRect = F.Rect(panel, "Objective", TopLeft, new Vector2(20f, -50f), new Vector2(370f, 68f));
            var objective = GroupOf(objectiveRect);
            var icon = F.Icon(objectiveRect, "Icon", S.diamond, C.cyan, TopLeft, new Vector2(0f, -9f), 14f);
            var headline = F.Label(objectiveRect, "Headline", "", UiTextStyle.Body, TopLeft, new Vector2(24f, 0f), new Vector2(346f, 32f),
                TextAlignmentOptions.MidlineLeft);
            headline.font = T.fonts.strong;
            var detail = F.Label(objectiveRect, "Detail", "", UiTextStyle.Small, TopLeft, new Vector2(24f, -32f), new Vector2(346f, 28f),
                TextAlignmentOptions.MidlineLeft, C.textDim);

            F.Separator(panel, Top, new Vector2(0f, -124f), 360f, UiTheme.WithAlpha(C.cyan, 0.2f));
            var wave = F.Label(panel, "Wave", "", UiTextStyle.Data, TopLeft, new Vector2(20f, -132f), new Vector2(190f, 28f),
                TextAlignmentOptions.MidlineLeft);
            var hostiles = F.Label(panel, "Hostiles", "", UiTextStyle.Data, TopRight, new Vector2(-20f, -132f), new Vector2(190f, 28f),
                TextAlignmentOptions.MidlineRight, C.textDim);

            AssetUtil.Set(module, "_objective", objective);
            AssetUtil.Set(module, "_headline", headline);
            AssetUtil.Set(module, "_detail", detail);
            AssetUtil.Set(module, "_status", status);
            AssetUtil.Set(module, "_icon", icon);
            AssetUtil.Set(module, "_wave", wave);
            AssetUtil.Set(module, "_hostiles", hostiles);
            return module;
        }

        private static GameObject Compass(Transform parent, RunController run)
        {
            var layer = F.Layer(parent, "Compass");
            var module = Module<CompassController>(layer.gameObject, run);
            const float width = 480f;
            var area = F.Rect(layer, "Area", Top, new Vector2(0f, -24f), new Vector2(width, 124f));
            F.Image(area, "Shade", S.softGlow, UiTheme.WithAlpha(C.background, 0.85f), Top, new Vector2(0f, 34f), new Vector2(width * 1.35f, 110f));
            var strip = F.Rect(area, "Strip", Top, Vector2.zero, new Vector2(width, 36f));
            F.Image(strip, "LineTop", S.white, T.Line, Top, Vector2.zero, new Vector2(width, 1.5f));
            F.Image(strip, "LineBottom", S.white, T.Line, BottomLeft, Vector2.zero, new Vector2(width, 1.5f));
            F.Icon(strip, "Caret", S.diamond, C.cyan, new Vector2(0.5f, 0f), new Vector2(0f, -4f), 9f);

            var ticks = new Graphic[24];
            for (var i = 0; i < ticks.Length; i++)
                // Marks stay under the letters so they never strike through a cardinal.
                ticks[i] = F.Image(strip, $"Tick_{i}", S.white, UiTheme.WithAlpha(C.cyan, 0.55f), Center, new Vector2(0f, -14f),
                    new Vector2(1.5f, i % 3 == 0 ? 8f : 5f));
            var names = new[] { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            var cardinals = new TMP_Text[names.Length];
            for (var i = 0; i < names.Length; i++)
            {
                cardinals[i] = F.Label(strip, $"Cardinal_{names[i]}", names[i], UiTextStyle.Data, Center, Vector2.zero,
                    new Vector2(52f, 28f), color: i % 2 == 0 ? C.cyan : C.textDim);
            }

            var marker = F.Rect(area, "Marker", Top, new Vector2(0f, -40f), new Vector2(200f, 80f));
            var icon = F.Icon(marker, "Icon", S.diamond, C.cyan, Top, new Vector2(0f, -2f), 20f);
            var name = F.Label(marker, "Name", "", UiTextStyle.Caption, Top, new Vector2(0f, -24f), new Vector2(200f, 22f), color: C.cyan);
            var distance = F.Label(marker, "Distance", "", UiTextStyle.Heading, Top, new Vector2(0f, -45f), new Vector2(200f, 30f));

            AssetUtil.Set(module, "_strip", strip);
            AssetUtil.Set(module, "_cardinals", cardinals);
            AssetUtil.Set(module, "_ticks", ticks);
            AssetUtil.Set(module, "_marker", marker);
            AssetUtil.Set(module, "_markerIcon", icon);
            AssetUtil.Set(module, "_markerName", name);
            AssetUtil.Set(module, "_markerDistance", distance);
            return layer.gameObject;
        }

        private static GameObject Rank(Transform parent, RunController run)
        {
            var layer = F.Layer(parent, "RankPanel");
            var module = Module<RankPanelController>(layer.gameObject, run);
            var area = F.Rect(layer, "Area", TopRight, new Vector2(-Margin, -Margin), new Vector2(260f, 190f));
            F.Image(area, "Shade", S.softGlow, UiTheme.WithAlpha(C.background, 0.9f), Center, new Vector2(30f, 10f), new Vector2(440f, 300f));
            F.Label(area, "WaveLabel", "WAVE", UiTextStyle.Body, TopRight, Vector2.zero, new Vector2(260f, 28f),
                TextAlignmentOptions.MidlineRight, C.text);
            var wave = F.Label(area, "WaveNumber", "00", UiTextStyle.NumberXL, TopRight, new Vector2(0f, -22f), new Vector2(260f, 70f),
                TextAlignmentOptions.MidlineRight, C.cyan);
            var progress = F.SegmentedBar(area, "Progress", TopRight, new Vector2(0f, -98f), new Vector2(240f, 10f), 10, C.magenta, 4f);
            F.Label(area, "ScoreLabel", "SCORE", UiTextStyle.Caption, TopRight, new Vector2(-170f, -118f), new Vector2(90f, 36f),
                TextAlignmentOptions.MidlineRight, C.textDim);
            var score = F.Label(area, "Score", "0", UiTextStyle.NumberL, TopRight, new Vector2(0f, -114f), new Vector2(166f, 44f),
                TextAlignmentOptions.MidlineRight);

            var combo = F.Rect(area, "Combo", TopRight, new Vector2(0f, -158f), new Vector2(240f, 34f));
            F.Label(combo, "Label", "COMBO", UiTextStyle.Caption, TopRight, new Vector2(-80f, 0f), new Vector2(110f, 28f),
                TextAlignmentOptions.MidlineRight, C.warning);
            var value = F.Label(combo, "Value", "", UiTextStyle.Heading, TopRight, Vector2.zero, new Vector2(76f, 28f),
                TextAlignmentOptions.MidlineRight, C.warning);
            var decay = F.ProgressBar(combo, "Decay", TopRight, new Vector2(0f, -29f), new Vector2(150f, 4f), C.warning);
            decay.fillOrigin = 1;

            AssetUtil.Set(module, "_wave", wave);
            AssetUtil.Set(module, "_progress", progress);
            AssetUtil.Set(module, "_score", score);
            AssetUtil.Set(module, "_comboRoot", combo.gameObject);
            AssetUtil.Set(module, "_combo", value);
            AssetUtil.Set(module, "_comboDecay", decay);
            return layer.gameObject;
        }

        private static GameObject Radar(Transform parent, RunController run)
        {
            var layer = F.Layer(parent, "Radar");
            var module = Module<RadarController>(layer.gameObject, run);
            const float size = 216f;
            var area = F.Rect(layer, "Area", BottomLeft, new Vector2(Margin, Margin), new Vector2(size, size + 28f));
            var face = F.Rect(area, "Face", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(size, size));
            F.Fill(face, "Disc", S.dot, UiTheme.WithAlpha(C.background, 0.72f), size * 0.22f);
            F.Fill(face, "Glow", S.softGlow, UiTheme.WithAlpha(C.cyan, 0.1f), 14f);
            F.Fill(face, "Rings", S.radarFace, UiTheme.WithAlpha(C.cyan, 0.85f));
            var sweep = F.Fill(face, "Sweep", S.radarSweep, UiTheme.WithAlpha(C.cyan, 0.28f));
            var contacts = F.Stretch(face, "Contacts");
            var template = F.Image(contacts, "ContactTemplate", S.dot, C.danger, Center, Vector2.zero, new Vector2(12f, 12f));
            template.gameObject.SetActive(false);
            F.Icon(face, "Player", S.triangle, C.magenta, Center, Vector2.zero, 22f);
            var north = F.Label(face, "North", "N", UiTextStyle.Caption, Center, new Vector2(0f, size * 0.5f), new Vector2(24f, 22f), color: C.text);
            var distance = F.Label(area, "Distance", "", UiTextStyle.Data, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(size, 24f), color: C.cyan);

            AssetUtil.Set(module, "_contacts", contacts);
            AssetUtil.Set(module, "_contactTemplate", template);
            AssetUtil.Set(module, "_sweep", sweep.rectTransform);
            AssetUtil.Set(module, "_north", north.rectTransform);
            AssetUtil.Set(module, "_distance", distance);
            return layer.gameObject;
        }

        private static HealthShieldController Vitals(Transform parent, RunController run)
        {
            var layer = F.Layer(parent, "HealthShield");
            var module = Module<HealthShieldController>(layer.gameObject, run);
            var area = F.Rect(layer, "Area", BottomLeft, new Vector2(Margin + 234f, Margin + 28f), new Vector2(350f, 220f));
            F.Image(area, "Shade", S.softGlow, UiTheme.WithAlpha(C.background, 0.9f), BottomLeft, new Vector2(-70f, -70f), new Vector2(500f, 210f));

            var health = F.Rect(area, "Health", BottomLeft, new Vector2(0f, 4f), new Vector2(350f, 68f));
            var flashRect = F.Rect(health, "Flash", BottomLeft, new Vector2(-6f, -6f), new Vector2(362f, 80f));
            var flash = GroupOf(flashRect);
            F.Fill(flashRect, "Glow", S.panelGlow, UiTheme.WithAlpha(C.danger, 0.9f), 14f);
            F.Fill(flashRect, "Tint", S.panelFill, UiTheme.WithAlpha(C.danger, 0.25f));
            var icon = F.Icon(health, "Icon", S.health, C.magenta, BottomLeft, new Vector2(0f, 8f), 42f);
            var label = F.Label(health, "Label", "HEALTH", UiTextStyle.Data, BottomLeft, new Vector2(54f, 38f), new Vector2(250f, 26f),
                TextAlignmentOptions.BottomLeft);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var warning = F.Icon(health, "Warning", S.warning, C.danger, BottomLeft, new Vector2(310f, 40f), 24f);
            var pulse = warning.gameObject.AddComponent<UiPulse>();
            AssetUtil.Set(pulse, "_speed", 7f);
            var bar = F.SegmentedBar(health, "Bar", BottomLeft, new Vector2(54f, 10f), new Vector2(222f, 22f), 20, C.magenta);
            var value = F.Label(health, "Value", "", UiTextStyle.NumberL, BottomLeft, new Vector2(286f, 2f), new Vector2(76f, 40f),
                TextAlignmentOptions.MidlineLeft);

            var shield = F.Rect(area, "Shield", BottomLeft, new Vector2(0f, 78f), new Vector2(350f, 66f));
            F.Icon(shield, "Icon", S.shield, C.cyan, BottomLeft, new Vector2(0f, 8f), 42f);
            F.Label(shield, "Label", "SHIELD", UiTextStyle.Data, BottomLeft, new Vector2(54f, 38f), new Vector2(230f, 26f),
                TextAlignmentOptions.BottomLeft);
            var shieldBar = F.SegmentedBar(shield, "Bar", BottomLeft, new Vector2(54f, 10f), new Vector2(222f, 22f), 20, C.cyan);
            var shieldValue = F.Label(shield, "Value", "", UiTextStyle.NumberL, BottomLeft, new Vector2(286f, 2f), new Vector2(76f, 40f),
                TextAlignmentOptions.MidlineLeft);
            shield.gameObject.SetActive(false);

            var chips = F.Rect(area, "Upgrades", BottomLeft, new Vector2(0f, 82f), new Vector2(380f, 30f));
            var upgrades = Module<UpgradeChipsController>(chips.gameObject, run);
            var rects = new RectTransform[4];
            var labels = new TMP_Text[4];
            for (var i = 0; i < 4; i++)
            {
                var chip = F.Rect(chips, $"Chip_{i}", BottomLeft, Vector2.zero, new Vector2(92f, 28f));
                F.Fill(chip, "Fill", S.chipFill, T.PanelFill);
                F.Fill(chip, "Line", S.chipLine, UiTheme.WithAlpha(C.warning, 0.75f));
                labels[i] = F.Label(chip, "Text", "", UiTextStyle.Caption, Center, Vector2.zero, new Vector2(92f, 28f), color: C.warning);
                labels[i].characterSpacing = 0f;
                labels[i].fontSize = T.sizes.caption - 2f;
                rects[i] = chip;
            }

            AssetUtil.Set(upgrades, "_chips", rects);
            AssetUtil.Set(upgrades, "_labels", labels);
            AssetUtil.Set(module, "_bar", bar);
            AssetUtil.Set(module, "_value", value);
            AssetUtil.Set(module, "_label", label);
            AssetUtil.Set(module, "_icon", icon);
            AssetUtil.Set(module, "_warning", warning.gameObject);
            AssetUtil.Set(module, "_flash", flash);
            AssetUtil.Set(module, "_shieldRow", shield.gameObject);
            AssetUtil.Set(module, "_shieldBar", shieldBar);
            AssetUtil.Set(module, "_shieldValue", shieldValue);
            AssetUtil.Set(module, "_above", chips);
            return module;
        }

        private static WeaponHudController Weapon(Transform parent, RunController run)
        {
            var layer = F.Layer(parent, "WeaponHud");
            var module = Module<WeaponHudController>(layer.gameObject, run);
            const float width = 366f;
            var area = F.Rect(layer, "Area", BottomRight, new Vector2(-Margin, Margin), new Vector2(width, 218f));
            F.Image(area, "Shade", S.softGlow, UiTheme.WithAlpha(C.background, 0.95f), BottomRight, new Vector2(110f, -90f), new Vector2(620f, 390f));
            var line = F.Fill(area, "Frame", S.panelLine, UiTheme.WithAlpha(C.cyan, 0.28f));

            var name = F.Label(area, "Name", "", UiTextStyle.Data, TopLeft, new Vector2(16f, -8f), new Vector2(250f, 26f),
                TextAlignmentOptions.MidlineLeft, C.cyan);
            var mode = F.Label(area, "Mode", "", UiTextStyle.Caption, TopRight, new Vector2(-16f, -8f), new Vector2(80f, 26f),
                TextAlignmentOptions.MidlineRight, C.textDim);
            var accent = F.Image(area, "Accent", S.white, C.cyan, TopLeft, new Vector2(16f, -36f), new Vector2(width - 32f, 2f));
            var silhouette = F.Image(area, "Silhouette", S.rifle, C.cyan, TopRight, new Vector2(-18f, -42f), new Vector2(200f, 75f));
            silhouette.preserveAspect = true;
            F.Label(area, "AmmoLabel", "AMMO", UiTextStyle.Data, BottomLeft, new Vector2(16f, 54f), new Vector2(80f, 28f),
                TextAlignmentOptions.MidlineLeft, C.textDim);
            var ammo = F.Label(area, "Ammo", "", UiTextStyle.NumberXL, BottomRight, new Vector2(-16f, 40f), new Vector2(260f, 62f),
                TextAlignmentOptions.MidlineRight);
            ammo.fontSize = T.sizes.numberXL - 10f;
            ammo.textWrappingMode = TextWrappingModes.NoWrap;

            var fills = new Image[3];
            var lines = new Image[3];
            var labels = new TMP_Text[3];
            var locks = new GameObject[3];
            const float slot = (width - 32f - 12f) / 3f;
            for (var i = 0; i < 3; i++)
            {
                var box = F.Rect(area, $"Slot_{i + 1}", BottomLeft, new Vector2(16f + i * (slot + 6f), 10f), new Vector2(slot, 28f));
                fills[i] = F.Fill(box, "Fill", S.chipFill, T.PanelFill);
                lines[i] = F.Fill(box, "Line", S.chipLine, T.Line);
                labels[i] = F.Label(box, "Text", "", UiTextStyle.Caption, Center, new Vector2(-4f, 0f), new Vector2(slot - 6f, 28f));
                labels[i].characterSpacing = 0f;
                labels[i].fontSize = T.sizes.caption - 2f;
                locks[i] = F.Icon(box, "Lock", S.lockIcon, C.textDim, Right, new Vector2(-4f, 0f), 14f).gameObject;
            }

            AssetUtil.Set(module, "_name", name);
            AssetUtil.Set(module, "_mode", mode);
            AssetUtil.Set(module, "_silhouette", silhouette);
            AssetUtil.Set(module, "_silhouettes", new[] { S.rifle, S.shotgun, S.energy });
            AssetUtil.Set(module, "_ammo", ammo);
            AssetUtil.Set(module, "_accents", new Graphic[] { name, accent, silhouette, line });
            AssetUtil.Set(module, "_slotFills", fills);
            AssetUtil.Set(module, "_slotLines", lines);
            AssetUtil.Set(module, "_slotLabels", labels);
            AssetUtil.Set(module, "_slotLocks", locks);
            return module;
        }

        private static BossHudController Boss(Transform parent, RunController run)
        {
            var layer = F.Layer(parent, "BossBar");
            var module = Module<BossHudController>(layer.gameObject, run);
            const float width = 620f;
            var body = F.HoloPanel(layer, "Body", Top, new Vector2(0f, -156f), new Vector2(width, 88f), UiTheme.WithAlpha(C.danger, 0.7f));
            var line = body.Find("Line").GetComponent<Image>();
            var title = F.Label(body, "Name", "WARDEN", UiTextStyle.Heading, TopLeft, new Vector2(18f, -6f), new Vector2(150f, 32f),
                TextAlignmentOptions.MidlineLeft);
            var phase = F.Label(body, "Phase", "", UiTextStyle.Data, TopLeft, new Vector2(160f, -8f), new Vector2(120f, 30f),
                TextAlignmentOptions.MidlineLeft, C.textDim);
            var icon = F.Icon(body, "StateIcon", S.warning, C.danger, TopRight, new Vector2(-170f, -9f), 26f);
            var state = F.Label(body, "State", "", UiTextStyle.Data, TopRight, new Vector2(-18f, -8f), new Vector2(146f, 30f),
                TextAlignmentOptions.MidlineRight);
            var bar = F.SegmentedBar(body, "Health", Top, new Vector2(0f, -40f), new Vector2(width - 36f, 16f), 40, C.danger, 5f);
            var instruction = F.Label(body, "Instruction", "", UiTextStyle.Caption, new Vector2(0.5f, 0f), new Vector2(0f, 6f),
                new Vector2(width - 36f, 22f));
            var glitch = F.Glitch(layer.gameObject, title);

            AssetUtil.Set(module, "_body", body.gameObject);
            AssetUtil.Set(module, "_bar", bar);
            AssetUtil.Set(module, "_phase", phase);
            AssetUtil.Set(module, "_state", state);
            AssetUtil.Set(module, "_instruction", instruction);
            AssetUtil.Set(module, "_line", line);
            AssetUtil.Set(module, "_stateIcon", icon);
            AssetUtil.Set(module, "_glitch", glitch);
            // The mission panel is the widest corner module.
            AssetUtil.Set(module, "_sideReserve", Margin + 408f);
            return module;
        }

        private static CombatNotificationController Notifications(Transform parent, RunController run)
        {
            var layer = F.Layer(parent, "Notifications");
            var module = Module<CombatNotificationController>(layer.gameObject, run);
            var body = F.Stretch(layer, "Body");

            var bannerRect = F.Rect(body, "Banner", Center, new Vector2(0f, 132f), new Vector2(640f, 76f));
            var banner = GroupOf(bannerRect);
            F.Image(bannerRect, "Shade", S.softGlow, UiTheme.WithAlpha(C.background, 0.85f), Center, Vector2.zero, new Vector2(780f, 150f));
            var line = F.Image(bannerRect, "Line", S.white, C.cyan, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(420f, 2f));
            var title = F.Label(bannerRect, "Title", "", UiTextStyle.NumberL, Top, Vector2.zero, new Vector2(640f, 46f));
            title.characterSpacing = 5f;
            var detail = F.Label(bannerRect, "Detail", "", UiTextStyle.Data, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(640f, 24f));
            var glitch = F.Glitch(layer.gameObject, title);

            const int count = 4;
            var rows = new CanvasGroup[count];
            var labels = new TMP_Text[count];
            var icons = new Image[count];
            for (var i = 0; i < count; i++)
            {
                var row = F.Rect(body, $"Feed_{i}", Right, new Vector2(-Margin, 128f - i * 36f), new Vector2(340f, 32f));
                rows[i] = GroupOf(row);
                F.Fill(row, "Fill", S.chipFill, UiTheme.WithAlpha(C.background, 0.65f));
                icons[i] = F.Icon(row, "Icon", S.diamond, C.cyan, Right, new Vector2(-10f, 0f), 14f);
                labels[i] = F.Label(row, "Text", "", UiTextStyle.Caption, Right, new Vector2(-32f, 0f), new Vector2(300f, 32f),
                    TextAlignmentOptions.MidlineRight);
                labels[i].characterSpacing = 0f;
            }

            AssetUtil.Set(module, "_body", body.gameObject);
            AssetUtil.Set(module, "_banner", banner);
            AssetUtil.Set(module, "_bannerTitle", title);
            AssetUtil.Set(module, "_bannerDetail", detail);
            AssetUtil.Set(module, "_bannerLine", line);
            AssetUtil.Set(module, "_glitch", glitch);
            AssetUtil.Set(module, "_rows", rows);
            AssetUtil.Set(module, "_rowLabels", labels);
            AssetUtil.Set(module, "_rowIcons", icons);
            return module;
        }
    }
}
