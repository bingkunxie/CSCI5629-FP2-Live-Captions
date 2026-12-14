using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

/// <summary>Static, metre-scale set for the seated speaking session.</summary>
public sealed class SpeakRoomEnvironment : MonoBehaviour
{
    const float PrintY = 2.09f;
    const int Oak = 0xCB9868, Walnut = 0x855439, Edge = 0x523B32, Ink = 0x263D42;
    const int Linen = 0xFFF6E4, Brass = 0xD7AA69, Sea = 0x337776, Clay = 0xC76C4B;
    static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;

    readonly List<Object> owned = new();
    readonly List<Vector3> points = new();
    readonly List<Vector2> uv = new();
    readonly List<int> triangles = new();
    readonly Dictionary<int, int> swatches = new();
    readonly System.Random random = new(5629);
    Texture2D palette;
    bool built;

    public Material DeskSurface {get;private set;}
    Shader oak;
    public void Build(Shader oakShader=null)
    {
        if (built) return;
        built = true;
        oak=oakShader;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.82f,.86f,.9f);
        RenderSettings.ambientEquatorColor = new Color(.72f,.73f,.75f);
        RenderSettings.ambientGroundColor = new Color(.63f,.555f,.485f);
        var daylight = Child("Window light").AddComponent<Light>();
        daylight.type = LightType.Directional;
        daylight.color = new Color(1, .96f, .91f);
        daylight.intensity = 1.05f;
        daylight.shadows = LightShadows.None;
        daylight.transform.localRotation = Quaternion.LookRotation(new Vector3(.79f, -.91f, .82f));

