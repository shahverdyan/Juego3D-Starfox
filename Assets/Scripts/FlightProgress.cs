using UnityEngine;
using UnityEngine.UI;

// Reuse the scene's Distance fill and its track. All positions are in HUD reference pixels.
public sealed class FlightProgress
{
    const float Width = 432;
    static readonly Color Ink = new(.015f, .046f, .095f, .92f);
    static readonly Color Ice = new(.10f, .91f, 1f);
    static readonly Color Ahead = new(.66f, .78f, .87f);
    static readonly Color Amber = new(1f, .69f, .28f);

    readonly RectTransform fill, pointer;
    readonly (float position, Image mark, Text label)[] stops;

    public FlightProgress(Canvas hud, Image distance, Font font, int first, int second, int count)
    {
        // The old meter sprite fades at both ends. Use a solid strip right up to the pointer.
        distance.sprite = null;
        distance.type = Image.Type.Simple;
        fill = distance.rectTransform;
        var panel = Add<Image>("Flight path", hud.transform, new Vector2(.5f, 0), 0, 40, Width + 104, 52);
        panel.color = Ink;
        var track = (RectTransform)fill.parent;
        track.SetParent(panel.transform, false);
        Layout(track, new Vector2(.5f, .5f), 0, 10, Width, 4);
        Layout(fill, new Vector2(0, .5f), 0, 0, 0, 4);
        distance.raycastTarget = track.GetComponent<Image>().raycastTarget = false;

        (float, Image, Text) Stop(int block, string title)
        {
            float t = (float)block / count;
            Vector2 anchor = new(t, .5f);
            var mark = Add<Image>(title, track, anchor, 0, 0, 10, 10);
            mark.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            Add<Image>("Inset", mark.transform, new Vector2(.5f, .5f), 0, 0, 5, 5).color = Ink;
            var label = Add<Text>(title + " label", track, anchor, 0, -20, 98, 21);
            label.font = font;
            label.fontStyle = FontStyle.Bold;
            label.fontSize = 14;
            label.alignment = TextAnchor.MiddleCenter;
            label.text = title;
            return (t, mark, label);
        }

        stops = new[] { Stop(0, "INICIO"), Stop(first, "CP 1"), Stop(second, "CP 2"), Stop(count, "WARDEN") };
        var cursor = Add<Image>("Pilot", track, new Vector2(0, .5f), 0, 0, 14, 14);
        cursor.color = Color.white;
        pointer = cursor.rectTransform;
        pointer.localRotation = Quaternion.Euler(0, 0, 45);
        Add<Image>("Core", pointer, new Vector2(.5f, .5f), 0, 0, 9, 9).color = Ice;
        SetPosition(0);
    }

    public void SetPosition(float fraction)
    {
        fraction = Mathf.Clamp01(fraction);
        fill.anchorMax = new Vector2(fraction, .5f);
        pointer.anchorMin = pointer.anchorMax = fill.anchorMax;
        foreach (var (position, mark, label) in stops)
        {
            Color color = position == 1 ? Amber : fraction >= position ? Ice : Ahead;
            if (label.color != color) label.color = mark.color = color;
        }
    }

    static T Add<T>(string name, Transform parent, Vector2 anchor, float x, float y, float w, float h)
        where T : Graphic
    {
        var ui = new GameObject(name, typeof(RectTransform), typeof(T)) { layer = parent.gameObject.layer };
        var graphic = ui.GetComponent<T>();
        graphic.raycastTarget = false;
        ui.transform.SetParent(parent, false);
        Layout(graphic.rectTransform, anchor, x, y, w, h);
        return graphic;
    }

    static void Layout(RectTransform rect, Vector2 anchor, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(w, h);
    }
}
