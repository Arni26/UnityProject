using UnityEngine;

public partial class Game
{
    static readonly Color UiBg = new Color(0.055f, 0.06f, 0.07f, 0.90f);
    static readonly Color UiBg2 = new Color(0.10f, 0.11f, 0.125f, 0.96f);
    static readonly Color UiSlot = new Color(0.14f, 0.15f, 0.17f, 0.95f);
    static readonly Color UiLine = new Color(0.30f, 0.32f, 0.35f, 1f);
    static readonly Color UiAmber = new Color(1f, 0.78f, 0.28f);
    static readonly Color UiText = new Color(0.92f, 0.92f, 0.90f);
    static readonly Color UiDim = new Color(0.58f, 0.60f, 0.63f);
    static readonly Color UiGood = new Color(0.42f, 0.88f, 0.48f);
    static readonly Color UiBad = new Color(0.92f, 0.26f, 0.22f);

    GUIStyle sTxt, sMed, sBig, sSmall, sBtn, sFld;
    GUIStyle sUi, sUiB, sTiny, sHead, sCap;
    Texture2D white, vign;

    float uiW = 1280f;
    float uiH = 720f;

    void InitGUI()
    {
        white = new Texture2D(1, 1);
        white.SetPixel(0, 0, Color.white);
        white.Apply();

        int n = 128;
        vign = new Texture2D(n, n, TextureFormat.RGBA32, false);
        vign.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = (x - n * 0.5f) / (n * 0.5f);
                float dy = (y - n * 0.5f) / (n * 0.5f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                vign.SetPixel(x, y, new Color(0, 0, 0, Mathf.SmoothStep(0.32f, 1.1f, d) * 0.90f));
            }
        }
        vign.Apply();

        sTxt = new GUIStyle(GUI.skin.label);
        sTxt.fontSize = 18;
        sTxt.wordWrap = true;
        sTxt.richText = true;

        sMed = new GUIStyle(sTxt);
        sMed.fontSize = 22;
        sMed.fontStyle = FontStyle.Bold;

        sBig = new GUIStyle(sTxt);
        sBig.fontSize = 34;
        sBig.fontStyle = FontStyle.Bold;
        sBig.alignment = TextAnchor.MiddleCenter;

        sSmall = new GUIStyle(sTxt);
        sSmall.fontSize = 14;

        sUi = new GUIStyle(sTxt);
        sUi.fontSize = 15;

        sUiB = new GUIStyle(sUi);
        sUiB.fontStyle = FontStyle.Bold;

        sTiny = new GUIStyle(sTxt);
        sTiny.fontSize = 12;
        sTiny.wordWrap = false;

        sHead = new GUIStyle(sTxt);
        sHead.fontSize = 13;
        sHead.fontStyle = FontStyle.Bold;
        sHead.wordWrap = false;

        sCap = new GUIStyle(sHead);
        sCap.fontSize = 12;
        sCap.alignment = TextAnchor.MiddleCenter;

        sBtn = new GUIStyle(GUI.skin.button);
        sBtn.fontSize = 15;
        sBtn.fontStyle = FontStyle.Bold;
        SetButtonLook(sBtn,
            MakeButtonTexture(new Color(0.16f, 0.17f, 0.19f), new Color(0.38f, 0.40f, 0.44f)),
            MakeButtonTexture(new Color(0.22f, 0.20f, 0.14f), UiAmber),
            MakeButtonTexture(new Color(0.42f, 0.32f, 0.10f), UiAmber));
        sBtn.normal.textColor = UiText;
        sBtn.hover.textColor = UiAmber;
        sBtn.active.textColor = Color.white;
        sBtn.focused.textColor = UiText;

