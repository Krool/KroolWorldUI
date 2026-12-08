using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KroolWorldUI.Features
{
    /// <summary>
    /// A gold dot on recipes and build pieces the character has learned but not looked at yet: on
    /// the crafting list's rows (and the crafting tabs that hold them), and on the build menu's
    /// pieces, tags and tabs. Pointing at one and resting there, moving a controller's selection onto
    /// it, clicking it or crafting it clears it, with a short fade. The description of a recipe or
    /// piece that is new, or was looked at this session, opens with the game's own unlock line
    /// ("New crafting recipe", "New build piece"), which says what the dot meant.
    ///
    /// "Learned" is the game's own list (Player.m_knownRecipes: item names for recipes, piece names
    /// for pieces), the one behind its "New recipe" message. What has been looked at is kept per
    /// character in the mod's own file, BepInEx/config/KroolWorldUI/seen_name_id.txt. The first
    /// time a character is loaded, everything it already knows counts as looked at, so only what it
    /// learns from then on gets a dot; a brand new character knows nothing yet, so its first recipes
    /// get dots too. Nothing of the game's is written.
    /// </summary>
    internal static class NewRecipes
    {
        internal static ConfigEntry<bool> Enabled;

        private const string Section = "New Recipes";

        internal static void BindConfig(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", true,
                "A dot on recipes and build pieces you have unlocked but not looked at yet, and on the tabs that " +
                "hold them. Point at one or select it and the dot goes.");
            Enabled.SettingChanged += (s, e) => RefreshAll();
        }

        // ------------------------------------------------------------------ what is new

        private const string Header = "KroolWorldUI seen 1";

        private static PlayerProfile _profile; // whose list _seen is
        private static string _path;           // its file; null when this session must not write it
        private static HashSet<string> _seen;  // null until read for the current character
        private static bool _dead;             // the character's list could not be made: no dots for it
        private static AccessTools.FieldRef<Player, HashSet<string>> _known;
        // Looked at this session: their descriptions still say "New" until the player logs off.
        private static readonly HashSet<string> _session = new HashSet<string>(StringComparer.Ordinal);

        internal static bool IsNew(Recipe recipe) =>
            recipe != null && recipe.m_item != null && IsNew(recipe.m_item.m_itemData?.m_shared?.m_name);

        internal static bool IsNew(Piece piece) =>
            piece != null && !piece.m_repairPiece && !piece.m_removePiece && IsNew(piece.m_name);

        private static bool IsNew(string token)
        {
            if (!Enabled.Value || string.IsNullOrEmpty(token))
                return false;
            var player = Player.m_localPlayer;
            if (player == null)
                return false;
            Sync(player);
            // Known as well as unseen: a world that unlocks everything shows recipes nobody has learned.
            return _seen != null && !_seen.Contains(token) && player.IsRecipeKnown(token);
        }

        /// <summary>New, or looked at earlier this session.</summary>
        private static bool IsFresh(string token) =>
            IsNew(token) || (Enabled.Value && token != null && _session.Contains(token));

        /// <summary>Records a recipe or piece as looked at; true when it was new.</summary>
        private static bool Mark(string token)
        {
            if (!IsNew(token) || !_seen.Add(token))
                return false;
            _session.Add(token);
            Save();
            return true;
        }

        // Read as soon as the game has loaded the character (or, for a brand new one, given it its
        // starting items), before anything can be learned this session. Player.Load alone would miss
        // a new character: the game never calls it for one.
        [HarmonyPatch(typeof(PlayerProfile), nameof(PlayerProfile.LoadPlayerData))]
        private static class Loaded
        {
            private static void Postfix(Player player)
            {
                try
                {
                    if (Enabled.Value && player != null && ReferenceEquals(player, Player.m_localPlayer))
                        Sync(player);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"New recipes: {e}");
                }
            }
        }

        /// <summary>
        /// Makes the list the current character's: its file, or, the first time, everything it
        /// knows now. Cheap when nothing changed. A file that cannot be read is left alone, and the
        /// session keeps its list in memory.
        /// </summary>
        private static void Sync(Player player)
        {
            var profile = Game.instance?.GetPlayerProfile();
            if (profile == null || (ReferenceEquals(profile, _profile) && (_seen != null || _dead)))
                return;
            if (!ReferenceEquals(profile, _profile))
                _session.Clear();
            _profile = profile;
            _seen = null;
            _path = null;
            _dead = false;
            try
            {
                string name = profile.GetFilename();
                if (string.IsNullOrEmpty(name))
                {
                    _dead = true;
                    return;
                }
                string id = profile.GetPlayerID().ToString(System.Globalization.CultureInfo.InvariantCulture);
                string path = Path.Combine(BepInEx.Paths.ConfigPath, "KroolWorldUI", $"seen_{RecapStore.SafeName(name)}_{id}.txt");
                if (!File.Exists(path) && File.Exists(path + ".new"))
                    File.Move(path + ".new", path);
                if (File.Exists(path))
                {
                    var lines = File.ReadAllLines(path);
                    if (lines.Length > 0 && lines[0] == Header)
                    {
                        _seen = new HashSet<string>(lines.Skip(1).Where(l => l.Length > 0), StringComparer.Ordinal);
                        _path = path;
                        return;
                    }
                    if (lines.Length > 0 && lines[0].StartsWith("KroolWorldUI seen ", StringComparison.Ordinal))
                    {
                        // Another version's: kept in memory only, so what is unlocked this session still
                        // gets a dot, and the file stays as it is.
                        _seen = Known(player);
                        Plugin.Log.LogWarning("New recipes: the seen list is from another version of the mod. It is left as it is; only what you unlock this session gets a dot.");
                        return;
                    }
                    // Emptied or damaged: start again from what the character knows, keeping a copy.
                    try { File.Copy(path, path + ".bad", true); }
                    catch { /* the copy is a courtesy */ }
                    Plugin.Log.LogWarning("New recipes: the seen list was empty or damaged; started it again from what this character knows (old copy kept as .bad).");
                }
                _seen = Known(player);
                _path = path;
                Save();
                Plugin.Log.LogInfo($"New recipes: started a seen list with the {_seen.Count} recipes and pieces this character knows.");
            }
            catch (Exception e)
            {
                // Without a list, everything known would look new: no dots rather than all of them.
                _seen = null;
                _path = null;
                _dead = true;
                Plugin.Log.LogWarning($"New recipes: seen list not read ({e.Message}); nothing gets a dot this session.");
            }
        }

        private static HashSet<string> Known(Player player)
        {
            if (_known == null)
                _known = AccessTools.FieldRefAccess<Player, HashSet<string>>("m_knownRecipes");
            return new HashSet<string>(_known(player), StringComparer.Ordinal);
        }

        private static void Save()
        {
            if (_path == null || _seen == null)
                return;
            try
            {
                var sb = new StringBuilder();
                sb.Append(Header).Append('\n');
                foreach (var token in _seen.OrderBy(t => t, StringComparer.Ordinal))
                    sb.Append(token).Append('\n');
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                // Whole file to a spare name first, so a crash mid-write cannot leave half a file.
                string spare = _path + ".new";
                File.WriteAllText(spare, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(_path))
                    File.Delete(_path);
                File.Move(spare, _path);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"New recipes: seen list not saved: {e.Message}");
            }
        }

        private static void RefreshAll()
        {
            try
            {
                RefreshRows(false);
                if (Hud.instance != null && Hud.instance.m_buildUi != null && Hud.instance.m_buildUi.gameObject.activeSelf)
                    RefreshBuild(Hud.instance.m_buildUi, false);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"New recipes: {e}");
            }
        }

        // ------------------------------------------------------------------ the dot

        internal const string DotName = "KroolWorldUI_New";
        private static Sprite _dot;
        private static Sprite _wash;

        /// <summary>
        /// A gold dot with a dark rim and a soft glow, <paramref name="size"/> pixels across, centered
        /// <paramref name="offset"/> from the parent's <paramref name="anchor"/> point. It never takes clicks.
        /// </summary>
        internal static Image NewDot(Transform parent, float size, Vector2 anchor, Vector2 offset)
        {
            var img = HudKit.NewImage(DotName, parent, Color.white);
            img.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; // in case the button lays out its children
            img.sprite = DotSprite();
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = offset;
            img.transform.SetAsLastSibling();
            return img;
        }

        /// <summary>
        /// Shows or hides a dot (or a row's glow). With <paramref name="animate"/>, hiding plays a short
        /// swell and fade first, so a look visibly lands; anything else is at once.
        /// </summary>
        internal static void SetMark(GameObject mark, bool on, bool animate, bool swell = true)
        {
            if (mark == null)
                return;
            var vanish = mark.GetComponent<Vanish>();
            if (on || !animate || !mark.activeInHierarchy)
            {
                if (vanish != null)
                    vanish.Stop();
                if (mark.activeSelf != on)
                    mark.SetActive(on);
                return;
            }
            if (vanish != null && vanish.Playing)
                return;
            (vanish != null ? vanish : mark.AddComponent<Vanish>()).Play(swell);
        }

        /// <summary>A mark playing out: it swells a little and fades, then hides.</summary>
        private sealed class Vanish : MonoBehaviour
        {
            private const float Length = 0.3f;
            private Graphic _graphic;
            private float _alpha = 1f;   // the graphic's own alpha, put back after
            private float _since = -1f;  // playing since; -1 when not
            private bool _swell;
            private bool _hideNext;      // its panel closed mid-play: hide it on the next frame it is shown

            internal bool Playing => _since >= 0f;

            internal void Play(bool swell)
            {
                if (_graphic == null)
                    _graphic = GetComponent<Graphic>();
                if (_graphic == null)
                {
                    gameObject.SetActive(false);
                    return;
                }
                if (!Playing && !_hideNext)
                    _alpha = _graphic.color.a;
                _swell = swell;
                _hideNext = false;
                _since = Time.unscaledTime;
            }

            /// <summary>Back to its full look, at once.</summary>
            internal void Stop()
            {
                if (Playing || _hideNext)
                {
                    SetAlpha(_alpha);
                    transform.localScale = Vector3.one;
                }
                _since = -1f;
                _hideNext = false;
            }

            private void Update()
            {
                if (_hideNext)
                {
                    Stop();
                    gameObject.SetActive(false);
                    return;
                }
                if (!Playing)
                    return;
                float t = (Time.unscaledTime - _since) / Length;
                if (t >= 1f)
                {
                    Stop();
                    gameObject.SetActive(false);
                    return;
                }
                float left = 1f - t;
                SetAlpha(_alpha * left * left);
                if (_swell)
                    transform.localScale = Vector3.one * (1f + 0.5f * t);
            }

            // Closed mid-play: it ends hidden, without flashing back first.
            private void OnDisable()
            {
                if (!Playing)
                    return;
                _since = -1f;
                _hideNext = true;
                SetAlpha(0f);
                transform.localScale = Vector3.one;
            }

            private void SetAlpha(float a)
            {
                if (_graphic == null)
                    return;
                var c = _graphic.color;
                c.a = a;
                _graphic.color = c;
            }
        }

        // Kept for the whole game: two tiny textures, shared by every dot.
        private static Sprite DotSprite()
        {
            if (_dot != null)
                return _dot;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            var gold = new Color(1f, 0.82f, 0.35f);
            var light = new Color(1f, 0.95f, 0.72f);
            var rim = new Color(0.12f, 0.07f, 0.02f);
            const float core = 7.5f, edge = 9.5f, glow = 15.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16f, 16f));
                    // Glow under everything, then the rim, then the core, each edge softened by a pixel.
                    float g = d < glow ? 0.45f * Mathf.Pow(1f - Mathf.Clamp01((d - edge) / (glow - edge)), 2f) : 0f;
                    var c = new Color(gold.r, gold.g, gold.b, g);
                    c = Over(c, new Color(rim.r, rim.g, rim.b, 0.9f), Mathf.Clamp01(edge + 0.5f - d));
                    var fill = Color.Lerp(light, gold, Mathf.Clamp01(d / core));
                    c = Over(c, fill, Mathf.Clamp01(core + 0.5f - d));
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _dot = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _dot;
        }

        /// <summary><paramref name="top"/> drawn over <paramref name="under"/> at <paramref name="cover"/> (0-1).</summary>
        private static Color Over(Color under, Color top, float cover)
        {
            float a = top.a * cover;
            float outA = a + under.a * (1f - a);
            if (outA <= 0f)
                return new Color(0f, 0f, 0f, 0f);
            var rgb = ((Vector4)top * a + (Vector4)under * under.a * (1f - a)) / outA;
            return new Color(rgb.x, rgb.y, rgb.z, outA);
        }

        /// <summary>A gold wash that fades out to the right, for a crafting row's background.</summary>
        private static Sprite WashSprite()
        {
            if (_wash != null)
                return _wash;
            const int w = 64;
            var tex = new Texture2D(w, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[w];
            for (int x = 0; x < w; x++)
                pixels[x] = new Color(1f, 0.8f, 0.35f, 0.24f * Mathf.Pow(1f - x / (w - 1f), 1.5f));
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _wash = Sprite.Create(tex, new Rect(0, 0, w, 1), new Vector2(0.5f, 0.5f), 100f);
            return _wash;
        }

        // ------------------------------------------------------------------ looking

        /// <summary>
        /// How long the pointer (or a controller's selection) must rest on something before it counts
        /// as looked at. A sweep across the grid stays new.
        /// </summary>
        private const float Dwell = 0.4f;

        /// <summary>
        /// Pixels the mouse must travel over something that came under it while still before a rest
        /// starts: a hand settling on the mouse is not a look.
        /// </summary>
        private const float Nudge = 6f;

        private static int _travelFrame = -1;
        private static float _travel;

        /// <summary>
        /// How far the mouse moved this frame (a touch counts as a deliberate point). Something can
        /// come under a still pointer without a look: a menu opens with the cursor already on it, a list
        /// scrolls or is rebuilt under it. A rest starts when the pointer moves onto the thing, or once
        /// it has moved <see cref="Nudge"/> pixels over it.
        /// </summary>
        private static float PointerTravel()
        {
            int frame = Time.frameCount;
            if (frame != _travelFrame)
            {
                _travelFrame = frame;
                try
                {
                    _travel = ZInput.IsTouchActive() ? Nudge : ZInput.GetMouseDelta().magnitude;
                }
                catch
                {
                    _travel = 0f;
                }
            }
            return _travel;
        }

        // The description opens with the game's own unlock line, in the dot's gold.
        private const string Gold = "#FFD159";

        private static string WithLine(string token, string english, string description)
        {
            string line = $"<color={Gold}>{L10n.Game(token, english)}</color>";
            return string.IsNullOrEmpty(description) ? line : line + "\n" + description;
        }

        // ------------------------------------------------------------------ crafting list

        /// <summary>On a new crafting row: what it is, and its marks. Resting the pointer on the row clears them.</summary>
        private sealed class RowMark : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            public string Token;
            public GameObject Dot;
            public GameObject Wash;
            private bool _over;
            private float _since = -1f; // resting since; -1 while the pointer has not moved over the row
            private float _moved;       // mouse travel over the row while waiting

            public void OnPointerEnter(PointerEventData data)
            {
                _over = true;
                _moved = 0f;
                _since = PointerTravel() > 0f ? Time.unscaledTime : -1f;
            }

            public void OnPointerExit(PointerEventData data) => _over = false;

            private void OnDisable() => _over = false;

            private void Update()
            {
                if (!_over)
                    return;
                if (_since < 0f)
                {
                    _moved += PointerTravel();
                    if (_moved >= Nudge)
                        _since = Time.unscaledTime;
                    return;
                }
                if (Time.unscaledTime - _since < Dwell)
                    return;
                _over = false;
                Seen(Token);
            }

            internal void Show(bool on, bool animate)
            {
                SetMark(Dot, on, animate);
                SetMark(Wash, on, animate, swell: false);
            }
        }

        private static FieldInfo _available;
        private static FieldInfo _selected;
        private static PropertyInfo _pRecipe, _pItem, _pElement;
        private static bool _rowsBroken;
        private static bool _detailsBroken;

        private static bool BindRows()
        {
            if (_pElement != null)
                return true;
            if (_rowsBroken)
                return false;
            _available = AccessTools.Field(typeof(InventoryGui), "m_availableRecipes");
            _selected = AccessTools.Field(typeof(InventoryGui), "m_selectedRecipe");
            var pair = AccessTools.Inner(typeof(InventoryGui), "RecipeDataPair");
            _pRecipe = pair != null ? AccessTools.Property(pair, "Recipe") : null;
            _pItem = pair != null ? AccessTools.Property(pair, "ItemData") : null;
            var element = pair != null ? AccessTools.Property(pair, "InterfaceElement") : null;
            if (_available == null || _selected == null || _pRecipe == null || _pItem == null || element == null)
            {
                _rowsBroken = true;
                Plugin.Log.LogWarning("New recipes: the crafting list changed in a game update; no dots there.");
                return false;
            }
            _pElement = element;
            return true;
        }

        // The game rebuilds every row whenever the list changes, so each build gets fresh marks.
        [HarmonyPatch(typeof(InventoryGui), "UpdateRecipeList")]
        private static class Rows
        {
            private static void Postfix(InventoryGui __instance)
            {
                if (!Enabled.Value || !BindRows())
                    return;
                try
                {
                    foreach (var row in (IList)_available.GetValue(__instance))
                    {
                        // Upgrade rows are items already made, not recipes to learn.
                        if (_pItem.GetValue(row) != null)
                            continue;
                        var recipe = (Recipe)_pRecipe.GetValue(row);
                        if (IsNew(recipe))
                            MarkRow((GameObject)_pElement.GetValue(row), recipe.m_item.m_itemData.m_shared.m_name);
                    }
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"New recipes (crafting list): {e}");
                }
            }
        }

        private static void MarkRow(GameObject element, string token)
        {
            if (element == null || element.GetComponent<RowMark>() != null)
                return;
            var mark = element.AddComponent<RowMark>();
            mark.Token = token;

            // The wash goes just above the row's own background, under its icon, name and highlight.
            var wash = HudKit.NewImage(DotName + "_wash", element.transform, Color.white);
            wash.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            wash.sprite = WashSprite();
            var wrt = wash.rectTransform;
            HudKit.Stretch(wrt);
            wrt.offsetMin = new Vector2(2f, 2f);
            wrt.offsetMax = new Vector2(-2f, -2f);
            var bkg = element.transform.Find("bkg");
            wash.transform.SetSiblingIndex(bkg != null ? bkg.GetSiblingIndex() + 1 : 0);
            mark.Wash = wash.gameObject;

            // The dot sits on the icon's top-left corner, like a badge.
            var icon = element.transform.Find("icon");
            mark.Dot = NewDot(icon != null ? icon : element.transform, 16f, new Vector2(0f, 1f), new Vector2(3f, -3f)).gameObject;
        }

        // Clicking a row is a deliberate look, at once.
        [HarmonyPatch(typeof(InventoryGui), "OnSelectedRecipe")]
        private static class Clicked
        {
            private static void Postfix(InventoryGui __instance) => SeenSelected(__instance);
        }

        // So is crafting it: on a controller, a recipe alone in its list has nowhere to move to.
        [HarmonyPatch(typeof(InventoryGui), "OnCraftPressed")]
        private static class Crafted
        {
            private static void Prefix(InventoryGui __instance) => SeenSelected(__instance);
        }

        private static string _padToken;  // the row a controller moved onto, counted once it rests there
        private static float _padSince;

        /// <summary>
        /// A controller's up and down. Only those presses count: the game reselects a row by itself
        /// whenever the list is rebuilt (opening a station, switching a crafting tab), and that is no look.
        /// The row moved onto counts after resting on it; pressing at the end of the list (or on its
        /// only row) counts for the row already selected.
        /// </summary>
        [HarmonyPatch(typeof(InventoryGui), "UpdateRecipeGamepadInput")]
        private static class PadMoved
        {
            private static void Prefix(InventoryGui __instance, out object __state)
            {
                __state = null;
                try
                {
                    if (Enabled.Value && BindRows() && PadUpDown())
                        __state = _selected.GetValue(__instance);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"New recipes (crafting list): {e}");
                }
            }

            private static void Postfix(InventoryGui __instance, object __state)
            {
                try
                {
                    if (__state != null)
                    {
                        var now = _selected.GetValue(__instance);
                        if (ReferenceEquals(_pRecipe.GetValue(now), _pRecipe.GetValue(__state))
                            && ReferenceEquals(_pItem.GetValue(now), _pItem.GetValue(__state)))
                        {
                            Seen(TokenOf(now));
                            _padToken = null;
                        }
                        else
                        {
                            _padToken = TokenOf(now);
                            _padSince = Time.unscaledTime;
                        }
                        return;
                    }
                    if (_padToken == null)
                        return;
                    float rested = Time.unscaledTime - _padSince;
                    if (rested < Dwell)
                        return;
                    string token = _padToken;
                    _padToken = null;
                    // Long gone (the panel closed in between): not a look at whatever is selected now.
                    if (rested < Dwell + 1f && TokenOf(_selected.GetValue(__instance)) == token)
                        Seen(token);
                }
                catch (Exception e)
                {
                    _padToken = null;
                    Plugin.Log.LogError($"New recipes (crafting list): {e}");
                }
            }

            // The game's own checks for moving through the list.
            private static bool PadUpDown() =>
                ZInput.GetButtonDown("JoyLStickDown") || ZInput.GetButtonDown("JoyDPadDown")
                || ZInput.GetButtonDown("JoyLStickUp") || ZInput.GetButtonDown("JoyDPadUp");
        }

        /// <summary>
        /// The selected recipe's description opens with the game's "New crafting recipe" while it is
        /// new and for the rest of the session once looked at. The game writes the text every frame
        /// while the panel is open, so this adds the line every frame too.
        /// </summary>
        [HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
        private static class RecipeDetails
        {
            private static void Postfix(InventoryGui __instance)
            {
                if (_detailsBroken || !Enabled.Value)
                    return;
                try
                {
                    var text = __instance.m_recipeDecription;
                    if (text == null || !text.enabled || !BindRows())
                        return;
                    string token = TokenOf(_selected.GetValue(__instance));
                    if (token != null && IsFresh(token))
                        text.text = WithLine("$msg_newrecipe", "New crafting recipe", text.text);
                }
                catch (Exception e)
                {
                    _detailsBroken = true; // every frame otherwise: once is enough to report
                    Plugin.Log.LogError($"New recipes (recipe details): {e}");
                }
            }
        }

        private static void SeenSelected(InventoryGui gui)
        {
            try
            {
                if (Enabled.Value && BindRows())
                    Seen(TokenOf(_selected.GetValue(gui)));
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"New recipes (crafting list): {e}");
            }
        }

        /// <summary>
        /// The recipe's name for a selected pair, or null for an upgrade or nothing. The pair may
        /// point at a destroyed row (the game keeps it across rebuilds), so this goes by recipe.
        /// </summary>
        private static string TokenOf(object pair)
        {
            if (pair == null || _pItem.GetValue(pair) != null)
                return null;
            var recipe = _pRecipe.GetValue(pair) as Recipe;
            return recipe != null && recipe.m_item != null ? recipe.m_item.m_itemData?.m_shared?.m_name : null;
        }

        private static void Seen(string token)
        {
            try
            {
                if (Mark(token))
                    RefreshRows(true);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"New recipes: {e}");
            }
        }

        /// <summary>Clears the marks of rows now seen (two recipes can make the same item), and the tabs'.</summary>
        private static void RefreshRows(bool animate)
        {
            var gui = InventoryGui.instance;
            if (gui != null && gui.m_recipeListRoot != null)
                foreach (var mark in gui.m_recipeListRoot.GetComponentsInChildren<RowMark>(true))
                    mark.Show(IsNew(mark.Token), animate);
            CraftingTabs.RefreshNew(animate);
        }

        // ------------------------------------------------------------------ build menu

        private static bool _buildBroken;
        private static bool _pieceDetailsBroken;
        private static int _auto;                    // inside the game's own selecting
        private static int _navigating;              // inside a controller's move onto a piece
        private static BuildUiPieceButton _candidate; // the new piece the pointer or selection is resting on
        private static Piece _candidatePiece;         // its piece then (buttons are pooled)
        private static float _candidateSince;         // resting since; -1 while the pointer has not moved onto it
        private static float _candidateMoved;         // mouse travel over it while waiting
        private static PieceTable _scratch;           // a stand-in tool holding only the new pieces
        private static AccessTools.FieldRef<BuildUi, List<BuildUiPieceButton>> _pieceButtons;
        private static AccessTools.FieldRef<BuildUi, List<BuildUiTagButton>> _tagButtons;
        private static AccessTools.FieldRef<BuildUi, BuildUiTagButton> _allTagsButton;
        private static AccessTools.FieldRef<BuildUi, List<Button>> _tabButtons;
        private static AccessTools.FieldRef<BuildUi, List<IPieceList>> _pieceLists;
        private static AccessTools.FieldRef<BuildUi, int> _currentList;
        private static AccessTools.FieldRef<BuildUi, BuildUiPieceButton> _hovered;
        private static AccessTools.FieldRef<BuildUiPieceButton, Image> _favoriteStar;
        private static AccessTools.FieldRef<BuildUi, PieceTable> _currentTool;
        private static readonly List<Piece> _temp = new List<Piece>();

        private static bool BindBuild()
        {
            if (_currentTool != null)
                return true;
            if (_buildBroken)
                return false;
            try
            {
                _pieceButtons = AccessTools.FieldRefAccess<BuildUi, List<BuildUiPieceButton>>("m_pieceButtons");
                _tagButtons = AccessTools.FieldRefAccess<BuildUi, List<BuildUiTagButton>>("m_tagButtons");
                _allTagsButton = AccessTools.FieldRefAccess<BuildUi, BuildUiTagButton>("m_showAllTagsButton");
                _tabButtons = AccessTools.FieldRefAccess<BuildUi, List<Button>>("m_tabButtons");
                _pieceLists = AccessTools.FieldRefAccess<BuildUi, List<IPieceList>>("m_pieceLists");
                _currentList = AccessTools.FieldRefAccess<BuildUi, int>("m_currentPieceList");
                _hovered = AccessTools.FieldRefAccess<BuildUi, BuildUiPieceButton>("m_currentHoveredPieceButton");
                _favoriteStar = AccessTools.FieldRefAccess<BuildUiPieceButton, Image>("m_favoriteStar");
                _currentTool = AccessTools.FieldRefAccess<BuildUi, PieceTable>("m_currentBuildTool");
                return true;
            }
            catch (Exception e)
            {
                _buildBroken = true;
                _currentTool = null;
                Plugin.Log.LogWarning($"New recipes: the build menu changed in a game update; no dots there ({e.Message}).");
                return false;
            }
        }

        // Buttons are pooled and set up again for each list, so the dot follows the piece.
        [HarmonyPatch(typeof(BuildUiPieceButton), nameof(BuildUiPieceButton.Setup))]
        private static class PieceSetup
        {
            private static void Postfix(BuildUiPieceButton __instance)
            {
                try
                {
                    PieceDot(__instance, IsNew(__instance.Piece), false);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"New recipes (build menu): {e}");
                }
            }
        }

        /// <summary>
        /// The game selecting a piece by itself, not the player: the piece in hand (or the first one)
        /// when the menu opens, and the first piece of a list without tags (Recent) on a controller.
        /// </summary>
        [HarmonyPatch]
        private static class AutoSelect
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(BuildUi), nameof(BuildUi.OpenBuildMenu));
                var first = AccessTools.Method(typeof(BuildUi), "SelectFirstAvailableButton");
                if (first != null)
                    yield return first;
            }

            private static void Prefix()
            {
                _auto++;
                _candidate = null;
            }

            private static Exception Finalizer(Exception __exception)
            {
                if (_auto > 0)
                    _auto--;
                return __exception;
            }
        }

        // A controller moving onto a piece (or the right trigger jumping to the first): a deliberate
        // move, with no mouse movement to show for it.
        [HarmonyPatch(typeof(BuildUi), nameof(BuildUi.OnNavigatedToPieceButton))]
        private static class Navigated
        {
            private static void Prefix() => _navigating++;

            private static Exception Finalizer(Exception __exception)
            {
                if (_navigating > 0)
                    _navigating--;
                return __exception;
            }
        }

        // Called for the mouse pointing at a piece and for a controller moving onto one; the look counts
        // once it rests there (BuildUi.Update below).
        [HarmonyPatch(typeof(BuildUi), nameof(BuildUi.OnHoverPiece))]
        private static class Hovered
        {
            private static void Postfix(BuildUiPieceButton button)
            {
                try
                {
                    if (_auto > 0 || button == null || !IsNew(button.Piece))
                    {
                        _candidate = null;
                        return;
                    }
                    bool moved = _navigating > 0 || PointerTravel() > 0f;
                    // The game hovers the same piece more than once as it selects it: keep the rest going.
                    if (ReferenceEquals(button, _candidate) && button.Piece == _candidatePiece)
                    {
                        if (_candidateSince < 0f && moved)
                            _candidateSince = Time.unscaledTime;
                        return;
                    }
                    _candidate = button;
                    _candidatePiece = button.Piece;
                    _candidateSince = moved ? Time.unscaledTime : -1f;
                    _candidateMoved = 0f;
                }
                catch (Exception e)
                {
                    _candidate = null;
                    Plugin.Log.LogError($"New recipes (build menu): {e}");
                }
            }
        }

        // Choosing a piece (a click, or A on a controller) is a deliberate look, at once: the menu
        // closes on it, before any rest could count.
        [HarmonyPatch(typeof(BuildUi), nameof(BuildUi.OnSelectPiece))]
        private static class Chosen
        {
            private static void Postfix(BuildUi __instance, Piece piece)
            {
                try
                {
                    _candidate = null;
                    if (IsNew(piece) && Mark(piece.m_name))
                        RefreshBuild(__instance, false);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"New recipes (build menu): {e}");
                }
            }
        }

        [HarmonyPatch(typeof(BuildUi), "Update")]
        private static class Resting
        {
            private static void Postfix(BuildUi __instance)
            {
                if (_candidate == null)
                    return;
                try
                {
                    if (!BindBuild() || !_candidate.isActiveAndEnabled || !ReferenceEquals(_hovered(__instance), _candidate)
                        || _candidate.Piece != _candidatePiece)
                    {
                        _candidate = null;
                        return;
                    }
                    if (_candidateSince < 0f)
                    {
                        // Under the pointer without it moving there (the menu opened under it).
                        _candidateMoved += PointerTravel();
                        if (_candidateMoved >= Nudge)
                            _candidateSince = Time.unscaledTime;
                        return;
                    }
                    if (Time.unscaledTime - _candidateSince < Dwell)
                        return;
                    var piece = _candidatePiece;
                    _candidate = null;
                    if (IsNew(piece) && Mark(piece.m_name))
                        RefreshBuild(__instance, true);
                }
                catch (Exception e)
                {
                    _candidate = null;
                    Plugin.Log.LogError($"New recipes (build menu): {e}");
                }
            }
        }

        // Tags are rebuilt for each list and tool; mark the ones holding something new.
        [HarmonyPatch(typeof(BuildUi), "UpdateTagButtons")]
        private static class TagsBuilt
        {
            private static void Postfix(BuildUi __instance)
            {
                try
                {
                    RefreshTags(__instance, false);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"New recipes (build menu): {e}");
                }
            }
        }

        /// <summary>
        /// While the build menu is open, the piece's description opens with the game's "New build piece"
        /// (or "New dish") while it is new and for the rest of the session once looked at. The game
        /// writes the text every frame, so this adds the line every frame too.
        /// </summary>
        [HarmonyPatch(typeof(Hud), "SetupPieceInfo")]
        private static class PieceDetails
        {
            private static void Postfix(Hud __instance, Piece piece)
            {
                if (piece == null || _pieceDetailsBroken || !Enabled.Value)
                    return;
                try
                {
                    var text = __instance.m_pieceDescription;
                    if (text == null || !Hud.IsPieceSelectionVisible() || piece.m_repairPiece || piece.m_removePiece
                        || !IsFresh(piece.m_name))
                        return;
                    bool dish = piece.m_category == Piece.PieceCategory.Food || piece.m_category == Piece.PieceCategory.Meads
                        || piece.m_category == Piece.PieceCategory.Feasts;
                    text.text = dish
                        ? WithLine("$msg_newdish", "New dish", text.text)
                        : WithLine("$msg_newpiece", "New build piece", text.text);
                }
                catch (Exception e)
                {
                    _pieceDetailsBroken = true; // every frame otherwise: once is enough to report
                    Plugin.Log.LogError($"New recipes (piece details): {e}");
                }
            }
        }

        private static void RefreshBuild(BuildUi ui, bool animate)
        {
            if (!BindBuild())
                return;
            foreach (var button in _pieceButtons(ui))
                if (button != null)
                    PieceDot(button, IsNew(button.Piece), animate);
            RefreshTags(ui, animate);
        }

        /// <summary>
        /// Dots on the tags and tabs that hold a new piece. Each list is asked about a stand-in tool
        /// holding only the new pieces, so a tag costs a look at those few, not at the whole tool
        /// (By Material reads every piece's materials).
        /// </summary>
        private static void RefreshTags(BuildUi ui, bool animate)
        {
            if (!BindBuild())
                return;
            var tool = _currentTool(ui);
            var lists = _pieceLists(ui);
            var fresh = tool != null && Enabled.Value ? NewPieces(tool) : null;
            try
            {
                bool any = fresh != null && fresh.m_availablePieces.Count > 0;
                var tabs = _tabButtons(ui);
                for (int i = 0; i < tabs.Count; i++)
                    if (tabs[i] != null)
                        CornerDot(tabs[i].transform, any && i < lists.Count && Holds(lists[i], -1, fresh), animate, 14f, new Vector2(1f, 1f), new Vector2(-9f, -9f));

                int current = _currentList(ui);
                var list = any && current >= 0 && current < lists.Count ? lists[current] : null;
                var all = _allTagsButton(ui);
                if (all != null)
                    CornerDot(all.transform, list != null && Holds(list, -1, fresh), animate, 14f, new Vector2(1f, 0.5f), new Vector2(-12f, 0f));
                foreach (var tag in _tagButtons(ui))
                    if (tag != null)
                        CornerDot(tag.transform, list != null && Holds(list, tag.m_tagId, fresh), animate, 14f, new Vector2(1f, 0.5f), new Vector2(-12f, 0f));
            }
            finally
            {
                fresh?.m_availablePieces.Clear(); // hold no pieces between uses
            }
        }

        private static PieceTable NewPieces(PieceTable tool)
        {
            if (_scratch == null)
            {
                var go = new GameObject("KroolWorldUI_NewPieces");
                go.SetActive(false);
                go.hideFlags = HideFlags.HideAndDontSave;
                UnityEngine.Object.DontDestroyOnLoad(go);
                _scratch = go.AddComponent<PieceTable>();
            }
            _scratch.m_availablePieces.Clear();
            foreach (var piece in tool.m_availablePieces)
                if (IsNew(piece))
                    _scratch.m_availablePieces.Add(piece);
            return _scratch;
        }

        private static bool Holds(IPieceList list, int tagId, PieceTable fresh)
        {
            _temp.Clear();
            try
            {
                list.GetAvailablePiecesWithTag(tagId, fresh, _temp);
                foreach (var piece in _temp)
                    if (IsNew(piece))
                        return true;
                return false;
            }
            finally
            {
                _temp.Clear();
            }
        }

        /// <summary>The piece button's dot, in the top corner away from its favorite star.</summary>
        private static void PieceDot(BuildUiPieceButton button, bool on, bool animate)
        {
            var dot = button.transform.Find(DotName);
            if (dot == null)
            {
                if (!on)
                    return;
                float corner = 0f;
                var star = BindBuild() ? _favoriteStar(button) : null;
                var rt = (RectTransform)button.transform;
                if (star != null)
                {
                    var center = rt.InverseTransformPoint(star.rectTransform.TransformPoint(star.rectTransform.rect.center));
                    if (center.x < rt.rect.center.x)
                        corner = 1f;
                }
                dot = NewDot(button.transform, 18f, new Vector2(corner, 1f), new Vector2(corner > 0f ? -8f : 8f, -8f)).transform;
            }
            if (on)
                dot.SetAsLastSibling();
            SetMark(dot.gameObject, on, animate);
        }

        private static void CornerDot(Transform parent, bool on, bool animate, float size, Vector2 anchor, Vector2 offset)
        {
            var dot = parent.Find(DotName);
            if (dot == null)
            {
                if (!on)
                    return;
                dot = NewDot(parent, size, anchor, offset).transform;
            }
            if (on)
                dot.SetAsLastSibling();
            SetMark(dot.gameObject, on, animate);
        }
    }
}