        palette = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Shell();
        Window();
        Cabinet();
        Plant(new Vector3(-1.57f, 0, 2.87f));
        Chair(0, -1);
        Chair(1.95f, 1);
        Desk();
        palette.Apply(false, true);
        Finish("Interior", palette);
        FloorCover();
        Worktop();
        Print();
    }

    GameObject Child(string label)
    {
        var go = new GameObject(label);
        go.transform.SetParent(transform, false);
        return go;
    }

    void OnDestroy()
    {
        foreach (var item in owned)
        {
            if (Application.isPlaying) Destroy(item);
            else DestroyImmediate(item);
        }
    }

    // One opaque mesh per texture. No primitive colliders, per-prop materials or per-frame work.
    void Finish(string label, Texture2D texture)
    {
        var mesh = new Mesh { name = label };
        mesh.SetVertices(points);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.UploadMeshData(true);
        bool top=label=="White oak" && oak && oak.isSupported;
        var material = new Material(top?oak:Shader.Find("Universal Render Pipeline/Lit")) { name = label };
        if(top)DeskSurface=material;
        material.SetTexture("_BaseMap", texture);
        if(!top)material.SetFloat("_Smoothness", .12f);
        var go = Child(label);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        owned.Add(texture);
        owned.Add(mesh);
        owned.Add(material);
        points.Clear();
        triangles.Clear();
        uv.Clear();
    }

    static Color RGB(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

    // Each row is a brightness ramp. Interpolating across it gives the walls and furniture
    // soft contact shading without shadow maps, transparent overlays or a custom shader.
    Vector2 Tint(int hex, float shade)
    {
        if (!swatches.TryGetValue(hex, out int row))
        {
            row = swatches.Count;
            swatches.Add(hex, row);
            Color baseColor = RGB(hex);
            for (int i = 0; i < palette.width; i++)
                palette.SetPixel(i, row, baseColor * (i / 100f));
        }
        return new Vector2((shade * 100 + .5f) / 128, (row + .5f) / 128);
    }

    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int hex, float lower = 1, float upper = 1)
    {
        int start = points.Count;
        points.Add(a); points.Add(b); points.Add(c); points.Add(d);
        if (hex < 0)
        {
            uv.Add(Vector2.zero); uv.Add(Vector2.up); uv.Add(Vector2.one); uv.Add(Vector2.right);
        }
        else
        {
            Vector2 bottom = Tint(hex, lower), top = Tint(hex, upper);
            uv.Add(bottom); uv.Add(top); uv.Add(top); uv.Add(bottom);
        }
        Face(start, start + 1, start + 2);
        Face(start, start + 2, start + 3);
    }

    void Face(int a, int b, int c)
    {
        triangles.Add(a); triangles.Add(b); triangles.Add(c);
    }

    void Box(float x, float y, float z, float w, float h, float d, int hex, float shade = .92f)
    {
        Vector3 p = new(x, y, z);
        Vector3 r = X * (w / 2), u = Y * (h / 2), f = Z * (d / 2);
        Quad(p-r-u-f, p-r+u-f, p+r+u-f, p+r-u-f, hex, shade);
        Quad(p+r-u+f, p+r+u+f, p-r+u+f, p-r-u+f, hex, shade);
        Quad(p+r-u-f, p+r+u-f, p+r+u+f, p+r-u+f, hex, shade);
        Quad(p-r-u+f, p-r+u+f, p-r+u-f, p-r-u-f, hex, shade);
        Quad(p-r+u-f, p-r+u+f, p+r+u+f, p+r+u-f, hex);
        Quad(p+r-u-f, p+r-u+f, p-r-u+f, p-r-u-f, hex);
    }

    void Rod(Vector3 a, Vector3 b, float bottom, float top, int hex, int sides = 12)
    {
        Quaternion q = Quaternion.FromToRotation(Y, b - a);
        Vector3 prev = q * X;
        for (int i = 1; i <= sides; i++)
        {
            float angle = 2 * PI * i / sides;
            Vector3 next = q * new Vector3(Cos(angle), 0, Sin(angle));
            EdgeStrip(a, b, prev * bottom, next * bottom, prev * top, next * top, hex);
            prev = next;
        }
    }

    void EdgeStrip(Vector3 a, Vector3 b, Vector3 l, Vector3 r, Vector3 tl, Vector3 tr, int hex, bool cap = true)
    {
        Quad(a+l, b+tl, b+tr, a+r, hex, .78f);
        int i = points.Count;
        points.Add(a); points.Add(a+l); points.Add(a+r);
        Vector2 tint = Tint(hex, 1);
        uv.Add(tint); uv.Add(tint); uv.Add(tint);
        Face(i, i+1, i+2);
        if (!cap) return;
        points.Add(b); points.Add(b+tr); points.Add(b+tl);
        uv.Add(tint); uv.Add(tint); uv.Add(tint);
        Face(i+3, i+4, i+5);
    }

    static IEnumerable<Vector3> Outline(float w, float d, float radius)
    {
        for (int corner = 0; corner < 4; corner++)
        {
            float x = (w/2-radius) * (corner == 0 || corner == 3 ? 1 : -1);
            float z = (d/2-radius) * (corner < 2 ? 1 : -1);
            for (int i = 0; i <= 5; i++)
            {
                float angle = (corner + i / 5f) * PI / 2;
                yield return new Vector3(x + Cos(angle)*radius, 0, z + Sin(angle)*radius);
            }
        }
    }

    // Rounded rectangular profiles in local XZ. Rotation lets the same profile form a chair back.
    void Slab(Vector3 center, float w, float h, float d, float radius, int hex, float tilt = 0, bool cap = true)
    {
        Quaternion q = Quaternion.AngleAxis(tilt, X);
        Vector3 half = q * (Y * h * .5f);
        Vector3 prev = q * new Vector3(w/2, 0, -d/2+radius);
        foreach (Vector3 point in Outline(w, d, radius))
        {
            Vector3 next = q * point;
            EdgeStrip(center-half, center+half, prev, next, prev, next, hex, cap);
            prev = next;
        }
    }

    void Shell()
    {
        // The back-left corner opens onto the campus. The remaining walls enclose a 5.8 x 5.9 m room.
        Box(0, -.05f, .85f, 5.8f, .1f, 5.9f, 0xC5AC90);
        Box(0, 3.06f, .85f, 5.85f, .12f, 6, 0xFFF9EF);
        Box(0, 1.5f, -2.15f, 5.8f, 3, .1f, 0xE5DFD2, .75f);
        Box(2.95f, 1.5f, .85f, .1f, 3, 5.9f, 0xEEE9DE, .75f);
        Box(-2.95f, 1.5f, -.98f, .1f, 3, 2.24f, 0xEEE9DE);
        Box(.76f, 1.5f, 3.85f, 4.28f, 3, .1f, 0xB3CBC1, .69f);
        Box(0, .065f, -2.08f, 5.8f, .13f, .04f, Walnut);
        Box(2.88f, .065f, .85f, .04f, .13f, 5.9f, Walnut);
        Box(-2.88f, .065f, -.98f, .04f, .13f, 2.24f, Walnut);
        Box(.76f, .065f, 3.78f, 4.28f, .13f, .04f, Walnut);

        // Oak acoustic battens and a narrow shadow reveal.
        Box(2.13f, 1.5f, 3.765f, 1.54f, 3, .07f, Edge);
        for (int i = 0; i < 14; i++)
            Box(1.417f + .11f*i, 1.5f, 3.71f, .087f, 3, .05f, i%3 == 0 ? 0xBD885C : Oak, .8f);

        // Flush door on the right wall, with a brushed brass lever.
        Box(2.862f, 1.09f, -.77f, .076f, 2.18f, 1.12f, Edge);
        Box(2.82f, 1.06f, -.77f, .036f, 2.12f, 1, 0xB78059, .81f);
        Vector3 handle = new(2.75f, 1, -.375f);
        Rod(handle, handle+.07f*X, .027f, .045f, Brass);
        Rod(handle, handle-.138f*Z, .018f, .018f, Brass);

        for (int i = -1; i <= 1; i++)
        {
            Box(i*1.06f, 1.58f, -2.065f, .81f, 1.26f, .07f, Walnut);
            Box(i*1.06f, 1.58f, -2.023f, .764f, 1.214f, .016f, Linen);
            Vector3 center = new(i*1.06f, 1.73f - .14f*i, -2.016f);
            Rod(center, center+.006f*Z, .277f, .277f, i == 0 ? Clay : Sea, 48);
            Box(i*1.06f, 1.275f, -2.003f, .554f, .31f, .008f, i == 0 ? Sea : Oak);
        }
        foreach (float z in new[] { -.64f, 2.17f })
        {
            Box(0, 2.958f, z, 5.78f, .084f, .134f, 0xDCCDB8);
            Box(0, 2.906f, z, 5.64f, .02f, .085f, Linen);
        }
    }

    void Window()
    {
        Box(-2.14f, .32f, 3.85f, 1.52f, .64f, .1f, Linen);
        Box(-2.14f, 2.85f, 3.85f, 1.52f, .3f, .1f, Linen);
        Box(-2.95f, .32f, 1.97f, .1f, .64f, 3.66f, Linen);
        Box(-2.95f, 2.85f, 1.97f, .1f, .3f, 3.66f, Linen);
        foreach (float y in new[] { .66f, 2.68f })
        {
            Box(-2.14f, y, 3.78f, 1.59f, .066f, .31f, Oak);
            Box(-2.87f, y, 1.87f, .28f, .066f, 3.52f, Oak);
        }
        foreach (float x in new[] { -2.88f, -2.14f, -1.38f })
            Box(x, 1.66f, 3.805f, .058f, 2.02f, .09f, Ink);
        for (int i = 0; i < 4; i++)
            Box(-2.92f, 1.66f, .16f + i*.91f, .09f, 2.02f, .058f, Ink);
        Box(-2.14f, 2.23f, 3.805f, 1.45f, .042f, .08f, Ink);
        Box(-2.92f, 2.23f, 1.97f, .08f, .042f, 3.65f, Ink);

        // Parallax layers outside the glazing. A pale horizon, tree line and distant buildings.
        Quad(new(-12,-4,12), new(-12,8,12), new(6,8,12), new(6,-4,12), 0xBFE5FE, 1.26f, .94f);
        Quad(new(-12,-4,-8), new(-12,8,-8), new(-12,8,12), new(-12,-4,12), 0xC6E7FF, 1.26f, .98f);
        for (int i = 0; i < 9; i++)
        {
            float height = 2.5f + .61f*Sin(i*4.3f);
            Vector3 p = i < 4 ? new(-8.3f+i*1.72f, height/2-1, 9.2f) : new(-9, height/2-1, 7-(i-4)*2);
            Box(p.x, p.y, p.z, 1.65f, height, 1.83f, 0xBCD3DC);
            for (int j = 0; j < 3; j++)
                Box(p.x, height-1.23f-j*.4f, p.z, 1.67f, .18f, 1.85f, 0x94B9C9);
        }
        for (int i = 0; i < 26; i++)
        {
            float angle = i * .068f + .27f;
            Vector3 p = new(-6*Sin(angle), -1, 6*Cos(angle)+.9f);
            float height = 1.68f + Range(0,.84f);
            int color = i%3 == 0 ? 0x88AC89 : 0xA7BB8C;
            Rod(p, p + Y*height, .69f, .23f, color, 7);
            Rod(p+Y*height, p + Y*(height+.22f), .23f, .01f, color, 7);
        }
    }

    float Range(float a, float b) => Lerp(a, b, (float)random.NextDouble());

    void Cabinet()
    {
        Box(.55f, .08f, 3.465f, 3.17f, .16f, .34f, Edge);
        Box(.55f, .418f, 3.465f, 3.31f, .526f, .446f, 0x624537);
        Box(.55f, .697f, 3.46f, 3.37f, .042f, .482f, Oak);
        for (int i = 0; i < 6; i++)
        {
            float x = -.82f + i*.548f;
            Box(x, .42f, 3.23f, .536f, .487f, .038f, 0xB77F53);
            Box(x, .59f, 3.198f, .119f, .019f, .035f, Brass);
        }
        int[] books = { Sea, 0xEEDBB9, Clay, Ink, 0x9EC6B9, 0xE2AC52 };
        foreach (float x in new[] { -.94f, .72f })
        {
            for (int i = 0; i < books.Length; i++)
            {
                float height = Range(.22f, .339f);
                float spine = x + i*.056f;
                Box(spine, .718f+height/2, 3.465f, .054f, height, .223f, books[i]);
                Box(spine, .762f, 3.351f, .045f, .011f, .007f, i%2 == 0 ? Brass : Linen);
            }
        }
        for (int i = 0; i < 2; i++)
        {
            int ceramic = i == 0 ? Linen : Clay;
            Vector3 p = new(1.52f + .295f*i, .718f, 3.47f);
            float h = .22f + .19f*i;
            Rod(p, p+h*.54f*Y, .08f, .137f, ceramic, 24);
            Rod(p+h*.54f*Y, p+h*.83f*Y, .137f, .066f, ceramic, 24);
            Rod(p+h*.83f*Y, p+h*Y, .066f, .06f, ceramic, 24);
            Rod(p+h*Y, p+(h+.002f)*Y, .05f, .05f, Edge);
        }

        Box(0, PrintY, 3.746f, 1.88f, .946f, .108f, Edge);
        Box(0, PrintY, 3.69f, 1.826f, .892f, .012f, Linen);
    }

    void Plant(Vector3 p)
    {
        Rod(p, p+.421f*Y, .169f, .241f, Linen, 32);
        Rod(p+.421f*Y, p+.426f*Y, .22f, .22f, Edge, 32);
        for (int j = 0; j < 3; j++)
        {
            Vector3 foot = p+.424f*Y;
            Vector3 crown = foot+new Vector3((j-1)*.235f, j == 1 ? 1.4f : .89f, (j-1)*.126f);
            Rod(foot, crown, .019f, .009f, 0x695A39, 8);
            for (int i = 0; i < 16; i++)
            {
                float t = .25f + i*.05f;
                Vector3 branch = Vector3.Lerp(foot, crown, t);
                Vector3 dir = Quaternion.AngleAxis(i*137.5f+j*67, Y)*X;
                Vector3 basePoint = branch + dir*Range(.08f,.16f) + Y*.081f;
                Rod(branch, basePoint, .005f, .004f, 0x557449, 5);
                Vector3 middle = basePoint + dir*.13f + Y*.049f;
                Vector3 cross = Vector3.Cross(dir,Y)*Range(.06f,.097f);
                Vector3 tip = basePoint + dir*Range(.22f,.33f) + Y*Range(-.12f,.125f);
                int color = i%3 == 0 ? 0x6D995D : (i%2 == 1 ? 0x306D51 : 0x4D885A);
                Quad(basePoint, middle+cross, tip, middle-.031f*Y, color);
                Quad(basePoint, middle-.031f*Y, tip, middle+cross, color);
                Quad(basePoint, middle-cross, tip, middle-.031f*Y, color);
                Quad(basePoint, middle-.031f*Y, tip, middle-cross, color);
            }
        }
    }

    void Chair(float z, int back)
    {
        for (int i = -1; i <= 1; i+=2)
        {
            for (int j = -1; j <= 1; j+=2)
                Rod(new(.225f*i, .008f, z+.207f*j), new(.182f*i, .42f, z+.156f*j), .016f, .027f, Walnut);
            Rod(new(.188f*i, .39f, z+.168f*back), new(.188f*i, .795f, z+.266f*back), .022f, .023f, Oak);
        }
        Slab(new(0, .411f, z), .534f, .044f, .472f, .085f, Walnut);
        Slab(new(0, .456f, z), .541f, .069f, .483f, .091f, Sea);
        Slab(new(0, .78f, z+.274f*back), .57f, .047f, .461f, .085f, Walnut, -82*back);
        Slab(new(0, .786f, z+.226f*back), .56f, .076f, .45f, .087f, Sea, -82*back);
    }

    void Desk()
    {
        for (int i = -1; i <= 1; i+=2)
        {
            for (int j = -1; j <= 1; j+=2)
            {
                Vector3 foot = new(.694f*i, .008f, .98f+.476f*j);
                Rod(foot, foot+.05f*Y, .032f, .032f, Ink);
                Rod(foot+.05f*Y, new(.644f*i, .696f, .98f+.404f*j), .032f, .049f, Walnut);
            }
        }
        Slab(new(0,.693f,.98f), 1.48f, .041f, 1.013f, .08f, Edge);
        Slab(new(0,.728f,.98f), 1.59f, .044f, 1.12f, .104f, Oak, cap: false);

        // Closed journal and pen outside the learner's controls.
        Slab(new(-.58f,.753f,.853f), .182f,.006f,.246f,.013f, Ink);
        Slab(new(-.58f,.765f,.853f), .177f,.018f,.239f,.012f, Linen);
        Slab(new(-.58f,.777f,.853f), .182f,.006f,.246f,.013f, Sea);
        Box(-.515f,.781f,.853f,.01f,.003f,.246f, Ink);
        Rod(new(-.451f,.756f,.775f),new(-.451f,.756f,.912f),.006f,.006f,Ink);
        Rod(new(-.451f,.756f,.912f),new(-.451f,.756f,.929f),.006f,.001f,Brass);
        Rod(new(-.451f,.756f,.775f),new(-.451f,.756f,.793f),.007f,.007f,Brass);

        Vector3 mug = new(-.537f,.75f,1.274f);
        Rod(mug, mug+.006f*Y, .079f,.079f, Walnut, 32);
        Rod(mug+.006f*Y, mug+.111f*Y, .042f,.05f, Linen, 32);
        Rod(mug+.111f*Y, mug+.112f*Y, .044f,.044f, 0x55392A, 32);
        Vector3 handle = mug+.064f*Y-.043f*X;
        for (int i = 0; i < 12; i++)
        {
            float angle = PI*i/12;
            Vector3 a = handle+.031f*(Cos(angle)*Y-Sin(angle)*X);
            angle += PI/12;
            Vector3 b = handle+.031f*(Cos(angle)*Y-Sin(angle)*X);
            Rod(a,b,.007f,.007f,Linen,8);
        }
    }

    static Texture2D Surface(int w, int h, System.Func<float, float, Color> paint)
    {
        var tex = new Texture2D(w,h,TextureFormat.RGBA32,true)
            { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
        Color32[] pixels = new Color32[w*h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                pixels[x+y*w] = paint((x+.5f)/w, (y+.5f)/h);
        tex.SetPixels32(pixels);
        tex.Apply(true, true);
        return tex;
    }

    void FloorCover()
    {
        Quad(new(-1.35f,.004f,-.78f), new(-1.35f,.004f,2.74f), new(1.35f,.004f,2.74f), new(1.35f,.004f,-.78f), -1);
        Finish("Woven rug", Surface(256, 384, (u,v) =>
        {
            float x = Abs(u-.5f)*2.7f, z = Abs(v-.5f)*3.52f;
            float edge = Min(1.35f-x,1.76f-z);
            Color yarn = RGB(edge < .052f ? 0x426568 : edge < .077f || edge > .105f && edge < .117f ? 0xC9C4A6 : 0x678783);
            float cast = Max(0, x-.64f) + Max(0, z-.49f);
            float leg = (x-.694f)*(x-.694f) + (z-.476f)*(z-.476f);
            float chair = x*x + (z-.975f)*(z-.975f);
            return yarn * Range(.96f,1.04f) * (1-.41f*Exp(-cast*cast*11)-.32f*Exp(-leg*148)-.35f*Exp(-chair*9));
        }));
    }

    void Worktop()
    {
        // Match the oak rim and keep the writing surface flush at exactly 75 cm.
        Vector3 center = new(0,.75f,.98f);
        points.Add(center);
        uv.Add(new(.5f,.5f));
        foreach (Vector3 point in Outline(1.59f, 1.12f, .104f))
        {
            points.Add(center + point);
            uv.Add(new(point.x/1.59f+.5f, point.z/1.12f+.5f));
            int index = points.Count-1;
            if (index > 1) Face(0,index,index-1);
        }
        Face(0,1,points.Count-1);
        Finish("White oak", Surface(512,512,(u,v) =>
        {
            float wave = v+.008f*Sin(u*7+v*19)+.012f*Sin(u*4-v*23);
            float grain = Sin(wave*556+Sin(wave*157)*3+Sin(u*9))*.019f + Sin(wave*177)*.016f;
            float x = (u-.5f)*1.59f, z = .42f+v*1.12f;
            float journal = Max(Abs(x+.566f)-.09f,Abs(z-.863f)-.121f);
            float mug = (x+.521f)*(x+.521f) + (z-1.283f)*(z-1.283f);
            float shade = 1-.24f*Clamp01(1-journal*33)-.28f*Exp(-mug*111);
            // Broad light from the side window and diffused shadows from its mullions.
            float window = z-.32f*x;
            float band = Exp(-Pow((window-.79f)/.067f,2))+Exp(-Pow((window-1.43f)/.075f,2));
            float sun = SmoothStep(0,1,InverseLerp(.32f,.55f,window))*(1-SmoothStep(0,1,InverseLerp(1.25f,1.65f,window)));
            float pen = Max(0,Abs(z-.854f)-.076f);
            shade *= 1-.23f*Exp(-((x+.444f)*(x+.444f)+pen*pen)*5200);
            shade *= 1-.15f*Exp(-Pow((z-1.58f)*6,2)-x*x*9);
            float plank = Abs(Repeat(wave*6+.09f,1)-.5f);
            float wood = 1-.03f*Exp(-plank*plank*8600)+.01f*Sin(5*Floor(wave*6+.09f));
            return RGB(0xD9AA7C)*(1.02f-.105f*u+grain+.109f*sun-.065f*band+Range(-.016f,.016f))*shade*wood;
        }));
    }

    void Print()
    {
        Quad(new(-.823f,PrintY-.362f,3.68f), new(-.823f,PrintY+.362f,3.68f), new(.823f,PrintY+.362f,3.68f), new(.823f,PrintY-.362f,3.68f), -1);
        Finish("Coastal print", Surface(512,256,(u,v) =>
        {
            float dx = (u-.677f)*2.27f, dy = v-.684f;
            Color color = dx*dx+dy*dy < .024f ? RGB(0xF59662) : Color.Lerp(RGB(0xFFD8AB),RGB(0xF8EEDF),v);
            if (v < .53f+.082f*Sin(13*u)+.03f*Sin(28*u)) color = RGB(0xC9BBB0);
            if (v < .425f+.088f*Sin(14*u+3)+.046f*Sin(8*u)) color = RGB(0x8FACA6);
            if (v < .37f) color = RGB(0xB3D1C9);
            if (v < .37f && Abs(dx) < .16f+.04f*Sin(v*230) && Sin(v*153)>.39f) color = RGB(0xFFE0AE);
            if (v < .26f+.17f*Sin(6*u+1.9f)+.032f*Sin(17*u)) color = RGB(0x457C7A);
            if (v < .115f+.121f*Sin(6*u-2.5f)+.038f*Sin(13*u)) color = RGB(0x244F53);
            return color * Range(.986f,1.014f);
        }));
    }
}