        sFld = new GUIStyle(GUI.skin.textField);
        sFld.fontSize = 26;
        sFld.alignment = TextAnchor.MiddleCenter;
        Texture2D fieldTex = MakeButtonTexture(new Color(0.03f, 0.05f, 0.04f), new Color(0.30f, 0.62f, 0.36f));
        SetButtonLook(sFld, fieldTex, fieldTex, fieldTex);
        sFld.normal.textColor = new Color(0.6f, 1f, 0.68f);
        sFld.focused.textColor = sFld.normal.textColor;
        sFld.hover.textColor = sFld.normal.textColor;
    }

    static Texture2D MakeButtonTexture(Color fill, Color edge)
    {
        int n = 12;
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Point;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                bool border = x == 0 || y == 0 || x == n - 1 || y == n - 1;
                bool corner = (x == 0 || x == n - 1) && (y == 0 || y == n - 1);
                Color c = fill;
                if (border) c = edge;
                if (corner) c = Color.clear;
                t.SetPixel(x, y, c);
            }
        }
        t.Apply();
        return t;
    }

    static void SetButtonLook(GUIStyle style, Texture2D normal, Texture2D hover, Texture2D active)
    {
        style.border = new RectOffset(3, 3, 3, 3);
        style.normal.background = normal;
        style.hover.background = hover;
        style.active.background = active;
        style.focused.background = normal;
    }

    void Txt(Rect r, string t, GUIStyle st, Color c, TextAnchor a = TextAnchor.UpperLeft)
    {
        TextAnchor old = st.alignment;
        st.alignment = a;
        GUI.color = new Color(0, 0, 0, 0.92f * c.a);
        GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), t, st);
        GUI.color = c;
        GUI.Label(r, t, st);
        GUI.color = Color.white;
        st.alignment = old;
    }

    void Fill(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, white);
        GUI.color = Color.white;
    }

    void RFill(Rect r, Color c, float radius = 6f)
    {
        GUI.DrawTexture(r, white, ScaleMode.StretchToFill, true, 0f, c, 0f, radius);
    }

    void RLine(Rect r, Color c, float width = 1.5f, float radius = 6f)
    {
        GUI.DrawTexture(r, white, ScaleMode.StretchToFill, true, 0f, c, width, radius);
    }

    void Panel(Rect r)
    {
        Panel(r, UiBg, Color.clear);
    }

    void Panel(Rect r, Color background, Color accent)
    {
        RFill(new Rect(r.x + 3, r.y + 4, r.width, r.height), new Color(0, 0, 0, 0.35f), 8f);
        RFill(r, background, 8f);
        RLine(r, UiLine, 1.5f, 8f);
        if (accent.a > 0f) RFill(new Rect(r.x + 10, r.y, r.width - 20, 3), accent, 1.5f);
    }

    void Header(float x, float y, string text, Color accent)
    {
        RFill(new Rect(x, y + 3, 3, 13), accent, 1f);
        Txt(new Rect(x + 9, y, 400, 20), text, sHead, accent);
    }

    void KeyCap(Rect r, string key, bool active = true)
    {
        RFill(r, active ? new Color(0.85f, 0.85f, 0.82f) : new Color(0.32f, 0.33f, 0.35f), 3f);
        RFill(new Rect(r.x, r.yMax - 3, r.width, 3), new Color(0, 0, 0, 0.35f), 2f);
        GUI.color = active ? new Color(0.08f, 0.08f, 0.09f) : new Color(0.7f, 0.7f, 0.7f);
        GUI.Label(new Rect(r.x, r.y - 1, r.width, r.height), key, sCap);
        GUI.color = Color.white;
    }

    float KeyWidth(string key)
    {
        return Mathf.Max(20f, sCap.CalcSize(new GUIContent(key)).x + 10f);
    }

    float TextWidth(string text, GUIStyle style)
    {
        return style.CalcSize(new GUIContent(text)).x;
    }

    void Icon(Rect r, string key, Color tint)
    {
        DrawSprite(r, Sprites.Get(key), tint);
    }

    void DrawSprite(Rect r, Sprite sprite, Color tint)
    {
        if (sprite == null || sprite.texture == null) return;
        Rect tr = sprite.textureRect;
        Texture2D tex = sprite.texture;

        float k = Mathf.Min(r.width / tr.width, r.height / tr.height);
        if (k >= 1f) k = Mathf.Floor(k);
        Rect dest = new Rect(0, 0, tr.width * k, tr.height * k);
        dest.center = r.center;

        Rect uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
        GUI.color = tint;
        GUI.DrawTextureWithTexCoords(dest, tex, uv);
        GUI.color = Color.white;
    }

    void Bar(Rect r, float value, float lag, Color color)
    {
        RFill(r, new Color(0.03f, 0.03f, 0.035f, 0.95f), 3f);
        Rect inner = new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4);
        if (lag > value)
            RFill(new Rect(inner.x, inner.y, inner.width * Mathf.Clamp01(lag), inner.height), new Color(1f, 0.92f, 0.75f, 0.85f), 2f);
        if (value > 0.001f)
        {
            Rect f = new Rect(inner.x, inner.y, Mathf.Max(3f, inner.width * Mathf.Clamp01(value)), inner.height);
            RFill(f, color, 2f);
            Fill(new Rect(f.x + 1, f.y + 1, f.width - 2, Mathf.Max(1f, f.height * 0.3f)), new Color(1, 1, 1, 0.22f));
        }
        for (int i = 1; i < 10; i++)
            Fill(new Rect(inner.x + inner.width * i / 10f, inner.y, 1, inner.height), new Color(0, 0, 0, 0.35f));
    }

    void Chip(Rect r, string text, Color textColor, Color background)
    {
        RFill(r, background, 5f);
        Txt(r, text, sUi, textColor, TextAnchor.MiddleCenter);
    }

    static float Pulse(float speed = 4f)
    {
        return 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed);
    }

    bool Hover(Rect r)
    {
        return r.Contains(Event.current.mousePosition);
    }

    bool MenuButton(Rect r, string text, string subText = null, bool enabled = true)
    {
        bool hover = enabled && Hover(r);
        Color bg = hover ? new Color(0.22f, 0.19f, 0.10f, 0.95f) : new Color(0.08f, 0.085f, 0.10f, 0.88f);
        RFill(r, bg, 6f);
        RLine(r, hover ? UiAmber : new Color(1, 1, 1, 0.1f), hover ? 2f : 1f, 6f);
        if (hover) RFill(new Rect(r.x, r.y + 8, 4, r.height - 16), UiAmber, 2f);

        Color textColor = enabled ? (hover ? UiAmber : UiText) : new Color(0.4f, 0.4f, 0.42f);
        if (string.IsNullOrEmpty(subText))
        {
            Txt(new Rect(r.x + 22, r.y, r.width - 30, r.height), text, sUiB, textColor, TextAnchor.MiddleLeft);
        }
        else
        {
            Txt(new Rect(r.x + 22, r.y + 4, r.width - 30, r.height * 0.55f), text, sUiB, textColor, TextAnchor.MiddleLeft);
            Txt(new Rect(r.x + 22, r.y + r.height * 0.5f, r.width - 30, r.height * 0.45f), subText, sTiny, UiDim, TextAnchor.MiddleLeft);
        }

        if (!enabled) return false;
        if (GUI.Button(r, GUIContent.none, GUIStyle.none))
        {
            Sfx.PlayClick();
            return true;
        }
        return false;
    }

    bool SmallButton(Rect r, string text)
    {
        return GUI.Button(r, text, sBtn);
    }
}
