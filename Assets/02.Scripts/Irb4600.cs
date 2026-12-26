using UnityEngine;
using UnityEngine.InputSystem;

// IRB 4600-60/2.05. ROS X,Y,Z map to Unity X,Z,Y. Lengths in m, angles in radians.
public sealed class Irb4600 : MonoBehaviour
{
    public Transform[] axes;
    public Transform tcp;
    static readonly Vector3[] Rotation = { Vector3.down, Vector3.back, Vector3.back,
        Vector3.left, Vector3.back, Vector3.left };
    static readonly float[] Min = { -3.141f, -1.570f, -3.141f, -6.981f, -2.181f, -6.981f };
    static readonly float[] Max = { 3.141f, 2.617f, 1.308f, 6.981f, 2.094f, 6.981f };
    static readonly float[] Speed = { 3.054f, 3.054f, 3.054f, 4.363f, 4.363f, 6.283f };
    readonly float[] angles = new float[6];
    readonly float[] target = new float[6];
    public bool Manual { get; private set; }
    public bool Unreachable { get; private set; }
    public int Selected { get; private set; }
    public float Degrees(int i) => angles[i] * Mathf.Rad2Deg;

    void Set(int i, float angle)
    {
        angles[i] = Mathf.Clamp(angle, Min[i], Max[i]);
        axes[i].localRotation = Quaternion.AngleAxis(angles[i] * Mathf.Rad2Deg, Rotation[i]);
    }

    public void Jog(int i, float degrees)
    {
        if (Manual) Set(i, angles[i] + degrees * Mathf.Deg2Rad);
    }

    public void ToggleManual() => Manual = !Manual;

    public void ReadKeys(Keyboard keys, float dt)
    {
        if (keys == null) return;
        if (keys.mKey.wasPressedThisFrame) ToggleManual();
        if (!Manual) return;
        for (int i = 0; i < 6; i++)
            if (keys[Key.Digit1 + i].wasPressedThisFrame) Selected = i;
        int direction = (keys.rightArrowKey.isPressed ? 1 : 0) - (keys.leftArrowKey.isPressed ? 1 : 0);
        Jog(Selected, direction * dt * 32);
    }

    // Elbow-up branch with a vertical tool. J4 stays neutral, J6 cancels base yaw.
    public bool Drive(Vector3 point, float dt)
    {
        if (Manual) return false;
        Vector3 v = transform.InverseTransformPoint(point);
        const float upper = .9f, fore = .96f, offset = .175f;
        float lower = Mathf.Sqrt(fore * fore + offset * offset);
        float x = new Vector2(v.x, v.z).magnitude - .175f;
        float y = v.y + .135f + .28f - .495f;
        float cosine = (x * x + y * y - upper * upper - lower * lower) / (2 * upper * lower);
        Unreachable = true;
        if (!float.IsFinite(cosine) || Mathf.Abs(cosine) > 1) return false;
        float bend = Mathf.Acos(cosine);
        float elevation = Mathf.Atan2(y, x) +
            Mathf.Atan2(lower * Mathf.Sin(bend), upper + lower * cosine);
        target[0] = Mathf.Atan2(v.z, v.x);
        target[1] = Mathf.PI / 2 - elevation;
        target[2] = bend - Mathf.PI / 2 + Mathf.Atan2(offset, fore);
        target[3] = 0;
        target[4] = Mathf.PI / 2 - target[1] - target[2];
        target[5] = target[0];
        for (int i = 0; i < 6; i++)
            if (!float.IsFinite(target[i]) || target[i] < Min[i] || target[i] > Max[i]) return false;
        Unreachable = false;
        bool reached = true;
        for (int i = 0; i < 6; i++)
        {
            Set(i, Mathf.MoveTowards(angles[i], target[i], Speed[i] * dt));
            reached &= Mathf.Abs(angles[i] - target[i]) < .0001f;
        }
        return reached && Vector3.Distance(tcp.position, point) < .001f;
    }

    GUIStyle label;
    static void Block(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    public void DrawPanel(string id, string phase, string sensors, bool waiting, string connection)
    {
        if (Event.current.type != EventType.Repaint) return;
        label ??= new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleLeft };
        float scale = Mathf.Min(1.4f, Screen.width / 760f);
        var original = GUI.matrix;
        var accent = new Color(.23f, .91f, .91f);
        var background = new Color(.035f, .075f, .12f, .95f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 736 * scale) / 2,
            12 * scale, 0), Quaternion.identity, Vector3.one * scale);
        Block(new Rect(0, 0, 736, 38), background);
        var state = waiting ? new Color(1, .68f, .18f) : accent;
        Block(new Rect(0, 0, 4, 38), state);
        GUI.color = state;
        GUI.Label(new Rect(16, 7, 216, 24), phase, label);
        GUI.color = Color.white;
        GUI.Label(new Rect(233, 7, 502, 24), sensors, label);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 736 * scale) / 2,
            Screen.height - 92 * scale, 0), Quaternion.identity, Vector3.one * scale);
        Block(new Rect(0, 0, 736, 80), background);
        Block(new Rect(0, 0, 4, 80), accent);
        GUI.Label(new Rect(16, 6, 165, 22), id + "    IRB 4600-60", label);
        GUI.color = accent;
        GUI.Label(new Rect(16, 26, 142, 22), Unreachable ? "OUT OF RANGE" : Manual ? "MANUAL" : "AUTO", label);
        for (int i = 0; i < 6; i++)
        {
            float x = 164 + i * 95;
            bool selected = Manual && i == Selected;
            GUI.color = selected ? accent : Color.white;
            GUI.Label(new Rect(x, 7, 92, 22), $"J{i+1}   {Degrees(i):F1}°", label);
            Block(new Rect(x, 34, 78, 4), new Color(.22f, .30f, .38f));
            Block(new Rect(x + Mathf.InverseLerp(Min[i], Max[i], angles[i]) * 74, 31, 4, 10),
                selected ? accent : new Color(1, .55f, .12f));
        }
        GUI.Label(new Rect(16, 51, 710, 22),
            "Tab  Robot    M  Mode    1-6  Axis    L/R  Jog    B  Supply    Space  Pause    R  Reset    F8  " + connection, label);
        GUI.matrix = original;
    }
}
