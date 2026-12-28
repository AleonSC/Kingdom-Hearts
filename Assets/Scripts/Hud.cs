using UnityEngine;
using UnityEngine.UI;

/// <summary>Command menu bottom left, HP / MP / form gauge bottom right, target health on top, lock-on marker.</summary>
public class Hud : MonoBehaviour
{
    static readonly Color Panel = new Color(.05f, .09f, .2f, .78f), Lit = new Color(.16f, .42f, .85f, .92f), Faint = new Color(1, 1, 1, .45f);
    const string Controls =
        "<b>Keyboard + mouse</b>\nWASD  move      Mouse  camera\nLeft click  attack\nSpace  jump, again to double jump, hold to glide\n" +
        "Shift  roll (moving), guard (still), air dash (in air)\nTab  lock on      Wheel  switch target\nHold right click + attack  airstep to the enemy\n1-4  magic      E  form change      R  restart\nIn the form: two swords, Shift blinks, or (still) a barrier: hold it\n\n" +
        "<b>Gamepad</b>\nA / Cross  attack      B / Circle  jump, glide\nX / Square  roll, guard, air dash      Y / Triangle  form change\n" +
        "RB / R1  lock on      RT / R2 + attack  airstep\nHold LB / L1 + button  magic\n\nH / Select  hide this";

    Font font;
    RectTransform canvas, marker, situation;
    RectTransform hp, mp, form, foe;
    Image mpImage;
    GameObject foeBox, help, over;
    Text foeName, wave, situationText, attackText, overText;
    readonly Text[] magic = new Text[4];
    readonly Image[] magicRows = new Image[4];
    Camera view;

    void Awake()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var go = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1;
        canvas = (RectTransform)go.transform;
        view = Camera.main;

        // Command menu, bottom left. Rows stack upwards.
        Vector2 left = Vector2.zero;
        for (int i = 3; i >= 0; i--)
        {
            magicRows[i] = Box(canvas, left, new Vector2(50, 50 + (3 - i) * 46), new Vector2(270, 42), Panel);
            magic[i] = Label(magicRows[i].transform, "", 24, TextAnchor.MiddleLeft);
        }
        var attack = Box(canvas, left, new Vector2(50, 50 + 4 * 46), new Vector2(290, 48), Lit);
        attackText = Label(attack.transform, "Attack", 28, TextAnchor.MiddleLeft);
        var sit = Box(canvas, left, new Vector2(50, 50 + 5 * 46 + 14), new Vector2(330, 50), new Color(.85f, .55f, .1f, .95f));
        situation = sit.rectTransform;
        situationText = Label(sit.transform, "", 26, TextAnchor.MiddleLeft);

        // Meters, bottom right.
        var right = new Vector2(1, 0);
        hp = Meter(right, new Vector2(-50, 104), new Vector2(460, 26), new Color(.35f, .85f, .35f), "HP");
        mp = Meter(right, new Vector2(-50, 74), new Vector2(360, 18), new Color(.25f, .55f, 1), "MP");
        mpImage = mp.GetComponent<Image>();
        form = Meter(right, new Vector2(-50, 50), new Vector2(360, 12), new Color(1, .75f, .2f), "");

        // Target, top middle.
        var top = new Vector2(.5f, 1);
        var box = Box(canvas, top, new Vector2(0, -50), new Vector2(520, 16), Panel);
        foeBox = box.gameObject;
        foe = Fill(box.transform, new Color(.95f, .3f, .3f));
        foeName = Label(box.transform, "", 24, TextAnchor.UpperCenter);
        foeName.rectTransform.offsetMin = new Vector2(0, -40);
        foeName.rectTransform.offsetMax = new Vector2(0, -20);
        foeName.verticalOverflow = VerticalWrapMode.Overflow;

        wave = Label(Box(canvas, Vector2.one, new Vector2(-50, -40), new Vector2(190, 48), Panel).transform, "", 26, TextAnchor.MiddleCenter);

        var helpBox = Box(canvas, new Vector2(0, 1), new Vector2(50, -40), new Vector2(690, 480), Panel);
        help = helpBox.gameObject;
        Label(helpBox.transform, Controls, 20, TextAnchor.UpperLeft).rectTransform.offsetMax = new Vector2(-16, -14);

        // Lock-on marker: a turned square outline.
        marker = new GameObject("Marker", typeof(RectTransform)).GetComponent<RectTransform>();
        marker.SetParent(canvas, false);
        marker.sizeDelta = Vector2.zero;
        for (int i = 0; i < 4; i++)
        {
            var bar = Box(marker, new Vector2(.5f, .5f), Quaternion.Euler(0, 0, i * 90) * new Vector2(0, 24), new Vector2(26, 5), Color.white).rectTransform;
            bar.localRotation = Quaternion.Euler(0, 0, i * 90);
        }

