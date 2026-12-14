using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

/// <summary>Static, metre-scale set for the seated speaking session.</summary>
public sealed class SpeakRoomEnvironment : MonoBehaviour
{
    const float PrintY = 2.09f;
    const float Shelf = .718f, LampX = .77f;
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
        Backdrop();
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

    void Box(float x, float y, float z, float w, float h, float d, int hex, float shade = .92f,
        bool front = true, bool top = true)
    {
        Vector3 p = new(x, y, z);
        Vector3 r = X * (w / 2), u = Y * (h / 2), f = Z * (d / 2);
        if (front) Quad(p-r-u-f, p-r+u-f, p+r+u-f, p+r-u-f, hex, shade);
        Quad(p+r-u+f, p+r+u+f, p-r+u+f, p-r-u+f, hex, shade);
        Quad(p+r-u-f, p+r+u-f, p+r+u+f, p+r-u+f, hex, shade);
        Quad(p-r-u+f, p-r+u+f, p-r+u-f, p-r-u-f, hex, shade);
        if (top) Quad(p-r+u-f, p-r+u+f, p+r+u+f, p+r+u-f, hex);
        Quad(p+r-u-f, p+r-u+f, p-r-u+f, p-r-u-f, hex);
    }

    // Shared rings smooth the normals along curved profiles. Leave separate rings at hard edges.
    void Turn(Vector3 origin, int hex, int sides, params (float y, float radius, float light)[] profile)
    {
        for (int row = 0; row < profile.Length; row++)
        {
            var ring = profile[row];
            var tint = Tint(hex, ring.light);
            int start = points.Count;
            for (int i = 0; i < sides; i++)
            {
                float angle = 2 * PI * i / sides;
                points.Add(origin + new Vector3(Cos(angle)*ring.radius, ring.y, Sin(angle)*ring.radius));
                uv.Add(tint);
                if (row == 0) continue;
                int a = start+i, b = start+(i+1)%sides;
                Face(a-sides, a, b);
                Face(a-sides, b, b-sides);
            }
        }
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
        Floorboards();
        Box(0, 3.06f, .85f, 5.85f, .12f, 6, 0xFFF9EF);
        Box(0, 1.5f, -2.15f, 5.8f, 3, .1f, 0xE5DFD2, .75f);
        Box(2.95f, 1.5f, .85f, .1f, 3, 5.9f, 0xEEE9DE, .75f);
        Box(-2.95f, 1.5f, -.98f, .1f, 3, 2.24f, 0xEEE9DE);
        Box(0, .065f, -2.08f, 5.8f, .13f, .04f, Walnut);
        Box(2.88f, .065f, .85f, .04f, .13f, 5.9f, Walnut);
        Box(-2.88f, .065f, -.98f, .04f, .13f, 2.24f, Walnut);
        Box(.76f, .065f, 3.78f, 4.28f, .13f, .04f, Walnut);

        // Oak acoustic battens and a narrow shadow reveal.
        Box(2.13f, 1.5f, 3.765f, 1.54f, 3, .07f, Edge);
        for (int i = 0; i < 14; i++)
        {
            float x = 1.417f + .11f*i;
            int timber = i%3 == 0 ? 0xBD885C : Oak;
            Box(x, 1.5f, 3.717f, .08f, 3, .046f, timber, .69f);
            Box(x, 1.5f, 3.688f, .068f, 3, .012f, timber, .72f);
        }
        Box(2.125f,2.981f,3.676f,1.54f,.038f,.072f,Walnut);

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

    void Floorboards()
    {
        int[] tones = { 0xC5AC90, 0xCAB094, 0xC8AD8E, 0xC3A98B };
        // Bake the darker perimeter, console plinth and planter shadow into each board.
        for (int j = 0; j < 34; j++)
        {
            int start = points.Count;
            int timber = tones[(j*11+j/3)%tones.Length];
            for (int i = 0; i <= 44; i++)
            {
                float x = Lerp(-2.9f,2.9f,i/44f);
                for (int side = 0; side < 2; side++)
                {
                    float z = Lerp(-2.1f,3.8f,(j+side)/34f);
                    float wall = Min(2.9f-Abs(x),2.95f-Abs(z-.85f));
                    float planter = (x+1.57f)*(x+1.57f)+(z-2.87f)*(z-2.87f);
                    float cupboard = Max(Abs(x-.55f)-1.55f,3.32f-z);
                    float light = 1.02f - .26f*Exp(-wall*7)-.36f*Exp(-planter*11)
                        -.37f*Exp(-Max(0,cupboard)*6)-.055f*side;
                    points.Add(new(x,0,z));
                    uv.Add(Tint(timber,light));
                }
                int k = start+2*i;
                if (i == 0) continue;
                Face(k-2,k-1,k);
                Face(k,k-1,k+1);
            }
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
        Box(-1.334f,1.67f,3.745f,.055f,2.06f,.12f,Walnut);
        Box(-1.332f,1.67f,3.68f,.045f,2.06f,.016f,Oak);
        Box(-2.14f,.624f,3.73f,1.59f,.017f,.175f,Walnut);
        Box(-2.85f,.624f,1.87f,.19f,.017f,3.52f,Walnut);
        for (int j = 0; j < 3; j++)
        {
            float y = 2.613f - .075f*j;
            Box(-2.14f,y,3.695f,1.47f,.017f,.108f,0xE5C197);
            Box(-2.81f,y,1.905f,.108f,.017f,3.59f,0xE5C197);
        }

        // Parallax layers outside the glazing. A pale horizon, tree line and distant buildings.
        Quad(new(-12,-4,12), new(-12,8,12), new(6,8,12), new(6,-4,12), 0xBFE5FE, 1.26f, .87f);
        Quad(new(-12,-4,-8), new(-12,8,-8), new(-12,8,12), new(-12,-4,12), 0xC6E7FF, 1.26f, .89f);
        Quad(new(-12,-.53f,-8),new(-12,-.53f,12),new(6,-.53f,12),new(6,-.53f,-8),0x93A984,.78f,1.04f);
        for (int i = 0; i < 16; i++)
        {
            float angle = i*.154f+.06f;
            Vector3 peak = new(-10.8f*Sin(angle),2.02f+.55f*Sin(i*1.87f),10.8f*Cos(angle));
            Turn(peak,0xB1CBD1,10,(-2.7f,2.2f,.91f),(-.36f,1.21f,.99f),(0,.03f,1.04f));
        }
        for (int i = 0; i < 9; i++)
        {
            float height = 2.5f + .61f*Sin(i*4.3f);
            Vector3 p = i < 4 ? new(-8.3f+i*1.72f, height/2-1, 9.2f) : new(-9, height/2-1, 7-(i-4)*2);
            Box(p.x, p.y, p.z, 1.65f, height, 1.83f, 0xBCD3DC);
            for (int j = 0; j < 3; j++)
                Box(p.x, height-1.23f-j*.4f, p.z, 1.67f, .18f, 1.85f, 0x94B9C9);
        }
        int[] foliage = { 0x769B87, 0x97B380, 0xB2BD7E, 0x7EA77B };
        for (int i = 0; i < 19; i++)
        {
            float angle = i * .113f + .24f;
            float distance = Range(5.4f,7.1f);
            Vector3 p = new(-distance*Sin(angle), Range(.47f,1.29f), distance*Cos(angle)+.9f);
            Rod(p-2.4f*Y,p,.091f,.05f,0x746F55,6);
            for (int j = -1; j <= 1; j++)
            {
                Vector3 crown = p + new Vector3(.42f*j*Cos(angle),j==0 ? .34f : 0,.42f*j*Sin(angle));
                float h = Range(.46f,.72f);
                Turn(crown,foliage[i%foliage.Length],8,(-h,.06f,.61f),(-.58f*h,.48f,.79f),
                    (.14f*h,.54f,.95f),(.78f*h,.35f,1.03f),(h,.008f,1.09f));
            }
        }
    }

    float Range(float a, float b) => Lerp(a, b, (float)random.NextDouble());

    void Cabinet()
    {
        Box(.55f,.08f,3.465f,3.17f,.16f,.34f,Edge);
        Box(.55f,.418f,3.465f,3.31f,.526f,.446f,0x624537);
        // Leave the textured faces open for the matching panels in Backdrop.
        Box(.55f,.695f,3.46f,3.37f,.046f,.482f,Oak,.78f,top:false);
        Box(.55f,.67f,3.246f,3.33f,.013f,.046f,Walnut);
        for (int i = 0; i < 6; i++)
        {
            float x = -.82f + i*.548f;
            Box(x,.42f,3.23f,.536f,.487f,.038f,0xA66E45,.76f);
            Box(x,.42f,3.204f,.502f,.453f,.016f,0xC38D61,front:false);
            foreach (float dx in new[] { -.046f,.046f })
                Rod(new(x+dx,.59f,3.174f),new(x+dx,.59f,3.198f),.006f,.008f,Walnut,8);
            Rod(new(x-.065f,.59f,3.17f),new(x+.065f,.59f,3.17f),.009f,.009f,Brass);
        }

        // Clothbound volumes with a rounded spine, page block, gilt bands and maker's mark.
        int[] cloth = { Ink,0x5A9186,0xE9CDA5,Clay,0x315C61,0xC48F49 };
        float[] widths = { .061f,.044f,.048f,.058f,.064f,.042f };
        float[] heights = { .288f,.284f,.239f,.263f,.302f,.248f };
        float edge = -.986f;
        for (int i = 0; i < cloth.Length; i++)
        {
            float w = widths[i], h = heights[i], x = edge+w/2, z = 3.349f+Range(-.012f,.015f);
            float y = Shelf+h/2;
            int cover = cloth[i], foil = i == 2 || i == 5 ? Walnut : Brass;
            int start = points.Count;
            Box(x,y,z+.101f,w-.008f,h-.012f,.188f,0xE9D7B7,.82f);
            foreach (int sign in new[] {-1,1})
                Box(x+sign*(w-.006f)/2,y,z+.106f,.004f,h,.192f,cover);
            Slab(new(x,y,z+.005f),w,h,.019f,.008f,cover);
            Box(x,Shelf+.04f,z-.005f,w*.77f,.004f,.002f,foil);
            if (i%2==0) Box(x,Shelf+.05f,z-.005f,w*.77f,.002f,.002f,foil);
            Box(x,Shelf+h-.061f,z-.005f,w*.66f,.009f,.002f,foil);
            Box(x,Shelf+h-.077f,z-.005f,w*.44f,.004f,.002f,foil);
            if (i == 5)
            {
                Vector3 pivot = new(x+w/2,Shelf,z);
                Quaternion lean = Quaternion.AngleAxis(12,Z);
                for (int k = start; k < points.Count; k++)
                    points[k] = pivot+lean*(points[k]-pivot)+.052f*X+.009f*Y;
            }
            edge += w+.002f;
        }

        TableLamp();
        for (int i = 0; i < 3; i++)
        {
            float y = Shelf+.036f*i, x = 1.16f+.013f*Sin(i*4), w = .325f-.024f*i;
            int cover = cloth[4-i];
            Box(x,y+.018f,3.462f,w-.012f,.031f,.215f,0xE6D7BD);
            Box(x,y+.018f,3.35f,w,.035f,.012f,cover);
            Box(x,y+.002f,3.46f,w,.004f,.233f,cover);
            Box(x,y+.034f,3.46f,w,.004f,.233f,cover);
            Box(x-.039f,y+.018f,3.343f,.086f,.005f,.002f,Brass);
        }

        for (int i = 0; i < 2; i++)
        {
            Vector3 p = new(1.57f + .305f*i, Shelf, 3.47f);
            float h = i==0 ? .247f : .412f;
            Turn(p,i==0?Linen:Clay,24,(0,.081f,.65f),(.08f*h,.094f,.77f),(.29f*h,.134f,.91f),
                (.51f*h,.141f,1),(.67f*h,.119f,1),(.82f*h,.061f,.93f),(.88f*h,.05f,.91f),
                (h,.053f,1),(h,.042f,.86f),(.92f*h,.042f,.55f));
            Rod(p+.88f*h*Y,p+.93f*h*Y,.042f,.042f,Edge);
        }

        Box(0, PrintY, 3.746f, 1.88f, .946f, .108f, Edge);
        Box(0, PrintY, 3.69f, 1.826f, .892f, .012f, Linen);
        foreach (int side in new[] {-1,1})
        {
            Box(side*.929f,PrintY,3.68f,.022f,.946f,.026f,Walnut);
            Box(0,PrintY+side*.462f,3.68f,1.836f,.022f,.026f,Walnut);
            Box(0,PrintY+side*.448f,3.682f,1.826f,.005f,.009f,Brass);
        }
    }

    void TableLamp()
    {
        Vector3 p = new(LampX,Shelf,3.452f);
        Turn(p,Ink,32,(0,.092f,.57f),(.014f,.098f,.8f),(.028f,.094f,.95f),(.043f,.052f,1),(.045f,.013f,1));
        Rod(p+.043f*Y,p+.38f*Y,.011f,.009f,Brass);
        Rod(p+.045f*Y,p+.063f*Y,.028f,.022f,Brass);
        Rod(p+.314f*Y,p+.347f*Y,.023f,.023f,Ink);
        // Gently pleated silk with a brighter middle and shadows against both bindings.
        const int ribs = 32;
        int shadeStart = points.Count;
        Turn(p,0xFFDAA4,ribs*2,(.294f,.151f,.97f),(.321f,.145f,1.1f),
            (.372f,.132f,1.18f),(.45f,.114f,1.09f),(.486f,.105f,.96f));
        for (int i = shadeStart; i < points.Count; i+=2)
            uv[i] = new Vector2(uv[i].x*.94f,uv[i].y);
        Turn(p,0xF5C58A,36,(.486f,.105f,1),(.486f,.098f,1.15f),(.294f,.144f,1.15f),(.294f,.151f,1));
        Turn(p,Brass,36,(.292f,.152f,.92f),(.30f,.15f,1));
        Turn(p,Brass,36,(.48f,.107f,.94f),(.489f,.105f,1));
        Rod(p+.472f*Y,p+.475f*Y,.102f,.102f,0xFFE4B4,36);
    }

    // The wall, countertop and cupboard fronts share a mipmapped atlas. Local shadows and
    // the lamp's diffuse pool stay fixed in the room, independent of the viewer's pose.
    void Backdrop()
    {
        void Panel(Vector3 origin, Vector3 right, Vector3 up, float bottom, float top, float left=0, float end=1)
        {
            int k = points.Count;
            Quad(origin,origin+up,origin+up+right,origin+right,-1);
            uv[k] = new(left,bottom/512);
            uv[k+1] = new(left,top/512);
            uv[k+2] = new(end,top/512);
            uv[k+3] = new(end,bottom/512);
        }
        Panel(new(-1.38f,0,3.8f),X*2.76f,Y*3,4,316);
        Panel(new(-1.135f,Shelf,3.219f),X*3.37f,Z*.482f,324,412);
        for (int i=0; i<6; i++)
            Panel(new(-1.071f+i*.548f,.1935f,3.196f),X*.502f,Y*.453f,420,508,i/6f,(i+1)/6f);
        float[] centers = { LampX,1.57f,1.875f };
        Finish("Studio finishes",Surface(512,512,(u,v) =>
        {
            float row = v*512;
            if (row < 320)
            {
                float x = u*2.76f-1.38f, y = (row-4)*3/312;
                float frame = Max(Abs(x-.023f)-.939f,Abs(y-PrintY+.034f)-.471f);
                float shade = .99f-.109f*u-.24f*Exp(-Max(0,frame)*21);
                shade -= .17f*Exp(-(1.38f-Abs(x))*15)+.18f*Exp(-(3-y)*7);
                shade -= .19f*Exp(-Abs(y-.62f)*4);
                float daylight = y+.58f*x;
                shade += .137f*Exp(-Pow((daylight-1.32f)*1.51f,2))*(1-u);
                shade -= .059f*Exp(-Pow((daylight-1.53f)*8,2))*(1-u);
                float pool = (x-LampX)*(x-LampX)+(y-1.08f)*(y-1.08f);
                Color plaster = Color.Lerp(RGB(0xB0C8BD),RGB(0xFFDB9D),.8f*Exp(-pool*8));
                return plaster*(shade+.15f*Exp(-pool*13)+Range(-.009f,.009f));
            }
            if (row < 416)
            {
                float x = u*3.37f-1.135f, z = (row-324)*.482f/88+3.219f;
                float distance = Max(Abs(x+.794f)-.175f,Abs(z-3.46f)-.107f);
                distance = Min(distance,Max(Abs(x-1.166f)-.164f,Abs(z-3.465f)-.114f));
                foreach (float center in centers)
                    distance = Min(distance,Sqrt((x-center)*(x-center)+(z-3.46f)*(z-3.46f))-.092f);
                float grain = Sin(320*z+Sin(8*x+26*z))*.023f;
                float occlusion = .45f*Exp(-Max(0,distance)*19)+.1f*Exp(-(3.72f-z)*9);
                return RGB(Oak)*(1.02f+grain-occlusion+Range(-.018f,.018f));
            }
            float t = (row-420)/88, s = Repeat(u*6,1);
            float wave = u*1080+2*Sin(t*4+u*86)+.6f*Sin(t*7+u*27);
            float figure = Sin(wave)*.024f+Sin(wave*.42f)*.025f+Sin(wave*.19f)*.023f;
            float rim = Min(Min(s,1-s),Min(t,1-t));
            float pull = Max(Abs(s-.52f)-.115f,0);
            float shadow = .24f*Exp(-Max(0,rim)*41)+.19f*Exp(-(1-t)*13)+.11f*(1-t);
            shadow += .23f*Exp(-1100*(pull*pull+(t-.835f)*(t-.835f)));
            return RGB(0xC08B60)*(1+figure-shadow+Range(-.02f,.02f));
        }));
    }

    void Plant(Vector3 p)
    {
        Turn(p,Walnut,36,(0,.158f,.49f),(.026f,.167f,.73f),(.04f,.16f,.81f));
        Turn(p,Linen,36,(.038f,.156f,.57f),(.052f,.172f,.75f),(.116f,.191f,.92f),
            (.36f,.222f,1),(.406f,.228f,.94f),(.423f,.226f,1),(.427f,.211f,1),
            (.419f,.204f,.86f),(.38f,.203f,.61f));
        Turn(p,0xC89867,36,(.351f,.222f,.85f),(.362f,.224f,1));
        Rod(p+.388f*Y,p+.397f*Y,.205f,.205f,0x4D392E,36);
        for (int j = 0; j < 3; j++)
        {
            Vector3 foot = p+.393f*Y+X*((j-1)*.067f);
            Vector3 crown = foot+new Vector3((j-1)*.216f, j==1 ? 1.34f : j==0 ? .98f : .83f, (j-1)*.115f);
            Vector3 bend = Vector3.Lerp(foot,crown,.52f)+new Vector3(-.044f,0,.046f);
            Rod(foot,bend,.02f,.012f,0x695A39,8);
            Rod(bend,crown,.012f,.006f,0x796A46,8);
            for (int i = 0; i < 13; i++)
            {
                float t = .19f + i*.0675f;
                Vector3 branch = t<.52f ? Vector3.Lerp(foot,bend,t/.52f) : Vector3.Lerp(bend,crown,(t-.52f)/.48f);
                Vector3 dir = Quaternion.AngleAxis(i*137.5f+j*67, Y)*X;
                Vector3 stem = branch + dir*Range(.064f,.146f) + Y*Range(.054f,.112f);
                Rod(branch,stem,.005f,.003f,0x557449,5);
                int color = i%3==0 ? 0x81A763 : i%2==1 ? 0x357659 : 0x528956;
                Leaf(stem,dir,color,t);
            }
        }
    }

    void Leaf(Vector3 stem, Vector3 dir, int color, float height)
    {
        // Arch each blade away from its petiole. Separate undersides keep the curved
        // normals and lighter central vein visible from the seated and standing views.
        float length = Range(.22f,.338f), width = length*Range(.29f,.397f);
        float pitch = Range(-.159f,.032f)+height*.09f;
        float twist = Range(-.66f,.66f);
        Vector3 across = Vector3.Cross(dir,Y);
        const int rows = 8, cols = 7;
        for (int side=0; side<2; side++)
        {
            int start = points.Count;
            for (int i=0; i<=rows; i++)
            {
                float t = i/(float)rows;
                float arch = 4*t*(1-t);
                float breadth = width*(.026f+.974f*Pow(arch,.67f))*(1.14f-.31f*t);
                Vector3 vein = stem + dir*(t*length) + Y*(pitch*t+.077f*arch) + across*(twist*t*t*.052f);
                for (int j=0; j<cols; j++)
                {
                    float s = (j-3)/3f;
                    if (j==2 || j==4) s *= .095f;
                    float curl = s*twist*(.47f+.72f*t)+Abs(s)*.35f-s*s*.64f;
                    points.Add(vein + breadth*(across*s+Y*curl));
                    float shade = (.77f+.21f*height+.078f*t)*(side==0?1:.88f);
                    uv.Add(Tint(color,shade*(j==3?1.23f:1-.13f*Abs(s))));
                    if (i==0 || j==0) continue;
                    int k = start+i*cols+j;
                    if (side==0) { Face(k-cols-1,k-cols,k); Face(k-cols-1,k,k-1); }
                    else { Face(k-cols-1,k,k-cols); Face(k-cols-1,k-1,k); }
                }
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
        Slab(new(0,.709f,.98f), 1.578f, .008f, 1.108f, .102f, Walnut);
        Slab(new(0,.73f,.98f), 1.59f, .04f, 1.12f, .104f, Oak, cap: false);

        // Closed journal and pen outside the learner's controls.
        Slab(new(-.58f,.753f,.853f), .182f,.006f,.246f,.013f, Ink);
        Slab(new(-.58f,.765f,.853f), .177f,.018f,.239f,.012f, Linen);
        Slab(new(-.58f,.777f,.853f), .182f,.006f,.246f,.013f, Sea);
        Box(-.515f,.781f,.853f,.01f,.003f,.246f, Ink);
        Box(-.515f,.767f,.729f,.01f,.029f,.003f,Ink);
        Box(-.614f,.764f,.723f,.011f,.001f,.038f,Clay);
        Box(-.651f,.78f,.853f,.002f,.001f,.243f,0x275B5B);
        Box(-.583f,.7805f,.911f,.061f,.001f,.002f,Brass);
        Box(-.583f,.7805f,.903f,.037f,.001f,.002f,Brass);
        Rod(new(-.451f,.756f,.775f),new(-.451f,.756f,.912f),.006f,.006f,Ink);
        Rod(new(-.451f,.756f,.912f),new(-.451f,.756f,.929f),.006f,.001f,Brass);
        Rod(new(-.451f,.756f,.775f),new(-.451f,.756f,.793f),.007f,.007f,Brass);
        Rod(new(-.451f,.763f,.785f),new(-.451f,.763f,.825f),.0015f,.0015f,Brass,6);

        Vector3 mug = new(-.537f,.75f,1.274f);
        Rod(mug, mug+.006f*Y, .079f,.079f, Walnut, 32);
        Rod(mug+.006f*Y, mug+.007f*Y, .065f,.065f, Edge, 32);
        Turn(mug,Linen,36,(.007f,.035f,.51f),(.011f,.039f,.72f),(.023f,.044f,.93f),
            (.104f,.05f,1),(.11f,.05f,1),(.112f,.048f,1.03f),(.11f,.046f,.94f),(.092f,.045f,.61f));
        Turn(mug,Sea,36,(.023f,.0445f,.75f),(.029f,.045f,1));
        Rod(mug+.094f*Y, mug+.096f*Y, .0455f,.0455f, 0x55392A, 36);
        Turn(mug,0xC59662,36,(.0962f,.045f,.75f),(.0964f,.042f,.87f));
        // A continuous bent handle with both ends buried in the ceramic wall.
        Vector3 handle = mug+.064f*Y-.042f*X;
        const int sides = 10;
        for (int i = 0; i <= 16; i++)
        {
            float angle = PI*i/16;
            Vector3 radial = Cos(angle)*Y-Sin(angle)*X;
            int start = points.Count;
            for (int j = 0; j < sides; j++)
            {
                float t = 2*PI*j/sides;
                points.Add(handle+.031f*radial+.007f*(Cos(t)*radial+Sin(t)*Z));
                uv.Add(Tint(Linen,.76f+.24f*Sin(angle)));
                if (i==0) continue;
                int a = start+j, b = start+(j+1)%sides;
                Face(a-sides,a,b);
                Face(a-sides,b,b-sides);
            }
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
