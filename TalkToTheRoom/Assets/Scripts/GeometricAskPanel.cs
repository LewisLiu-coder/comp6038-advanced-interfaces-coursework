// AI-GENERATED STARTING POINT (Claude, Anthropic) - keep this label for the COMP6038 AI-use disclosure.
// Reviewed and modified by: [Luke Byca], [23/11/26]
//
// On-screen box (right side of the Game view in Play mode) where you type a question and get an answer from
// the GEOMETRIC approach. It does not edit Tim's GeometricRecognizer: it builds one combined mesh per scene
// object, runs Tim's AnalyzeGeometry() on it to get the object type, and then answers from the positions of
// the objects relative to the 'User' object using simple rules. No internet and no API quota needed.
//
// Assumptions (state these in the report):
//  - every furniture / shape is a top-level object in the scene (walls, floor, User, Expiriment are ignored)
//  - object colours are read from the material (the geometry alone cannot tell colour); untick
//    'Use Material Colours' to switch this off
//  - the doorway is the gap between the objects called FrontWallLeft and FrontWallRight
//  - only objects in front of the user are used for front-view questions, as the front camera does

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;
using RT = GeometricRecognizer.RecognizedType;

public class GeometricAskPanel : MonoBehaviour
{
    [Header("Leave empty to auto-find the object called 'User'")]
    public Transform user;

    [Header("Settings")]
    public bool useMaterialColours = true;
    [Tooltip("An object must be at least this many metres to the left/right to count as left/right of another.")]
    public float sideMargin = 0.5f;
    [Tooltip("How many metres in front of the doorway an object can be and still count as blocking it.")]
    public float doorwayZoneDepth = 0.8f;
    public bool alignRight = true;
    public string[] ignoreNameContains =
        { "wall", "floor", "ground", "ceiling", "user", "expir", "experiment", "light", "camera" };

    // ---------- on-screen state ----------
    string question = "";
    string answer = "Type a question and press Enter or click Ask.";
    string info = "";
    string objectList = "";
    bool showObjects;

    GUIStyle wrapStyle, infoStyle, fieldStyle, buttonStyle;

    // ---------- data ----------
    class Item
    {
        public string name = "";
        public RT type;
        public string colour = "";
        public Bounds bounds;
        public Vector3 dims;             // width, height, length from the recogniser
        public float fwd, right, dist;   // position relative to the user, in metres

        public string TypeName()
        {
            switch (type)
            {
                case RT.Box:
                {
                    float mn = Mathf.Min(dims.x, Mathf.Min(dims.y, dims.z));
                    float mx = Mathf.Max(dims.x, Mathf.Max(dims.y, dims.z));
                    return mx / Mathf.Max(mn, 0.0001f) < 1.15f ? "cube" : "box";
                }
                case RT.Sphere: return "sphere";
                case RT.Cylinder: return "cylinder";
                case RT.PlaneOrRug: return "rug";
                case RT.Chair: return "chair";
                case RT.Table: return "table";
                case RT.CoffeeTable: return "coffee table";
                case RT.Sofa: return "sofa";
                case RT.Bed: return "bed";
                case RT.CabinetOrShelf: return "cabinet or shelf";
                default: return "unidentified object";
            }
        }

        public string Label() { return (colour != "" ? colour + " " : "") + TypeName(); }
        public string The() { return "the " + Label(); }
        public string A()
        {
            string l = Label();
            return ("aeiou".IndexOf(l[0]) >= 0 ? "an " : "a ") + l;
        }
        public string Side() { return right >= 0f ? "right" : "left"; }
    }

    class Desc
    {
        public string colour = "";
        public RT[] types;
        public bool anything;
        public bool unknown;
        public string text = "";
    }

    static readonly string[] Colours =
        { "red", "green", "blue", "yellow", "pink", "orange", "purple", "white", "black", "grey", "gray", "brown", "cyan" };

    static readonly HashSet<string> Generic = new HashSet<string>
    {
        "object", "objects", "thing", "things", "item", "items", "furniture", "piece of furniture",
        "pieces of furniture", "anything", "something", "everything"
    };

