// INSTANT FALLS / UNITY 6
// One menu command builds a complete native Unity waterfall prefab.
// No FBX, Blender, OBJ or runtime C# required; ShaderLab handles flowing water.
// This editor-only script creates persisted Mesh, Material and Prefab assets.

using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class InstantFallsBuilder
{
    const string RootPath = "Assets/InstantFalls";
    const string GenPath = RootPath + "/Generated";
    const string MeshPath = GenPath + "/Meshes";
    const string MatPath = GenPath + "/Materials";
    const string PrefabPath = GenPath + "/InstantFalls_Animated_Waterfall.prefab";

    [MenuItem("Tools/Instant Falls/CREATE WATERFALL IN SCENE", false, 10)]
    static void BuildAndPlace()
    {
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Instant Falls", "Exit Play mode before creating the waterfall.", "OK");
                return;
            }

            var prefab = BuildPrefab();
            if (prefab == null) return;

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null)
            {
                Debug.LogError("Instant Falls: Prefab was created, but could not be placed. Drag it from Assets/InstantFalls/Generated into your scene.");
                return;
            }
            instance.transform.position = Vector3.zero;
            Undo.RegisterCreatedObjectUndo(instance, "Create Instant Falls waterfall");
            Selection.activeGameObject = instance;
            EditorGUIUtility.PingObject(instance);
            EditorSceneManager.MarkSceneDirty(instance.scene);
            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.pivot = new Vector3(0f, 3.0f, 0.5f);
                SceneView.lastActiveSceneView.size = 10.0f;
                SceneView.lastActiveSceneView.Repaint();
            }
            Debug.Log("INSTANT FALLS SUCCESS: Animated waterfall placed at (0,0,0)! Select InstantFalls_Animated_Waterfall in Hierarchy, press F to focus, then move it into position. Press Play to see flow, spray and mist.");
        }
        catch (Exception ex)
        {
            Debug.LogError("Instant Falls build error: " + ex);
            EditorUtility.DisplayDialog("Instant Falls build stopped", "Open Window > General > Console and look for 'Instant Falls build error'. You can send that message for a specific fix.", "OK");
        }
    }

    [MenuItem("Tools/Instant Falls/Create Prefab Only", false, 11)]
    static void BuildOnly()
    {
        GameObject prefab = BuildPrefab();
        if (prefab != null) EditorGUIUtility.PingObject(prefab);
    }

    static GameObject BuildPrefab()
    {
        string flowPath = RootPath + "/Textures/FlowStrands.png";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(flowPath) == null)
        {
            EditorUtility.DisplayDialog("Instant Falls files missing", "Import the entire .unitypackage. Required asset was not found: " + flowPath, "OK");
            return null;
        }
        Shader waterShader = Shader.Find("InstantFalls/FlowingWater");
        if (waterShader == null || !waterShader.isSupported)
        {
            EditorUtility.DisplayDialog("Instant Falls shader missing", "Shader 'InstantFalls/FlowingWater' is missing or unsupported. Check Console for shader errors. The pack supports Built-in and URP, not HDRP.", "OK");
            return null;
        }

        EnsureFolder("Assets", "InstantFalls");
        EnsureFolder(RootPath, "Generated");
        EnsureFolder(GenPath, "Meshes");
        EnsureFolder(GenPath, "Materials");
        SetTextureRepeat(flowPath);

        Material water = WaterMaterial("Water_Core", new Color(.015f,.20f,.30f), new Color(.13f,.71f,.83f), 1.12f, .89f, .59f, 3.1f, 3.6f, .20f);
        Material deep = WaterMaterial("Water_DeepLayer", new Color(.007f,.085f,.17f), new Color(.045f,.45f,.57f), .93f, .87f, .19f, 4.3f, 4.2f, .16f);
        Material veil = WaterMaterial("Water_BrightVeil", new Color(.12f,.45f,.60f), new Color(.68f,.94f,1.0f), 1.38f, .42f, .75f, 4.0f, 5.0f, .83f);
        Material strands = WaterMaterial("Water_FastRibbons", new Color(.18f,.43f,.56f), new Color(.79f,.98f,1.0f), 1.83f, .83f, .91f, 1.1f, 5.3f, .77f);
        Material pool = WaterMaterial("Water_PlungePool", new Color(.01f,.095f,.15f), new Color(.14f,.50f,.55f), .25f, .94f, .15f, 3.4f, 3.2f, .0f);
        Material foam = WaterMaterial("Water_ImpactFoam", new Color(.35f,.72f,.79f), new Color(.84f,.97f,1f), .21f, .64f, 1f, 2.2f, 2.2f, .32f);
        Material rock = RockMaterial();
        Material mist = ParticleMaterial();

        GameObject root = new GameObject("InstantFalls_Animated_Waterfall");
        Transform curtains = Group(root.transform, "01_Animated_Falling_Water");
        Transform impact = Group(root.transform, "02_Plunge_Pool_And_Foam");
        Transform rocks = Group(root.transform, "03_Optional_Cliff_Rocks");
        Transform fx = Group(root.transform, "04_Animated_Mist_And_Spray");

        // A dark depth sheet, main surface, a luminous front veil, and staggered side currents.
        AddMesh(curtains, "Deep_Current", Curtain(4.08f, 6.15f, 0f, -.24f, .71f, .23f), deep);
        AddMesh(curtains, "Main_Cascade", Curtain(4.22f, 6.15f, 0f, -.09f, .82f, .49f), water);
        AddMesh(curtains, "Translucent_Veil", Curtain(4.48f, 6.15f, 0f, .12f, .94f, 1.77f), veil);
        AddMesh(curtains, "Left_Fast_Edge", Curtain(.33f, 6.21f, -2.01f, .32f, .96f, 5.26f), strands);
        AddMesh(curtains, "Right_Fast_Edge", Curtain(.35f, 6.21f, 2.01f, .32f, .96f, 6.28f), strands);

        // Thin falling water ribbons add natural variation and parallax to the curtain.
        for (int i = 0; i < 11; ++i)
        {
            float u = (i + .6f) / 11f;
            float x = Mathf.Lerp(-1.91f, 1.91f, u);
            float w = .08f + .13f * Mathf.Abs(Mathf.Sin(i * 1.39f));
            float z = .26f + .07f * Mathf.Sin(i * 3.1f);
            AddMesh(curtains, "Spray_Ribbon_" + i.ToString("00"), Curtain(w, 6.13f, x, z, .96f, i * 2.37f), strands);
        }

        // Pool is an upward-facing circular mesh with foam rings at the impact point.
        AddMesh(impact, "Deep_Plunge_Pool", Disk(4.15f, 3.15f, -.16f, 0f, 1.15f), pool);
        AddMesh(impact, "Foam_Ring_Inner", Ring(1.05f, 1.55f, -.06f, 1.10f), foam);
        AddMesh(impact, "Foam_Ring_Middle", Ring(1.75f, 2.25f, -.055f, 1.15f), foam);
        AddMesh(impact, "Foam_Ring_Outer", Ring(2.55f, 2.86f, -.045f, 1.20f), veil);
        AddMesh(impact, "Froth_At_Base", Disk(1.54f, .75f, -.02f, 0f, 1.14f), foam);

        // Unlit rocks are independent of imported geometry: all generated by Unity itself.
        Mesh boulderA = CreateMeshAsset("Faceted_Rock_A", RockMesh(11));
        Mesh boulderB = CreateMeshAsset("Faceted_Rock_B", RockMesh(29));
        Mesh boulderC = CreateMeshAsset("Faceted_Rock_C", RockMesh(47));
        for (int row = 0; row < 9; row++)
        {
            float y = .25f + row * .73f;
            float offset = Mathf.Sin(row * 1.73f) * .24f;
            Rock(rocks, "Left_Cliff_" + row, row%2==0 ? boulderA : boulderC, rock,
                new Vector3(-2.62f + offset, y, -.72f + .19f*Mathf.Cos(row)),
                new Vector3(.98f + .16f*(row%3), .68f, .96f), row*51);
            Rock(rocks, "Right_Cliff_" + row, row%2==0 ? boulderB : boulderA, rock,
                new Vector3(2.58f + offset, y, -.76f + .15f*Mathf.Sin(row)),
                new Vector3(1.07f, .76f + .11f*(row%2), .93f), row*67);
        }
        for (int i=0; i<8; i++)
        {
            float x = -2.25f + i*.65f;
            Rock(rocks, "Upper_Rim_" + i, i%2==0 ? boulderB : boulderC, rock,
                new Vector3(x, 6.47f + .06f*Mathf.Sin(i*2f), -.77f),
                new Vector3(.56f,.43f,.86f),i*29);
        }
        for (int i=0; i<13; i++)
        {
            float a = (i/13f)*Mathf.PI*2f;
            float x = Mathf.Cos(a)*4.02f;
            float z = 1.15f+Mathf.Sin(a)*3.08f;
            Rock(rocks, "Pool_Edge_" + i, i%3==0?boulderA:i%3==1?boulderB:boulderC, rock,
                new Vector3(x,-.33f,z),
                new Vector3(.55f+ .1f*(i%3), .42f,.68f),i*17);
        }

        if (mist != null)
        {
            MistEmitter(fx, "Impact_Whitewater_Mist", mist, new Vector3(0f,.08f,1.12f), 1.75f, 35f, .90f);
            MistEmitter(fx, "Rising_Soft_Mist", mist, new Vector3(0f,1.0f,.82f), 1.25f, 14f, 1.38f);
            SprayEmitter(fx, "Fine_Droplet_Spray", mist, new Vector3(0f,.02f,1.17f), 70f);
        }

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        if (saved == null)
        {
            Debug.LogError("Instant Falls: Could not save prefab at " + PrefabPath);
            return null;
        }
        return saved;
    }

    static void EnsureFolder(string parent, string name)
    {
        string folder = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(parent, name);
    }

    static void SetTextureRepeat(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        if (importer.wrapMode == TextureWrapMode.Repeat && importer.mipmapEnabled) return;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();
    }

    static Material GetMaterial(string assetName, Shader shader)
    {
        string path = MatPath + "/" + assetName + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = assetName };
            AssetDatabase.CreateAsset(mat, path);
        }
        else mat.shader = shader;
        return mat;
    }

    static Material WaterMaterial(string name, Color deep, Color light, float speed, float opacity, float foam, float tileX, float tileY, float soft)
    {
        var m = GetMaterial(name, Shader.Find("InstantFalls/FlowingWater"));
        m.SetTexture("_FlowTex", AssetDatabase.LoadAssetAtPath<Texture2D>(RootPath + "/Textures/FlowStrands.png"));
        m.SetColor("_DeepColor", deep);
        m.SetColor("_LightColor", light);
        m.SetColor("_FoamColor", new Color(.90f,.99f,1f,1f));
        m.SetFloat("_Speed", speed);
        m.SetFloat("_Opacity", opacity);
        m.SetFloat("_FoamAmount", foam);
        m.SetFloat("_TilingX", tileX);
        m.SetFloat("_TilingY", tileY);
        m.SetFloat("_WaveStrength", .80f);
        m.SetFloat("_EdgeSoftness", soft);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material RockMaterial()
    {
        Shader shader = GraphicsSettings.currentRenderPipeline != null ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Unlit/Texture");
        Material mat = GetMaterial("M_BlueSlate_Rocks", shader);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(RootPath + "/Textures/WetSlateRock.png");
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(.64f,.72f,.77f,1f));
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(.64f,.72f,.77f,1f));
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness",.29f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material ParticleMaterial()
    {
        Shader shader = Shader.Find("InstantFalls/MistParticle");
        if (shader == null || !shader.isSupported)
        {
            shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) return null;
        }
        Material mat = GetMaterial("M_Fine_Mist",shader);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(RootPath + "/Textures/MistSoft.png");
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_Tint")) mat.SetColor("_Tint", new Color(.87f,.97f,1f,.7f));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Transform Group(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static Mesh CreateMeshAsset(string name, Mesh mesh)
    {
        string path = MeshPath + "/" + name + ".asset";
        Mesh old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (old != null)
        {
            UnityEngine.Object.DestroyImmediate(mesh);
            return old;
        }
        mesh.name = name;
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static void AddMesh(Transform parent, string name, Mesh mesh, Material mat)
    {
        Mesh saved = CreateMeshAsset(name,mesh);
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = saved;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    // X faces left/right; top at y=height, bottom at y=0; falls toward positive Z.
    static Mesh Curtain(float width, float height, float centerX, float zBase, float push, float seed)
    {
        int nx = 32, ny = 56;
        Vector3[] vertices = new Vector3[(nx+1)*(ny+1)];
        Vector2[] uv = new Vector2[vertices.Length];
        int[] triangles = new int[nx*ny*6];
        for (int j=0; j<=ny; j++)
        {
            float v = j/(float)ny;
            float drop = Mathf.Pow(v, 1.35f);
            for (int i=0; i<=nx; i++)
            {
                float u = i/(float)nx;
                float edgeSwell = 1f + .038f*Mathf.Sin(v*11f+seed);
                float x = centerX + (u-.5f)*width*edgeSwell + .045f*Mathf.Sin(v*14.3f+u*6.5f+seed);
                float z = zBase + push*drop + .046f*Mathf.Sin(u*20.4f+v*12.7f+seed)
                    + .021f*Mathf.Sin(u*43f-v*26f+seed*.43f);
                int k = j*(nx+1)+i;
                vertices[k] = new Vector3(x,height-v*height,z);
                uv[k] = new Vector2(u,v);
            }
        }
        int p=0;
        for(int j=0;j<ny;j++)for(int i=0;i<nx;i++)
        {
            int a=j*(nx+1)+i,b=a+1,c=a+nx+1,d=c+1;
            triangles[p++]=a; triangles[p++]=c; triangles[p++]=b;
            triangles[p++]=b; triangles[p++]=c; triangles[p++]=d;
        }
        var mesh=new Mesh(); mesh.indexFormat=IndexFormat.UInt32;
        mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;
        mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }

    static Mesh Disk(float rx, float rz, float y, float centerX, float centerZ)
    {
        const int sides=96, bands=13;
        Vector3[] v=new Vector3[(sides+1)*(bands+1)];
        Vector2[] uv=new Vector2[v.Length];
        int[] tri=new int[sides*bands*6];
        for(int j=0;j<=bands;j++)
        {
            float radius=j/(float)bands;
            for(int i=0;i<=sides;i++)
            {
                float a=i/(float)sides*Mathf.PI*2f;
                float x=centerX+Mathf.Cos(a)*rx*radius;
                float z=centerZ+Mathf.Sin(a)*rz*radius;
                int k=j*(sides+1)+i;
                v[k]=new Vector3(x,y+.024f*Mathf.Sin(radius*24f+a*5f)*radius,z);
                uv[k]=new Vector2(.5f+.5f*Mathf.Cos(a)*radius,.5f+.5f*Mathf.Sin(a)*radius);
            }
        }
        int p=0;
        for(int j=0;j<bands;j++)for(int i=0;i<sides;i++)
        {
            int a=j*(sides+1)+i,b=a+1,c=a+sides+1,d=c+1;
            tri[p++]=a;tri[p++]=b;tri[p++]=c;
            tri[p++]=b;tri[p++]=d;tri[p++]=c;
        }
        Mesh m=new Mesh();m.indexFormat=IndexFormat.UInt32;m.vertices=v;m.uv=uv;m.triangles=tri;
        m.RecalculateNormals();m.RecalculateBounds();return m;
    }

    static Mesh Ring(float inside, float outside, float y, float centerZ)
    {
        const int sides=112;
        Vector3[] v=new Vector3[(sides+1)*2];
        Vector2[] uv=new Vector2[v.Length];
        int[] tri=new int[sides*6];
        for(int i=0;i<=sides;i++)
        {
            float a=i/(float)sides*Mathf.PI*2f;
            float wave=1f+.045f*Mathf.Sin(a*11f+inside*17f);
            for(int k=0;k<2;k++)
            {
                int id=i*2+k;
                float rad=(k==0?inside:outside)*wave;
                v[id]=new Vector3(Mathf.Cos(a)*rad,y+.018f*Mathf.Sin(a*15f),centerZ+Mathf.Sin(a)*rad*.70f);
                uv[id]=new Vector2(i/(float)sides,k);
            }
        }
        int p=0;
        for(int i=0;i<sides;i++)
        {
            int a=i*2,b=a+1,c=a+2,d=a+3;
            tri[p++]=a;tri[p++]=b;tri[p++]=c;
            tri[p++]=c;tri[p++]=b;tri[p++]=d;
        }
        Mesh m=new Mesh();m.vertices=v;m.uv=uv;m.triangles=tri;m.RecalculateNormals();m.RecalculateBounds();return m;
    }

    static Mesh RockMesh(int seed)
    {
        // Flat-shaded irregular icosahedron: each face uses its own vertices.
        float t=(1f+Mathf.Sqrt(5f))*.5f;
        Vector3[] pts={
            new Vector3(-1,t,0),new Vector3(1,t,0),new Vector3(-1,-t,0),new Vector3(1,-t,0),
            new Vector3(0,-1,t),new Vector3(0,1,t),new Vector3(0,-1,-t),new Vector3(0,1,-t),
            new Vector3(t,0,-1),new Vector3(t,0,1),new Vector3(-t,0,-1),new Vector3(-t,0,1)
        };
        int[] f={0,11,5,0,5,1,0,1,7,0,7,10,0,10,11,1,5,9,5,11,4,11,10,2,10,7,6,7,1,8,
                 3,9,4,3,4,2,3,2,6,3,6,8,3,8,9,4,9,5,2,4,11,6,2,10,8,6,7,9,8,1};
        var rng=new System.Random(seed);
        for(int i=0;i<pts.Length;i++)
        {
            float m=.81f+(float)rng.NextDouble()*.30f;
            pts[i]=pts[i].normalized*m;
            pts[i].y*=.80f;
        }
        Vector3[] vertices=new Vector3[f.Length];
        Vector2[] uv=new Vector2[f.Length];
        int[] tri=new int[f.Length];
        for(int i=0;i<f.Length;i++)
        {
            vertices[i]=pts[f[i]];
            uv[i]=new Vector2(.20f+vertices[i].x*.37f,.20f+vertices[i].z*.37f);
            tri[i]=i;
        }
        Mesh m2=new Mesh();m2.vertices=vertices;m2.uv=uv;m2.triangles=tri;
        m2.RecalculateNormals();m2.RecalculateBounds();return m2;
    }

    static void Rock(Transform parent,string name,Mesh mesh,Material mat,Vector3 pos,Vector3 scale,int rotation)
    {
        GameObject go=new GameObject(name);
        go.transform.SetParent(parent,false);go.transform.localPosition=pos;
        go.transform.localRotation=Quaternion.Euler(5f+rotation%29, rotation%360, rotation%49);
        go.transform.localScale=scale;
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        MeshRenderer r=go.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
        r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;
    }

    static ParticleSystem Particle(Transform parent,string name,Vector3 pos,Material mat)
    {
        GameObject go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=pos;
        ParticleSystem ps=go.AddComponent<ParticleSystem>();
        var main=ps.main;main.loop=true;main.playOnAwake=true;main.simulationSpace=ParticleSystemSimulationSpace.Local;
        var render=go.GetComponent<ParticleSystemRenderer>();render.renderMode=ParticleSystemRenderMode.Billboard;
        render.sharedMaterial=mat;render.shadowCastingMode=ShadowCastingMode.Off;
        return ps;
    }

    static void MistEmitter(Transform parent,string name,Material mat,Vector3 pos,float width,float rate,float size)
    {
        var ps=Particle(parent,name,pos,mat);
        var main=ps.main;
        main.startLifetime=new ParticleSystem.MinMaxCurve(1.5f,3.3f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(.03f,.24f);
        main.startSize=new ParticleSystem.MinMaxCurve(size*.60f,size*1.55f);
        main.startColor=new ParticleSystem.MinMaxGradient(new Color(.72f,.93f,1f,.42f),new Color(.92f,1f,1f,.64f));
        main.maxParticles=330;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(width*2f,.12f,1.3f);
        var e=ps.emission;e.rateOverTime=rate;
        var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.Local;
        velocity.y=new ParticleSystem.MinMaxCurve(.13f,.55f);
        velocity.x=new ParticleSystem.MinMaxCurve(-.22f,.22f);
        var color=ps.colorOverLifetime;color.enabled=true;
        Gradient g=new Gradient();
        g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                  new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.65f,.27f),new GradientAlphaKey(0,1)});
        color.color=new ParticleSystem.MinMaxGradient(g);
    }

    static void SprayEmitter(Transform parent,string name,Material mat,Vector3 pos,float rate)
    {
        var ps=Particle(parent,name,pos,mat);
        var main=ps.main;main.startLifetime=new ParticleSystem.MinMaxCurve(.36f,.95f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(.8f,3.5f);
        main.startSize=new ParticleSystem.MinMaxCurve(.055f,.16f);
        main.gravityModifier=.75f;main.maxParticles=260;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=37f;shape.radius=1.4f;
        shape.rotation=new Vector3(-90f,0f,0f);
        var e=ps.emission;e.rateOverTime=rate;
        var color=ps.colorOverLifetime;color.enabled=true;
        Gradient g=new Gradient();
        g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                  new[]{new GradientAlphaKey(.75f,0),new GradientAlphaKey(.6f,.5f),new GradientAlphaKey(0f,1f)});
        color.color=new ParticleSystem.MinMaxGradient(g);
    }
}