        var end = Box(canvas, new Vector2(.5f, .5f), Vector2.zero, new Vector2(760, 190), Panel);
        over = end.gameObject;
        overText = Label(end.transform, "", 40, TextAnchor.MiddleCenter);
        over.SetActive(false);
    }

    void LateUpdate()
    {
        var game = Game.Instance;
        var p = game.Player;
        if (p == null) return;
        if (GameInput.Help) help.SetActive(!help.activeSelf);

        Set(hp, p.Hp / p.maxHp);
        Set(mp, p.Mp / p.maxMp);
        mpImage.color = p.MpCharging ? new Color(1, .4f, .7f) : new Color(.25f, .55f, 1);
        Set(form, p.InForm ? p.FormLeft / p.formTime : p.Gauge / 100);

        bool canChange = p.InForm || p.Gauge >= 100;
        situation.gameObject.SetActive(canChange);
        situationText.text = p.InForm ? "E   Form finisher" : "E   Form change";
        attackText.text = p.Aiming && p.AimTarget != null ? "Airstep" : "Attack";
        for (int i = 0; i < 4; i++)
        {
            magic[i].text = $"{i + 1}   {Player.MagicNames[i]}";
            magic[i].color = p.MpCharging ? Faint : Color.white;
            magicRows[i].color = GameInput.ShortcutsHeld ? Lit : Panel;
        }

        wave.text = game.Wave > 0 ? $"Wave {game.Wave}" : "Ready";
        if (game.Over && !over.activeSelf)
        {
            overText.text = $"Defeated on wave {game.Wave}\n<size=26>Press R or Start to try again</size>";
            over.SetActive(true);
        }

        var target = p.Aiming ? p.AimTarget : game.Camera.Locked;
        foeBox.SetActive(target != null);
        bool show = false;
        if (target != null)
        {
            Set(foe, target.Health01);
            foeName.text = target.Title;
            var at = view.WorldToScreenPoint(target.Centre);
            show = at.z > 0;
            if (show) marker.position = new Vector3(at.x, at.y, 0);
            marker.localRotation = Quaternion.Euler(0, 0, 45 + (p.Aiming ? Time.unscaledTime * 200 : 0));
        }
        marker.gameObject.SetActive(show);
    }

    // Building blocks --------------------------------------------------------------------------------------------

    static void Set(RectTransform fill, float amount)
    {
        fill.gameObject.SetActive(amount > .015f);
        fill.anchorMax = new Vector2(Mathf.Clamp01(amount), 1);
    }

    /// <summary>A flat box. The anchor is both the screen corner it hangs on and its own pivot.</summary>
    static Image Box(Transform parent, Vector2 anchor, Vector2 at, Vector2 size, Color colour)
    {
        var image = new GameObject("Box", typeof(RectTransform)).AddComponent<Image>();
        var r = image.rectTransform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = anchor;
        r.anchoredPosition = at;
        r.sizeDelta = size;
        image.color = colour;
        image.raycastTarget = false;
        return image;
    }

    static RectTransform Fill(Transform parent, Color colour)
    {
        var r = Box(parent, Vector2.zero, Vector2.zero, Vector2.zero, colour).rectTransform;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(3, 3);
        r.offsetMax = new Vector2(-3, -3);
        return r;
    }

    RectTransform Meter(Vector2 anchor, Vector2 at, Vector2 size, Color colour, string name)
    {
        var box = Box(canvas, anchor, at, size, Panel);
        var fill = Fill(box.transform, colour);
        if (name != "")
        {
            var text = Label(box.transform, name, 20, TextAnchor.MiddleRight);
            text.rectTransform.anchorMax = new Vector2(0, 1);
            text.rectTransform.offsetMin = new Vector2(-70, 0);
            text.rectTransform.offsetMax = new Vector2(-10, 0);
            text.verticalOverflow = VerticalWrapMode.Overflow;
        }
        return fill;
    }

    Text Label(Transform parent, string words, int size, TextAnchor align)
    {
        var text = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
        var r = text.rectTransform;
        r.SetParent(parent, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(16, 0);
        r.offsetMax = new Vector2(-16, 0);
        text.font = font;
        text.fontSize = size;
        text.alignment = align;
        text.color = Color.white;
        text.text = words;
        text.raycastTarget = false;
        return text;
    }
}