    static readonly Dictionary<string, RT[]> Nouns = new Dictionary<string, RT[]>
    {
        { "coffee table", new[] { RT.CoffeeTable } },
        { "cube", new[] { RT.Box } }, { "box", new[] { RT.Box } }, { "block", new[] { RT.Box } },
        { "sphere", new[] { RT.Sphere } }, { "ball", new[] { RT.Sphere } },
        { "cylinder", new[] { RT.Cylinder } },
        { "chair", new[] { RT.Chair } }, { "armchair", new[] { RT.Chair } }, { "seat", new[] { RT.Chair } },
        { "table", new[] { RT.Table, RT.CoffeeTable } }, { "desk", new[] { RT.Table } },
        { "sofa", new[] { RT.Sofa } }, { "couch", new[] { RT.Sofa } },
        { "bed", new[] { RT.Bed } },
        { "closet", new[] { RT.CabinetOrShelf } }, { "wardrobe", new[] { RT.CabinetOrShelf } },
        { "shelf", new[] { RT.CabinetOrShelf } }, { "shelves", new[] { RT.CabinetOrShelf } },
        { "bookshelf", new[] { RT.CabinetOrShelf } }, { "bookcase", new[] { RT.CabinetOrShelf } },
        { "cabinet", new[] { RT.CabinetOrShelf } }, { "cupboard", new[] { RT.CabinetOrShelf } },
        { "rug", new[] { RT.PlaneOrRug } }, { "carpet", new[] { RT.PlaneOrRug } }, { "mat", new[] { RT.PlaneOrRug } }
    };

