using LocalExile.Client.Sdk.Engine;

namespace LocalExile.Mods.ModFinder.Client;

/// <summary>The game's own window art, loaded from the player's client (nothing is shipped with the mod).
/// Sprites are parts of the client's UI sheets; their spots come from its Art/UIImages1.txt.</summary>
public sealed class Art(IOverlayService overlay, Action<string> log)
{
    readonly record struct Sprite(int Sheet, int X, int Y, int W, int H);

    static readonly Dictionary<string, Sprite> Sprites = new(StringComparer.Ordinal)
    {
        ["PanelTitleBar"] = new(1, 981, 881, 970, 124),
        ["PanelFrameBottom"] = new(1, 946, 1185, 937, 46),
        ["Background1"] = new(1, 1700, 476, 256, 256),
        ["ButtonBackground"] = new(1, 1623, 1636, 269, 73),
        ["FourDropPanel"] = new(1, 529, 1973, 32, 32),
        ["OrnateRight"] = new(1, 1601, 1765, 10, 64),
        ["ButtonGenericNormalLeft"] = new(3, 499, 640, 32, 58),
        ["ButtonGenericNormalMiddle"] = new(3, 432, 641, 32, 58),
        ["ButtonGenericNormalRight"] = new(3, 326, 652, 31, 58),
        ["ButtonGenericHoverLeft"] = new(1, 925, 1060, 32, 58),
        ["ButtonGenericHoverMiddle"] = new(3, 8, 642, 32, 58),
        ["ButtonGenericHoverRight"] = new(3, 113, 642, 31, 58),
        ["CheckBoxUnchecked2Left"] = new(3, 450, 575, 32, 58),
        ["CheckBoxUnchecked2Middle"] = new(3, 401, 575, 32, 58),
        ["CheckBoxUnchecked2Right"] = new(3, 513, 574, 32, 58),
        ["CheckBoxChecked2Left"] = new(3, 106, 576, 32, 58),
        ["CheckBoxChecked2Middle"] = new(3, 57, 576, 32, 58),
        ["CheckBoxChecked2Right"] = new(3, 8, 576, 32, 58),
        ["ButtonCloseNormal"] = new(3, 300, 718, 41, 41),
        ["ButtonCloseHover"] = new(3, 629, 723, 41, 41),
        // The inventory's own buttons use the 4K generic set at this game resolution. The smaller variants above are
        // for the picker's compact controls; these keep the opener on the same ornate art as Identify and Sort.
        ["OpenerNormalLeft"] = new(5, 1970, 325, 43, 78),
        ["OpenerNormalMiddle"] = new(5, 1978, 755, 43, 78),
        ["OpenerNormalRight"] = new(6, 216, 81, 42, 78),
        ["OpenerHoverLeft"] = new(5, 1970, 411, 43, 78),
        ["OpenerHoverMiddle"] = new(5, 1978, 669, 43, 78),
        ["OpenerHoverRight"] = new(6, 157, 81, 42, 78),
        ["TabLabelLeft"] = new(3, 458, 812, 31, 42),
        ["TabLabelMiddle"] = new(3, 318, 860, 27, 42),
        ["TabLabelRight"] = new(3, 172, 795, 31, 42),
    };

    const string Sheets = "Art/Textures/Interface/2D/2DArt/UIImages/Common/", Passives = "Art/2DArt/SkillIcons/passives/";

    /// <summary>A passive tree icon for each pick group, in ModTable.Keys order.</summary>
    static readonly string[] Icons =
    [
        "life1", "lifepercentage", "energyshield", "ArmourNode", "evasion", "shieldblock", "SpellSuppresionNode", "MaxManaNode", "plusdexterity", "increasedrunspeeddex",
        "ElementalResistance2", "FireResistNode", "ColdResistNode", "LightningResistNode", "ChaosResistNode", "attackspeed", "castspeed", "criticalstrikechance", "accuracy", "AtlasTrees/ItemQuantityandRarity",
        "PhysicalDamageNode", "FireDamagenode", "ColdDamagenode", "LightningDamagenode", "ElementalDamagenode", "ChaosDamage", "damagespells", "DamageOverTime", "miniondamageBlue", "KeepersEquipmentNotable",
        "elementaldamage",
        "PhysicalDamageNode", "damage", "FireDamagenode", "firedamage", "ColdDamagenode", "colddamage", "LightningDamagenode", "lightningint", "ChaosDamage", "ChaosDamage",
        "ElementalDamagenode", "elementaldamage", "criticalstrikechance", "criticalstrikechance",
    ];

    readonly Dictionary<int, (OverlayTextureHandle Tex, float W, float H)> _sheets = [];
    readonly OverlayTextureHandle[] _icons = new OverlayTextureHandle[Icons.Length];
    int _next, _missing;

    /// <summary>True once everything is loaded and both sheets are there; until then the picker draws plain boxes.</summary>
    public bool Ready { get; private set; }
    /// <summary>True when both 4K sheets are available for the inventory-style opener.</summary>
    public bool OpenerReady => _sheets.ContainsKey(5) && _sheets.ContainsKey(6);

    /// <summary>Loads one texture per call. The mod loads with the client, so the two big sheets (0.1 s) are read before the player is in the game.</summary>
    public void LoadNext()
    {
        if (_next >= Icons.Length + 4) return;
        int at = _next++;
        string path = at == 0 ? Sheets + "1.dds" : at == 1 ? Sheets + "3.dds"
            : at < Icons.Length + 2 ? Passives + Icons[at - 2] + ".dds"
            : Sheets + "4K/" + (at == Icons.Length + 2 ? "3.dds" : "4.dds");
        OverlayTextureHandle tex = default;
        try { tex = overlay.LoadGameTexture(path); }
        catch (Exception e) { log($"art {path} failed: {e.Message}"); }
        if (!tex.IsValid) { _missing++; log($"art {path}: missing"); }
        else if (at >= 2 && at < Icons.Length + 2) _icons[at - 2] = tex;
        else if (overlay.TryGetTextureSize(tex, out uint w, out uint h) && w > 0 && h > 0)
            _sheets[at == 0 ? 1 : at == 1 ? 3 : at == Icons.Length + 2 ? 5 : 6] = (tex, w, h);
        if (_next < Icons.Length + 4) return;
        Ready = _sheets.ContainsKey(1) && _sheets.ContainsKey(3);
        log($"art loaded: {_sheets.Count} of 4 sheets, {Icons.Length + 4 - _missing} of {Icons.Length + 4} files");
    }

    /// <summary>Draws a sprite, or the part of it between u0..u1 and v0..v1 (0 to 1; u0 above u1 mirrors it).</summary>
    public void Draw(IOverlayDraw ui, string name, float x0, float y0, float x1, float y1, uint tint = 0xFFFFFFFFu, float u0 = 0f, float u1 = 1f, float v0 = 0f, float v1 = 1f)
    {
        var s = Sprites[name];
        var (tex, w, h) = _sheets[s.Sheet];
        // Half a texel in from the edges, so a neighbour on the sheet never bleeds in.
        float U(float u) => (s.X + 0.5f + u * (s.W - 1f)) / w;
        float V(float v) => (s.Y + 0.5f + v * (s.H - 1f)) / h;
        ui.DrawImage(tex, x0, y0, x1, y1, tint, U(u0), V(v0), U(u1), V(v1));
    }

    public bool Icon(IOverlayDraw ui, int group, float x0, float y0, float x1, float y1, uint tint)
    {
        if (!_icons[group].IsValid) return false;
        ui.DrawImage(_icons[group], x0, y0, x1, y1, tint);
        return true;
    }
}
