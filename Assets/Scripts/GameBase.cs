using UnityEngine;

public abstract class GameBase : MonoBehaviour
{
    protected Camera View;
    protected readonly Color Ink = new Color(0.035f, 0.055f, 0.095f);
    protected readonly Color Cyan = new Color(0.15f, 0.86f, 0.88f);
    protected readonly Color Gold = new Color(1f, 0.75f, 0.25f);
    protected readonly Color Coral = new Color(0.95f, 0.28f, 0.40f);
    protected GUIStyle Header, Body, Small;
    protected GameObject Shape(PrimitiveType kind, string title, Vector3 position, Vector3 scale, Color tint)
    {
        var obj = GameObject.CreatePrimitive(kind);
        obj.name = title;
        obj.transform.SetParent(transform);
        obj.transform.position = position;
        obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().material.color = tint;
        var collider = obj.GetComponent<Collider>();
        if (collider != null) collider.enabled = false;
        return obj;
    }

    protected void SetupCamera(Vector3 position, Vector3 rotation, float size)
    {
        View = new GameObject("Game Camera").AddComponent<Camera>();
        View.transform.SetParent(transform);
        View.transform.position = position;
        View.transform.eulerAngles = rotation;
        View.orthographic = true;
        View.orthographicSize = size;
        View.clearFlags = CameraClearFlags.SolidColor;
        View.backgroundColor = Ink;
        View.tag = "MainCamera";
        var light = new GameObject("Key Light").AddComponent<Light>();
        light.transform.SetParent(transform);
        light.type = LightType.Directional;
        light.intensity = 1.25f;
        light.transform.eulerAngles = new Vector3(45, -30, 0);
        RenderSettings.ambientLight = Color.white * 0.65f;
    }

    protected Vector2 Movement()
    {
        float horizontal = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0)
                         - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
        float vertical = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0)
                       - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
        return Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1);
    }

    protected void BeginHUD(string title, string subtitle)
    {
        if (Header == null)
        {
            Header = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
            Body = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            Small = new GUIStyle(GUI.skin.label) { fontSize = 14 };
            Header.normal.textColor = Color.white;
            Body.normal.textColor = Color.white;
            Small.normal.textColor = Cyan;
        }
        float scale = Mathf.Min(Screen.width / 1000f, Screen.height / 650f);
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
        GUI.Box(new Rect(15, 15, 440, 110), GUIContent.none);
        GUI.Label(new Rect(30, 22, 420, 42), title, Header);
        GUI.Label(new Rect(30, 66, 420, 50), subtitle, Body);
    }

    protected void EndScreen(string title, string message)
    {
        float scale = Mathf.Min(Screen.width / 1000f, Screen.height / 650f);
        float x = Screen.width / scale / 2 - 200;
        float y = Screen.height / scale / 2 - 110;
        GUI.Box(new Rect(x, y, 400, 220), GUIContent.none);
        GUI.Label(new Rect(x + 20, y + 20, 360, 45), title, Header);
        GUI.Label(new Rect(x + 20, y + 76, 360, 45), message, Body);
        if (GUI.Button(new Rect(x + 20, y + 140, 360, 52), "Play again  [R]"))
            Restart();
    }

    protected void Restart()
    {
        enabled = false;
        gameObject.SetActive(false);
        Destroy(gameObject);
        new GameObject(GetType().Name).AddComponent(GetType());
    }
}