    // =====================================================================================
    // User interface
    // =====================================================================================
    void OnGUI()
    {
        if (wrapStyle == null)
        {
            wrapStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 18 };
            infoStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 13 };
            fieldStyle = new GUIStyle(GUI.skin.textField) { fontSize = 18 };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 18 };
        }

        float width = Mathf.Min(560f, Screen.width - 20f);
        float x = alignRight ? Screen.width - width - 10f : 10f;
        GUILayout.BeginArea(new Rect(x, 10, width, Screen.height - 20), GUI.skin.box);

        GUILayout.Label("Ask the room (geometry)", wrapStyle);

        GUI.SetNextControlName("geoQuestion");
        question = GUILayout.TextField(question, fieldStyle, GUILayout.Height(34));
        showObjects = GUILayout.Toggle(showObjects, " Show the objects it recognised");

        bool canAsk = question.Trim().Length > 0;
        Event e = Event.current;
        bool enterPressed = e.type == EventType.KeyDown && e.keyCode == KeyCode.Return &&
                            GUI.GetNameOfFocusedControl() == "geoQuestion";

        GUI.enabled = canAsk;
        bool clicked = GUILayout.Button("Ask", buttonStyle, GUILayout.Height(36));
        GUI.enabled = true;

        if (canAsk && (clicked || enterPressed))
        {
            if (enterPressed) e.Use();
            Run(question.Trim());
        }

        GUILayout.Space(8);
        GUILayout.Label(answer, wrapStyle);
        GUILayout.Label(info, infoStyle);
        GUILayout.Label(showObjects ? objectList : "", infoStyle);

        GUILayout.EndArea();
    }

    void Run(string q)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        if (user == null)
        {
            var u = GameObject.Find("User");
            if (u != null) user = u.transform;
        }
        if (user == null)
        {
            answer = "Error: drag the 'User' object into the User slot of this component.";
            info = "";
            return;
        }

        List<Item> items = Analyse();
        bool confident;
        string a = Answer(q, items, out confident);
        sw.Stop();

        answer = Cap(a) + (confident ? "" : "\n(The geometric method cannot answer this reliably.)");
        info = sw.Elapsed.TotalMilliseconds.ToString("F1") + " ms, " + items.Count + " objects analysed";

        var sb = new StringBuilder();
        foreach (Item it in items.OrderBy(i => i.dist))
        {
            sb.AppendLine(it.name + ": " + it.Label() + " (" +
                          Mathf.Min(it.dims.x, it.dims.z).ToString("F2") + " x " +
                          it.dims.y.ToString("F2") + " x " +
                          Mathf.Max(it.dims.x, it.dims.z).ToString("F2") + " m), " +
                          it.dist.ToString("F1") + " m away");
        }
        objectList = sb.ToString();
    }

    // =====================================================================================
    // Scene analysis (uses Tim's GeometricRecognizer)
    // =====================================================================================
    List<Item> Analyse()
    {
        var items = new List<Item>();
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            string lower = root.name.ToLowerInvariant();
            bool skip = false;
            foreach (string s in ignoreNameContains)
                if (lower.Contains(s)) { skip = true; break; }
            if (skip) continue;

            Item item = AnalyseRoot(root);
            if (item != null) items.Add(item);
        }

        Vector3 fwd = user.forward;
        fwd.y = 0f;
        fwd.Normalize();
        Vector3 rightVec = Vector3.Cross(Vector3.up, fwd);

        foreach (Item it in items)
        {
            Vector3 d = it.bounds.center - user.position;
            d.y = 0f;
            it.fwd = Vector3.Dot(d, fwd);
            it.right = Vector3.Dot(d, rightVec);
            it.dist = d.magnitude;
        }
        return items;
    }

    Item AnalyseRoot(GameObject root)
    {
        // Merge every mesh under this object into one world-space mesh, so multi-part furniture works.
        var verts = new List<Vector3>();
        var tris = new List<int>();
        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            var mr = mf.GetComponent<MeshRenderer>();
            if (mr == null || !mr.enabled) continue;

            Vector3[] v = mf.sharedMesh.vertices;
            int[] t = mf.sharedMesh.triangles;
            int offset = verts.Count;
            foreach (Vector3 p in v) verts.Add(mf.transform.TransformPoint(p));
            foreach (int idx in t) tris.Add(idx + offset);
        }
        if (verts.Count == 0 || tris.Count == 0) return null;

        Bounds b = new Bounds(verts[0], Vector3.zero);
        foreach (Vector3 p in verts) b.Encapsulate(p);

        var mesh = new Mesh();
        mesh.indexFormat = verts.Count > 65000
            ? UnityEngine.Rendering.IndexFormat.UInt32
            : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);

        var go = new GameObject("__geometry_temp");
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var rec = go.AddComponent<GeometricRecognizer>();
        RT type = rec.AnalyzeGeometry();
        Vector3 dims = rec.obbDimensions;
        Destroy(go);
        Destroy(mesh);

        return new Item
        {
            name = root.name,
            type = type,
            colour = useMaterialColours ? ColourName(root) : "",
            bounds = b,
            dims = dims
        };
    }

    static string ColourName(GameObject root)
    {
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
        {
            Material m = r.sharedMaterial;
            if (m == null) continue;
            Color c;
            if (m.HasProperty("_BaseColor")) c = m.GetColor("_BaseColor");
            else if (m.HasProperty("_Color")) c = m.GetColor("_Color");
            else continue;
            return NearestColour(c);
        }
        return "";
    }

    static string NearestColour(Color c)
    {
        float h, s, v;
        Color.RGBToHSV(c, out h, out s, out v);
        h *= 360f;
        if (v < 0.2f) return "black";
        if (s < 0.15f) return v > 0.8f ? "white" : "grey";
        if (h < 15f || h >= 345f) return "red";
        if (h < 45f) return v < 0.55f ? "brown" : "orange";
        if (h < 70f) return "yellow";
        if (h < 170f) return "green";
        if (h < 200f) return "cyan";
        if (h < 260f) return "blue";
        if (h < 300f) return "purple";
        return "pink";
    }

    // =====================================================================================
    // Understanding the question (simple rules, no AI)
    // =====================================================================================
    string Answer(string raw, List<Item> items, out bool confident)
    {
        confident = true;
        string q = Regex.Replace(raw.ToLowerInvariant(), @"[?!.,]", " ");
        q = Regex.Replace(q, @"\s+", " ").Trim();

        List<Item> front = items.Where(i => i.fwd > 0f).OrderBy(i => i.dist).ToList();
        Match m;
        string problem;

        // ----- behind me -----
        if (Regex.IsMatch(q, @"\bbehind (me|you)\b"))
            return BehindAnswer(q, items, out confident);

        // ----- doorway -----
        if (q.Contains("doorway"))
        {
            if (Regex.IsMatch(q, @"(closest|nearest) to the doorway"))
            {
                float dx, dz, hw;
                if (!TryGetDoorway(out dx, out dz, out hw))
                {
                    confident = false;
                    return "I don't know where the doorway is.";
                }
                Item best = null;
                float bestD = float.MaxValue;
                foreach (Item i in front)
                {
                    float d = Vector2.Distance(new Vector2(i.bounds.center.x, i.bounds.center.z), new Vector2(dx, dz));
                    if (d < bestD) { bestD = d; best = i; }
                }
                if (best == null) { confident = false; return "I don't see any object in front of you."; }
                return best.The() + " is closest to the doorway.";
            }
            if (Regex.IsMatch(q, @"\b(clear|blocked|blocking|blocks|block|in the way|free|obstructed)\b"))
                return DoorwayAnswer(q, items, out confident);
        }

        // ----- what is to the left / right of X -----
        m = Regex.Match(q, @"^(?:what|which)(?: [a-z]+)*? is (?:to |on )?(?:the )?(left|right) of (?:the )?(.+)$");
        if (m.Success)
        {
            string side = m.Groups[1].Value;
            Item refItem = Resolve(m.Groups[2].Value, items, out problem);
            if (refItem == null) { confident = false; return problem; }

            Item best = null;
            float bestD = float.MaxValue;
            foreach (Item i in front)
            {
                if (i == refItem) continue;
                bool onSide = side == "left" ? i.right < refItem.right - sideMargin
                                             : i.right > refItem.right + sideMargin;
                if (!onSide) continue;
                float d = Flat(i, refItem);
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best == null) return "I don't find anything to the " + side + " of " + refItem.The() + ".";
            return best.The() + " is to the " + side + " of " + refItem.The() + ".";
        }

        // ----- is A to the left or the right of B -----
        m = Regex.Match(q, @"^is (?:the )?(.+?) (?:to the |on the )?left or (?:the )?right of (?:the )?(.+)$");
        if (m.Success)
        {
            Item a = Resolve(m.Groups[1].Value, items, out problem);
            if (a == null) { confident = false; return problem; }
            Item b = Resolve(m.Groups[2].Value, items, out problem);
            if (b == null) { confident = false; return problem; }
            string side = a.right < b.right ? "left" : "right";
            return a.The() + " is to the " + side + " of " + b.The() + ".";
        }

        // ----- which object is between A and B -----
        m = Regex.Match(q, @"^(?:what|which)(?: [a-z]+)*? is between (?:the )?(.+?) and (?:the )?(.+)$");
        if (m.Success)
        {
            Item a = Resolve(m.Groups[1].Value, items, out problem);
            if (a == null) { confident = false; return problem; }
            Item b = Resolve(m.Groups[2].Value, items, out problem);
            if (b == null) { confident = false; return problem; }
            float lo = Mathf.Min(a.right, b.right), hi = Mathf.Max(a.right, b.right);
            Item best = null;
            float bestD = float.MaxValue;
            foreach (Item i in front)
            {
                if (i == a || i == b) continue;
                if (i.right <= lo || i.right >= hi) continue;
                float d = Mathf.Abs(i.right - (lo + hi) * 0.5f);
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best == null) return "I don't find anything between " + a.The() + " and " + b.The() + ".";
            return best.The() + " is between " + a.The() + " and " + b.The() + ".";
        }

        // ----- is A closer to me than B -----
        m = Regex.Match(q, @"^is (?:the )?(.+?) closer to (?:me|you) than (?:the )?(.+)$");
        if (m.Success)
        {
            Item a = Resolve(m.Groups[1].Value, items, out problem);
            if (a == null) { confident = false; return problem; }
            Item b = Resolve(m.Groups[2].Value, items, out problem);
            if (b == null) { confident = false; return problem; }
            return a.dist < b.dist
                ? "Yes, " + a.The() + " is closer to you than " + b.The() + "."
                : "No, " + a.The() + " is not closer to you than " + b.The() + ".";
        }

        // ----- closest to me -----
        if (Regex.IsMatch(q, @"(closest|nearest) to (me|you)\b"))
        {
            if (front.Count == 0) { confident = false; return "I don't see any object in front of you."; }
            Item best = front[0];
            return best.The() + " is closest to you, about " + best.dist.ToString("F1") + " metres away.";
        }

        // ----- closest to some object -----
        m = Regex.Match(q, @"(?:closest|nearest) to (?:the )?(.+)$");
        if (m.Success)
        {
            Item refItem = Resolve(m.Groups[1].Value, items, out problem);
            if (refItem == null) { confident = false; return problem; }
            Item best = null;
            float bestD = float.MaxValue;
            foreach (Item i in front)
            {
                if (i == refItem) continue;
                float d = Flat(i, refItem);
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best == null) return "I don't find any other object.";
            return best.The() + " is closest to " + refItem.The() + ".";
        }

        // ----- what colour is X -----
        m = Regex.Match(q, @"^what colou?r is (?:the )?(.+)$");
        if (m.Success)
        {
            if (!useMaterialColours) { confident = false; return "I can't tell colours from the geometry alone."; }
            Item it = Resolve(m.Groups[1].Value, items, out problem);
            if (it == null) { confident = false; return problem; }
            return it.The() + " is " + (it.colour == "" ? "of a colour I can't tell" : it.colour) + ".";
        }

        // ----- how many -----
        if (q.StartsWith("how many"))
        {
            string noun = q.Substring(8).Trim();
            bool inFront = noun.Contains("in front of");
            noun = Regex.Replace(noun,
                @"\b(are|is|there|in front of me|in front of you|in the room|in this room|here|visible|do you see|can you see|you see|can i see|i see)\b", " ");
            noun = Regex.Replace(noun, @"\s+", " ").Trim();
            Desc d = Parse(noun);
            if (d.unknown) { confident = false; return "I don't have a way to recognise " + d.text + "."; }
            if (d.colour != "" && !useMaterialColours) { confident = false; return "I can't tell colours from the geometry alone."; }
            int n = Filter(d, inFront ? front : items).Count;
            return "I count " + NumberWord(n) + " " + (noun.Length == 0 ? "objects" : noun) +
                   (inFront ? " in front of you." : " in the room.");
        }

        // ----- is there X -----
        m = Regex.Match(q, @"^(?:is|are) there (?:an? |any )?(.+?)(?: in the room| in this room| here)?$");
        if (m.Success)
        {
            Desc d = Parse(m.Groups[1].Value);
            if (d.unknown) { confident = false; return "I don't have a way to recognise a " + d.text + "."; }
            if (d.colour != "" && !useMaterialColours) { confident = false; return "I can't tell colours from the geometry alone."; }
            List<Item> hits = Filter(d, items);
            if (hits.Count > 0) return "Yes, there is " + hits[0].A() + ".";
            return "No, I don't find a " + d.text + ".";
        }

        confident = false;
        return "I can't answer that with the geometric rules. I can answer left/right, between, closest, " +
               "behind, doorway, counting, colour and 'is there' questions.";
    }

    string BehindAnswer(string q, List<Item> items, out bool confident)
    {
        confident = true;
        List<Item> behind = items.Where(i => i.fwd < 0f).OrderBy(i => i.dist).ToList();

        string side = "";
        Match sm = Regex.Match(q, @"on (?:my|the) (left|right)");
        if (sm.Success) side = sm.Groups[1].Value;
        string sideText = side == "" ? "" : " on your " + side;

        List<Item> pool = behind.Where(i => side == "" || i.Side() == side).ToList();

        // is there X behind me [on my left]
        Match m = Regex.Match(q, @"^(?:is|are) there (?:an? |any )?(.+?) behind (?:me|you)");
        if (m.Success)
        {
            string what = m.Groups[1].Value;
            if (what != "anything" && what != "something")
            {
                Desc d = Parse(what);
                if (d.unknown) { confident = false; return "I don't have a way to recognise a " + d.text + "."; }
                if (d.colour != "" && !useMaterialColours) { confident = false; return "I can't tell colours from the geometry alone."; }
                List<Item> hits = Filter(d, pool);
                if (hits.Count > 0) return "Yes, " + hits[0].A() + " is behind you" + sideText + ".";
                return "No, I don't find a " + d.text + " behind you" + sideText + ".";
            }
            if (pool.Count == 0)
            {
                string others = behind.Count > 0 ? " Behind you: " + DescribeWithSide(behind) + "." : "";
                return "No, nothing behind you" + sideText + "." + others;
            }
            return "Yes. Behind you" + sideText + ": " + DescribeWithSide(pool) + ".";
        }

        // what colour is the object behind me
        if (q.StartsWith("what colo"))
        {
            if (!useMaterialColours) { confident = false; return "I can't tell colours from the geometry alone."; }
            if (pool.Count == 0) return "There is nothing behind you" + sideText + ".";
            return Join(pool.Select(i => "the " + i.TypeName() + " is " + (i.colour == "" ? "of a colour I can't tell" : i.colour))) + ".";
        }

        // what is behind me
        if (pool.Count == 0) return "There is nothing behind you" + sideText + ".";
        return "Behind you" + sideText + ": " + DescribeWithSide(pool) + ".";
    }

    string DoorwayAnswer(string q, List<Item> items, out bool confident)
    {
        confident = true;
        float dx, dz, hw;
        if (!TryGetDoorway(out dx, out dz, out hw))
        {
            confident = false;
            return "I don't know where the doorway is.";
        }

        List<Item> blockers = items.Where(i =>
                i.type != RT.PlaneOrRug &&
                i.bounds.max.x > dx - hw && i.bounds.min.x < dx + hw &&
                i.bounds.max.z > dz - doorwayZoneDepth && i.bounds.min.z < dz + 0.3f)
            .OrderBy(i => i.dist).ToList();

        bool asksWhat = q.StartsWith("what") || q.StartsWith("which");
        if (asksWhat)
        {
            if (blockers.Count == 0) return "Nothing is blocking the doorway.";
            return Join(blockers.Select(b => b.The())) + (blockers.Count == 1 ? " is" : " are") + " blocking the doorway.";
        }
        if (blockers.Count == 0) return "Yes, the doorway looks clear.";
        return "No, the doorway is blocked by " + Join(blockers.Select(b => b.The())) + ".";
    }

    // The doorway is the gap between the objects named FrontWallLeft and FrontWallRight (along the X axis).
    bool TryGetDoorway(out float doorX, out float doorZ, out float half)
    {
        doorX = 0f; doorZ = 0f; half = 0f;
        GameObject l = GameObject.Find("FrontWallLeft");
        GameObject r = GameObject.Find("FrontWallRight");
        if (l == null || r == null) return false;
        Renderer lr = l.GetComponent<Renderer>();
        Renderer rr = r.GetComponent<Renderer>();
        if (lr == null || rr == null) return false;
        Bounds lb = lr.bounds, rb = rr.bounds;
        half = (rb.min.x - lb.max.x) * 0.5f;
        doorX = (lb.max.x + rb.min.x) * 0.5f;
        doorZ = (lb.center.z + rb.center.z) * 0.5f;
        return half > 0.05f;
    }

    // =====================================================================================
    // Helpers
    // =====================================================================================
    Desc Parse(string phrase)
    {
        var d = new Desc();
        string p = Regex.Replace(phrase, @"\b(the|a|an|any|some)\b", " ");
        p = Regex.Replace(p, @"\s+", " ").Trim();
        d.text = p;

        foreach (string c in Colours)
        {
            if (Regex.IsMatch(p, @"\b" + c + @"\b"))
            {
                d.colour = c == "gray" ? "grey" : c;
                p = Regex.Replace(p, @"\b" + c + @"\b", " ");
            }
        }
        p = Regex.Replace(p, @"\s+", " ").Trim();

        if (p.Length == 0 || Generic.Contains(p)) { d.anything = true; return d; }

        string key = null;
        if (Nouns.ContainsKey(p)) key = p;
        else if (p.EndsWith("es") && Nouns.ContainsKey(p.Substring(0, p.Length - 2))) key = p.Substring(0, p.Length - 2);
        else if (p.EndsWith("s") && Nouns.ContainsKey(p.Substring(0, p.Length - 1))) key = p.Substring(0, p.Length - 1);

        if (key == null) { d.unknown = true; return d; }
        d.types = Nouns[key];
        return d;
    }

    List<Item> Filter(Desc d, List<Item> pool)
    {
        if (d.unknown) return new List<Item>();
        return pool.Where(i =>
                (d.anything || (d.types != null && d.types.Contains(i.type))) &&
                (d.colour == "" || i.colour == d.colour))
            .OrderBy(i => i.dist).ToList();
    }

    // Finds one object from a phrase like "green cylinder".
    Item Resolve(string phrase, List<Item> pool, out string problem)
    {
        problem = null;
        Desc d = Parse(phrase);
        if (d.unknown) { problem = "I don't have a way to recognise a " + d.text + "."; return null; }
        if (d.colour != "" && !useMaterialColours) { problem = "I can't tell colours from the geometry alone."; return null; }
        List<Item> hits = Filter(d, pool);
        if (hits.Count == 0) { problem = "I can't find a " + d.text + " in the scene."; return null; }
        return hits[0];
    }

    static float Flat(Item a, Item b)
    {
        return Vector2.Distance(new Vector2(a.bounds.center.x, a.bounds.center.z),
                                new Vector2(b.bounds.center.x, b.bounds.center.z));
    }

    static string DescribeWithSide(List<Item> list)
    {
        return Join(list.Select(i => i.A() + " on your " + i.Side()));
    }

    static string Join(IEnumerable<string> parts)
    {
        List<string> l = parts.ToList();
        if (l.Count == 0) return "";
        if (l.Count == 1) return l[0];
        return string.Join(", ", l.Take(l.Count - 1).ToArray()) + " and " + l[l.Count - 1];
    }

    static string NumberWord(int n)
    {
        string[] w = { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten" };
        return n >= 0 && n < w.Length ? w[n] : n.ToString();
    }

    static string Cap(string s)
    {
        return string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
