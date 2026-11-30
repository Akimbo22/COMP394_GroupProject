// CASCADE PRO - ONE CLICK CINEMATIC WATERFALL FOR UNITY 6
// Editor-only. All meshes, materials and a prefab are built as Unity-native assets.
// Tested structurally outside Unity; first compile/render validation must be done in Unity Editor.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class CascadeProBuilder
{
    const string Root = "Assets/CascadePro";
    const string Output = Root + "/Generated";
    const string MeshOutput = Output + "/Meshes";
    const string MatOutput = Output + "/Materials";
    const float Height = 8.1f;
    const float Width = 5.4f;

    static bool cinema;
    static string suffix;
    static System.Random rng;
    static Material rockMat, wetRockMat, waterDark, waterBody, waterFroth, waterSheet, foamMat, poolMat, mistMat, dropletsMat;

    [MenuItem("Tools/Cascade Pro/CREATE CINEMATIC WATERFALL", false, 20)]
    static void PlaceCinematic(){ CreateAndPlace(true); }

    [MenuItem("Tools/Cascade Pro/Create LIGHTWEIGHT waterfall", false, 21)]
    static void PlaceLightweight(){ CreateAndPlace(false); }

    [MenuItem("Tools/Cascade Pro/Find Generated Prefabs", false, 22)]
    static void Locate(){ UnityEngine.Object ob=AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(Output); if(ob) EditorGUIUtility.PingObject(ob); else EditorUtility.DisplayDialog("Cascade Pro","Create a waterfall first; generated prefabs appear in Assets/CascadePro/Generated.","OK"); }

    static void CreateAndPlace(bool cinematic)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Cascade Pro","Exit Play mode before building a prefab.","OK");
            return;
        }
        try
        {
            GameObject prefab=Build(cinematic);
            if(prefab==null)return;
            GameObject obj=PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if(obj==null)throw new Exception("Prefab created, but could not be added to scene.");
            obj.transform.position=Vector3.zero;
            Undo.RegisterCreatedObjectUndo(obj,"Place Cascade Pro waterfall");
            Selection.activeGameObject=obj;
            EditorGUIUtility.PingObject(obj);
            EditorSceneManager.MarkSceneDirty(obj.scene);
            if(SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.pivot=new Vector3(0f,4.0f,.9f);
                SceneView.lastActiveSceneView.size=14f;
                SceneView.lastActiveSceneView.Repaint();
            }
            Debug.Log("CASCADE PRO SUCCESS: " + obj.name + " created at the world origin. Press F to focus; view from +Z toward -Z, then press Play for flowing water and spray. Prefab saved in " + Output);
        }
        catch(Exception error)
        {
            Debug.LogError("CASCADE PRO ERROR: " + error);
            EditorUtility.DisplayDialog("Cascade Pro setup error","Check Window > General > Console for CASCADE PRO ERROR. The original Instant Falls package is unaffected.","OK");
        }
    }

    static GameObject Build(bool cinematic)
    {
        cinema=cinematic;
        suffix=cinema ? "Cinematic" : "Lightweight";
        rng=new System.Random(273);
        string required=Root+"/Textures/01_FlowFibres.png";
        if(AssetDatabase.LoadAssetAtPath<Texture2D>(required)==null)
        {
            EditorUtility.DisplayDialog("Cascade Pro files missing","The flow texture is missing. Import the COMPLETE Cascade Pro .unitypackage, with all files selected.\n"+required,"OK");
            return null;
        }
        Shader falls=Shader.Find("CascadePro/CinematicFalls");
        Shader pool=Shader.Find("CascadePro/PlungePool");
        if(falls==null || !falls.isSupported || pool==null || !pool.isSupported)
        {
            EditorUtility.DisplayDialog("Cascade Pro shader error","CinematicFalls or PlungePool shader cannot compile in this project. Cascade Pro supports URP and the Built-in pipeline; HDRP is not supported. Open Console for the first shader error.","OK");
            return null;
        }
        if(GraphicsSettings.currentRenderPipeline != null && !GraphicsSettings.currentRenderPipeline.GetType().Name.Contains("Universal"))
        {
            Debug.LogWarning("Cascade Pro: Your project has a non-URP Scriptable Render Pipeline. Water shaders are optimized for URP/Built-in and may not render correctly.");
        }
        Ensure("Assets","CascadePro");
        Ensure(Root,"Generated");
        Ensure(Output,"Meshes");
        Ensure(Output,"Materials");
        SetupTextureImporters();
        PrepareMaterials();
        GameObject root=new GameObject("CascadePro_"+suffix+"_Waterfall");
        try
        {
            Transform fallsGroup=Group(root.transform,"01_Layered_Falling_Water");
            Transform lipGroup=Group(root.transform,"02_Crest_And_Overflow");
            Transform poolGroup=Group(root.transform,"03_Deep_Pool_And_Whitewater");
            Transform cliffGroup=Group(root.transform,"04_Optional_Wet_Cliffs");
            Transform mistGroup=Group(root.transform,"05_Mist_Spray_Droplets");
            CreateFalls(fallsGroup);
            CreateCrest(lipGroup);
            CreatePool(poolGroup);
            CreateCliff(cliffGroup);
            CreateParticles(mistGroup);
            string path=Output+"/CascadePro_"+suffix+"_Waterfall.prefab";
            GameObject prefab=PrefabUtility.SaveAsPrefabAsset(root,path);
            if(prefab==null) throw new Exception("Prefab could not be saved: " +path);
            AssetDatabase.SaveAssets();
            return prefab;
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static void Ensure(string parent,string folder)
    {
        if(!AssetDatabase.IsValidFolder(parent+"/"+folder)) AssetDatabase.CreateFolder(parent,folder);
    }
    static void SetupTextureImporters()
    {
        string[] names={"01_FlowFibres.png","02_FoamBreakup.png","03_FlowNormal.png","04_PoolSurface.png","05_WetBasaltAlbedo.png","06_WetBasaltNormal.png","07_MistSprite.png","08_DropletSprite.png","09_FoamWisps.png"};
        foreach(string name in names)
        {
            string path=Root+"/Textures/"+name;
            TextureImporter imp=AssetImporter.GetAtPath(path) as TextureImporter;
            if(imp==null)continue;
            bool sprite=name.StartsWith("07") || name.StartsWith("08");
            bool isRockNormal=name.StartsWith("06");
            TextureImporterType type=isRockNormal?TextureImporterType.NormalMap:TextureImporterType.Default;
            TextureWrapMode wrap=sprite?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
            if(imp.textureType != type || imp.wrapMode != wrap || !imp.mipmapEnabled || imp.alphaIsTransparency!=sprite)
            {
                imp.textureType=type;
                imp.wrapMode=wrap;
                imp.mipmapEnabled=true;
                imp.alphaIsTransparency=sprite;
                imp.SaveAndReimport();
            }
        }
    }
    static Texture2D Tex(string name){return AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/"+name);}
    static Material MaterialAsset(string name,Shader shader)
    {
        if(shader==null)throw new Exception("Shader not found for "+name);
        string path=MatOutput+"/"+name+".mat";
        Material material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null)
        {
            material=new Material(shader);
            material.name=name;
            AssetDatabase.CreateAsset(material,path);
        }
        else material.shader=shader;
        EditorUtility.SetDirty(material);
        return material;
    }
    static Material FallsMat(string name,Color deep,Color light,float speed,float alpha,float foam,float impact,float gloss,float phase,float wave,float tileX,float tileY,float edge)
    {
        Material m=MaterialAsset(name+"_"+suffix,Shader.Find("CascadePro/CinematicFalls"));
        m.SetTexture("_FlowTex",Tex("01_FlowFibres.png"));
        m.SetTexture("_BreakTex",Tex("02_FoamBreakup.png"));
        m.SetTexture("_NormalTex",Tex("03_FlowNormal.png"));
        m.SetColor("_WaterColor",deep);
        m.SetColor("_TranslucentColor",light);
        m.SetColor("_FoamColor",new Color(.84f,.89f,.86f,1));
        m.SetFloat("_FlowSpeed",speed);
        m.SetFloat("_Opacity",alpha);
        m.SetFloat("_FoamIntensity",foam);
        m.SetFloat("_ImpactFoam",impact);
        m.SetFloat("_Gloss",gloss);
        m.SetFloat("_WaveHeight",wave);
        m.SetFloat("_UVScaleX",tileX);
        m.SetFloat("_UVScaleY",tileY);
        m.SetFloat("_EdgeFade",edge);
        m.SetFloat("_Phase",phase);
        return m;
    }
    static Material PoolMat(string name,Color dark,Color light,float foam,float alpha,float speed,float radius)
    {
        Material m=MaterialAsset(name+"_"+suffix,Shader.Find("CascadePro/PlungePool"));
        m.SetTexture("_PoolTex",Tex("04_PoolSurface.png"));
        m.SetTexture("_FoamTex",Tex("02_FoamBreakup.png"));
        m.SetColor("_DeepTint",dark);
        m.SetColor("_SurfaceTint",light);
        m.SetColor("_FoamTint",new Color(.82f,.88f,.84f,1));
        m.SetFloat("_Opacity",alpha);
        m.SetFloat("_FoamStrength",foam);
        m.SetFloat("_TimeSpeed",speed);
        m.SetFloat("_Gloss",.75f);
        m.SetFloat("_Radius",radius);
        return m;
    }
    static Material MakeRock(string name,float smoothness,Color tint)
    {
        bool rp=GraphicsSettings.currentRenderPipeline!=null;
        Shader shader=rp?Shader.Find("Universal Render Pipeline/Lit"):Shader.Find("Standard");
        if(shader==null)shader=Shader.Find("Unlit/Texture");
        Material m=MaterialAsset(name+"_"+suffix,shader);
        Texture2D albedo=Tex("05_WetBasaltAlbedo.png");
        Texture2D normal=Tex("06_WetBasaltNormal.png");
        if(m.HasProperty("_BaseMap"))m.SetTexture("_BaseMap",albedo);
        if(m.HasProperty("_MainTex"))m.SetTexture("_MainTex",albedo);
        if(m.HasProperty("_BumpMap")) {m.SetTexture("_BumpMap",normal);m.EnableKeyword("_NORMALMAP");}
        if(m.HasProperty("_BumpScale"))m.SetFloat("_BumpScale",1.17f);
        if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",tint);
        if(m.HasProperty("_Color"))m.SetColor("_Color",tint);
        if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smoothness);
        if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",0f);
        return m;
    }
    static Material ParticleMat(string name,string texture,Color tint)
    {
        Shader shader=Shader.Find("CascadePro/MistParticle");
        if(shader==null || !shader.isSupported)shader=Shader.Find("Particles/Standard Unlit");
        Material mat=MaterialAsset(name+"_"+suffix,shader);
        if(mat.HasProperty("_MainTex"))mat.SetTexture("_MainTex",Tex(texture));
        if(mat.HasProperty("_BaseMap"))mat.SetTexture("_BaseMap",Tex(texture));
        if(mat.HasProperty("_Tint"))mat.SetColor("_Tint",tint);
        return mat;
    }
    static void PrepareMaterials()
    {
        waterDark=FallsMat("CP_Dark_Thick_Core",new Color(.023f,.053f,.058f),new Color(.12f,.17f,.17f),1.38f,.98f,.29f,.59f,.75f,1.09f,.035f,3.8f,5.4f,.11f);
        waterBody=FallsMat("CP_Falling_Sheet",new Color(.038f,.092f,.10f),new Color(.29f,.35f,.34f),1.91f,.77f,.85f,.82f,1.06f,3.42f,.045f,4.2f,6.3f,.34f);
        waterSheet=FallsMat("CP_Translucent_Veil",new Color(.075f,.13f,.13f),new Color(.48f,.57f,.54f),2.18f,.57f,1.12f,.82f,1.45f,5.16f,.062f,5.2f,6.8f,.90f);
        waterFroth=FallsMat("CP_Thin_Whitewater",new Color(.25f,.30f,.29f),new Color(.66f,.72f,.67f),2.89f,.52f,1.60f,1.22f,1.52f,2.47f,.076f,2.2f,7.5f,.80f);
        foamMat=PoolMat("CP_Whitewater_Foam",new Color(.13f,.21f,.20f),new Color(.54f,.67f,.62f),1.85f,.78f,1.3f,.78f);
        poolMat=PoolMat("CP_Deep_Plunge_Pool",new Color(.012f,.037f,.039f),new Color(.13f,.25f,.24f),.60f,.98f,.75f,.36f);
        rockMat=MakeRock("CP_Cliff_Basalt",.17f,new Color(.75f,.80f,.77f));
        wetRockMat=MakeRock("CP_Wet_Basalt",.43f,new Color(.52f,.64f,.61f));
        mistMat=ParticleMat("CP_Mist","07_MistSprite.png",new Color(.93f,.97f,.96f,.58f));
        dropletsMat=ParticleMat("CP_Droplets","08_DropletSprite.png",new Color(.94f,1.0f,.98f,.91f));
    }

    static Transform Group(Transform parent,string name)
    {
        GameObject go=new GameObject(name);
        go.transform.SetParent(parent,false);
        return go.transform;
    }
    static Mesh AssetMesh(string name,Mesh mesh)
    {
        string path=MeshOutput+"/"+name+".asset";
        Mesh old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old!=null)
        {
            EditorUtility.CopySerialized(mesh,old);
            EditorUtility.SetDirty(old);
            UnityEngine.Object.DestroyImmediate(mesh);
            return old;
        }
        mesh.name=name;
        AssetDatabase.CreateAsset(mesh,path);
        return mesh;
    }
    static GameObject PlaceMesh(Transform parent,string name,Mesh mesh,Material mat,bool shadows=false)
    {
        GameObject o=new GameObject(name);
        o.transform.SetParent(parent,false);
        o.AddComponent<MeshFilter>().sharedMesh=AssetMesh(name+"_"+suffix,mesh);
        MeshRenderer mr=o.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;
        mr.shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off;
        mr.receiveShadows=shadows;
        return o;
    }

    // Water surface physically bows toward the viewer as it falls over the upper ledge.
    static Mesh FallingSheet(float width,float offsetX,float nearZ,float seed,float push,float flare,float zig)
    {
        int nx=cinema?78:39, ny=cinema?150:76;
        Vector3[] verts=new Vector3[(nx+1)*(ny+1)];
        Vector2[] uv=new Vector2[verts.Length];
        int[] tris=new int[nx*ny*6];
        for(int j=0;j<=ny;j++)
        {
            float v=j/(float)ny;
            float drop=Mathf.Pow(v,1.52f);
            float bow=push*drop;
            float widen=1+flare*v;
            for(int i=0;i<=nx;i++)
            {
                float u=i/(float)nx;
                float x=offsetX+(u-.5f)*width*widen;
                x+=.04f*Mathf.Sin((v*13.8f)+(u*6.1f)+seed)*v;
                x+=.015f*Mathf.Sin(v*32.6f-u*13.0f+seed*2);
                float z=nearZ+bow;
                z+=zig*(.065f*Mathf.Sin(u*16.7f+v*9.6f+seed)+.035f*Mathf.Sin(u*49.0f-v*27.3f+seed*1.72f));
                float y=Height-v*(Height+.09f);
                verts[j*(nx+1)+i]=new Vector3(x,y,z);
                uv[j*(nx+1)+i]=new Vector2(u,v);
            }
        }
        int p=0;
        for(int j=0;j<ny;j++)for(int i=0;i<nx;i++)
        {
            int a=j*(nx+1)+i,b=a+1,c=a+(nx+1),d=c+1;
            tris[p++]=a;tris[p++]=c;tris[p++]=b;
            tris[p++]=b;tris[p++]=c;tris[p++]=d;
        }
        return MeshBuild(verts,uv,tris);
    }
    static Mesh MeshBuild(Vector3[] v,Vector2[] uv,int[] tris)
    {
        Mesh m=new Mesh();
        if(v.Length>65000)m.indexFormat=IndexFormat.UInt32;
        m.vertices=v;m.uv=uv;m.triangles=tris;
        m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
        return m;
    }
    static void CreateFalls(Transform grp)
    {
        PlaceMesh(grp,"Back_Dark_Pressure_Stream",FallingSheet(Width-.20f,0,-.30f,.66f,1.05f,.06f,.80f),waterDark);
        PlaceMesh(grp,"Main_Water_Mass",FallingSheet(Width,0,-.09f,1.33f,1.26f,.07f,.85f),waterBody);
        PlaceMesh(grp,"Translucent_Specular_Veil",FallingSheet(Width+.13f,.015f,.065f,3.71f,1.30f,.045f,1.0f),waterSheet);
        PlaceMesh(grp,"Near_Spray_Sheet",FallingSheet(Width-.25f,-.08f,.17f,5.90f,1.43f,.03f,1.05f),waterFroth);
        int ribbons=cinema?32:15;
        for(int k=0;k<ribbons;k++)
        {
            float a=(k+.32f)/ribbons;
            float x=Mathf.Lerp(-Width*.49f,Width*.49f,a);
            float w=.065f+(float)rng.NextDouble()*.12f;
            float z=.13f+(float)rng.NextDouble()*.13f;
            PlaceMesh(grp,"Fast_Streamline_"+k.ToString("00"),FallingSheet(w,x,z,.63f+k*1.39f,1.31f,.03f,1.28f),k%4==0?waterSheet:waterFroth);
        }
        // Irregular side breakaway sheets create white moving edge spray.
        for(int s=0;s<6;s++)
        {
            bool left=s<3;
            float sign=left?-1:1;
            float x=sign*(2.48f+(s%3)*.065f);
            float w=.15f+.12f*(s%3);
            PlaceMesh(grp,"Broken_Side_Fall_"+s,FallingSheet(w,x,.26f+.04f*(s%3),s*2.4f,1.48f,.12f,1.32f),waterFroth);
        }
    }
    static Mesh Crest(float w,float backZ,float frontZ,float height,float seed)
    {
        int nx=60,ny=45;
        Vector3[] verts=new Vector3[(nx+1)*(ny+1)];Vector2[] uv=new Vector2[verts.Length];int[] tr=new int[nx*ny*6];
        for(int j=0;j<=ny;j++)
        {
            float v=j/(float)ny;
            float z=Mathf.Lerp(backZ,frontZ,v);
            float curvature=Mathf.Pow(v,4f);
            for(int i=0;i<=nx;i++)
            {
                float u=i/(float)nx;
                float x=(u-.5f)*w;
                float y=height+.045f*Mathf.Sin(u*24+v*19+seed)-.22f*curvature;
                int id=j*(nx+1)+i;
                verts[id]=new Vector3(x,y,z);
                uv[id]=new Vector2(u,v*.36f);
            }
        }
        int p=0;
        for(int j=0;j<ny;j++)for(int i=0;i<nx;i++)
        {
            int a=j*(nx+1)+i,b=a+1,c=a+nx+1,d=c+1;
            tr[p++]=a;tr[p++]=b;tr[p++]=c;tr[p++]=c;tr[p++]=b;tr[p++]=d;
        }
        return MeshBuild(verts,uv,tr);
    }
    static void CreateCrest(Transform grp)
    {
        PlaceMesh(grp,"Upstream_Flow_Over_Rock_Ledge",Crest(Width+.16f,-2.0f,-.08f,Height+.19f,1.4f),waterBody);
        PlaceMesh(grp,"Crest_Bright_Running_Rim",Crest(Width+.06f,-.57f,.12f,Height+.17f,2.7f),waterFroth);
    }
    static Mesh Pond(float rx,float rz,float centerZ,float y,float patch)
    {
        int slices=cinema?120:72,bands=cinema?24:13;
        Vector3[] v=new Vector3[(slices+1)*(bands+1)];Vector2[] uv=new Vector2[v.Length];int[] tr=new int[slices*bands*6];
        for(int j=0;j<=bands;j++)
        {
            float d=j/(float)bands;
            for(int i=0;i<=slices;i++)
            {
                float angle=i*Mathf.PI*2/slices;
                float x=Mathf.Cos(angle)*rx*d;
                float z=Mathf.Sin(angle)*rz*d;
                int k=j*(slices+1)+i;
                v[k]=new Vector3(x,y+.027f*Mathf.Sin(angle*17+d*28)*d,centerZ+z);
                uv[k]=new Vector2(.5f+.5f*x/rx,.5f+.5f*z/rz);
            }
        }
        int p=0;
        for(int j=0;j<bands;j++)for(int i=0;i<slices;i++)
        {
            int a=j*(slices+1)+i,b=a+1,c=a+slices+1,d=c+1;
            tr[p++]=a;tr[p++]=b;tr[p++]=c;
            tr[p++]=b;tr[p++]=d;tr[p++]=c;
        }
        return MeshBuild(v,uv,tr);
    }
    static Mesh FrothRing(float rx,float rz,float r0,float r1,float centerZ,float y,float seed)
    {
        int sides=cinema?128:64;
        Vector3[] v=new Vector3[(sides+1)*2];Vector2[] uv=new Vector2[v.Length];int[] tri=new int[sides*6];
        for(int i=0;i<=sides;i++)
        {
            float a=i*Mathf.PI*2/sides;
            float irregular=1+.045f*Mathf.Sin(a*11+seed)+.019f*Mathf.Sin(a*23+seed*.8f);
            for(int b=0;b<2;b++)
            {
                float r=b==0?r0:r1;
                float x=Mathf.Cos(a)*rx*r*irregular;
                float z=Mathf.Sin(a)*rz*r*irregular;
                int k=i*2+b;
                v[k]=new Vector3(x,y+.008f*Mathf.Sin(a*31+seed),centerZ+z);
                uv[k]=new Vector2(.5f+.5f*x/rx,.5f+.5f*z/rz);
            }
        }
        int p=0;
        for(int i=0;i<sides;i++)
        {
            int a=i*2,b=a+1,c=a+2,d=a+3;
            tri[p++]=a;tri[p++]=c;tri[p++]=b;
            tri[p++]=c;tri[p++]=d;tri[p++]=b;
        }
        return MeshBuild(v,uv,tri);
    }
    static void CreatePool(Transform grp)
    {
        PlaceMesh(grp,"Deep_Turbulent_Plunge_Pool",Pond(5.10f,3.75f,1.34f,-.27f,0),poolMat);
        // Several translucent breaking rings overlap the pool at impact; each is its own editable object.
        float[] r0={.12f,.19f,.28f,.41f};
        float[] r1={.31f,.43f,.52f,.69f};
        for(int i=0;i<r0.Length;i++)
        {
            PlaceMesh(grp,"Impact_Whitewater_Foam_Ring_"+i,FrothRing(5.1f,3.75f,r0[i],r1[i],1.34f,-.23f+i*.009f,i*1.21f),foamMat);
        }
        PlaceMesh(grp,"Bright_Central_Foam_Patch",Pond(1.44f,.90f,1.47f,-.16f,0),foamMat);
    }

    static float Rand(float min,float max){return min+(float)rng.NextDouble()*(max-min);}
    static Vector3 Mid(Vector3 a,Vector3 b){return (a+b)*.5f;}
    static int Midpoint(List<Vector3> v,Dictionary<long,int> cache,int a,int b)
    {
        int lo=Mathf.Min(a,b),hi=Mathf.Max(a,b);
        long key=((long)lo<<32)|(uint)hi;
        int index;
        if(cache.TryGetValue(key,out index))return index;
        index=v.Count;v.Add((v[a]+v[b]).normalized);cache[key]=index;return index;
    }
    static Mesh GeologicalRock(int seed,int subdivisions)
    {
        float t=(1+Mathf.Sqrt(5))*.5f;
        List<Vector3> v=new List<Vector3>{
            new Vector3(-1,t,0),new Vector3(1,t,0),new Vector3(-1,-t,0),new Vector3(1,-t,0),
            new Vector3(0,-1,t),new Vector3(0,1,t),new Vector3(0,-1,-t),new Vector3(0,1,-t),
            new Vector3(t,0,-1),new Vector3(t,0,1),new Vector3(-t,0,-1),new Vector3(-t,0,1)};
        for(int i=0;i<v.Count;i++)v[i]=v[i].normalized;
        int[] faces={0,11,5,0,5,1,0,1,7,0,7,10,0,10,11,1,5,9,5,11,4,11,10,2,10,7,6,7,1,8,
                3,9,4,3,4,2,3,2,6,3,6,8,3,8,9,4,9,5,2,4,11,6,2,10,8,6,7,9,8,1};
        for(int step=0;step<subdivisions;step++)
        {
            Dictionary<long,int> cache=new Dictionary<long,int>();List<int> f=new List<int>();
            for(int k=0;k<faces.Length;k+=3)
            {
                int a=faces[k],b=faces[k+1],c=faces[k+2];
                int ab=Midpoint(v,cache,a,b),bc=Midpoint(v,cache,b,c),ca=Midpoint(v,cache,c,a);
                f.AddRange(new[]{a,ab,ca,b,bc,ab,c,ca,bc,ab,bc,ca});
            }
            faces=f.ToArray();
        }
        Vector3[] verts=v.ToArray();Vector2[] uv=new Vector2[verts.Length];
        float ox=seed*.1931f,oy=seed*.3319f;
        for(int k=0;k<verts.Length;k++)
        {
            Vector3 p=verts[k];
            float h1=Mathf.PerlinNoise(p.x*2.3f+ox,p.y*2.3f+oy);
            float h2=Mathf.PerlinNoise(p.y*7.7f+oy,p.z*7.7f+ox);
            float h3=Mathf.PerlinNoise(p.x*17.9f+oy,p.z*17.9f+ox);
            float crag=1f+.34f*(h1-.5f)+.18f*(h2-.5f)+.095f*(h3-.5f);
            float strata=1f+.07f*Mathf.Sin(p.y*29f+seed*.5f)*h2;
            verts[k]=new Vector3(p.x*crag,p.y*crag*strata*.77f,p.z*crag);
            float angle=Mathf.Atan2(p.z,p.x)/(Mathf.PI*2)+.5f;
            uv[k]=new Vector2(angle*2.3f,Mathf.Asin(Mathf.Clamp(p.y,-1,1))/Mathf.PI*2.3f+.5f);
        }
        // Seam UV discontinuity is deliberately minor; generated albedo is noisy slate.
        return MeshBuild(verts,uv,faces);
    }
    static Mesh[] rocks;
    static void PutRock(Transform parent,string name,Vector3 pos,Vector3 scale,float yaw,bool wet)
    {
        GameObject go=new GameObject(name);
        go.transform.SetParent(parent,false);
        go.transform.localPosition=pos;
        go.transform.localRotation=Quaternion.Euler(Rand(-12,12),yaw,Rand(-14,14));
        go.transform.localScale=scale;
        go.AddComponent<MeshFilter>().sharedMesh=rocks[rng.Next(rocks.Length)];
        MeshRenderer r=go.AddComponent<MeshRenderer>();
        r.sharedMaterial=wet?wetRockMat:rockMat;
        r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;
    }
    static void CreateCliff(Transform grp)
    {
        rocks=new Mesh[cinema?6:4];
        for(int i=0;i<rocks.Length;i++)
        {
            rocks[i]=AssetMesh("Geological_Basalt_"+i+"_"+suffix,GeologicalRock(31+i*23,cinema?3:2));
        }
        Transform bank=Group(grp,"Jagged_Bedrock_Walls");
        Transform wet=Group(grp,"Dark_Wet_Impact_Rocks");
        for(int side=-1;side<=1;side+=2)
        {
            int rows=cinema?13:9;
            for(int i=0;i<rows;i++)
            {
                float y=-.06f+i*(Height+.45f)/rows;
                int count=cinema?4:3;
                for(int j=0;j<count;j++)
                {
                    float x=side*(3.0f+.48f*j+Rand(-.22f,.22f));
                    float z=-.88f+Rand(-.34f,.70f)-j*.17f;
                    Vector3 pos=new Vector3(x,y+Rand(-.18f,.18f),z);
                    Vector3 scale=new Vector3(Rand(.64f,1.0f),Rand(.57f,1.0f),Rand(.53f,.88f));
                    PutRock(bank,(side<0?"Left":"Right")+"_Bank_"+i+"_"+j,pos,scale,Rand(-80,80),j==0);
                }
            }
        }
        // Backwall isn't a single polygon; overlapping dark craggy bedrock gives cave-like shadow depth.
        for(int i=0;i<(cinema?45:27);i++)
        {
            float y=Rand(.17f,Height+.33f);
            float x=Rand(-2.97f,2.97f);
            PutRock(bank,"Recess_Bedrock_"+i,new Vector3(x,y,-1.42f+Rand(-.25f,.15f)),
                new Vector3(Rand(.52f,1.10f),Rand(.62f,1.24f),Rand(.42f,.70f)),Rand(-180,180),i%4==0);
        }
        // Broken overhang above the waterfall crest.
        for(int i=0;i<(cinema?20:12);i++)
        {
            float x=-3.25f+i*6.5f/(cinema?19:11);
            PutRock(bank,"Crest_Overhang_"+i,new Vector3(x,Height+.36f+Rand(-.15f,.21f),-1.0f),
                new Vector3(Rand(.44f,.72f),Rand(.41f,.66f),Rand(.57f,.92f)),Rand(-65,65),i%5==0);
        }
        // Pool boulders follow a broken bank, preserving a clear view of the water impact.
        int countBank=cinema?30:16;
        for(int k=0;k<countBank;k++)
        {
            float a=k*Mathf.PI*2/countBank;
            float rx=5.12f+Rand(-.19f,.25f);
            float rz=3.65f+Rand(-.15f,.26f);
            PutRock(wet,"Wet_Pool_Edge_"+k,new Vector3(rx*Mathf.Cos(a),-.30f+Rand(-.22f,.07f),1.33f+rz*Mathf.Sin(a)),
                new Vector3(Rand(.43f,.88f),Rand(.31f,.68f),Rand(.46f,.82f)),Rand(-180,180),true);
        }
        // Two small center-front partially submerged rocks (optional group can be toggled off).
        for(int i=0;i<6;i++)
        {
            float x=Rand(-2.6f,2.6f);
            PutRock(wet,"Half_Submerged_Wet_Stone_"+i,new Vector3(x,-.32f,2.3f+Rand(.4f,1.2f)),
                new Vector3(Rand(.32f,.52f),Rand(.17f,.31f),Rand(.27f,.46f)),Rand(-180,180),true);
        }
    }

    static ParticleSystem Particle(Transform group,string name,Vector3 position,Material mat)
    {
        GameObject go=new GameObject(name);go.transform.SetParent(group,false);go.transform.localPosition=position;
        ParticleSystem p=go.AddComponent<ParticleSystem>();
        var m=p.main;m.loop=true;m.playOnAwake=true;m.simulationSpace=ParticleSystemSimulationSpace.Local;
        ParticleSystemRenderer r=go.GetComponent<ParticleSystemRenderer>();
        r.renderMode=ParticleSystemRenderMode.Billboard;r.sharedMaterial=mat;
        r.shadowCastingMode=ShadowCastingMode.Off;
        return p;
    }
    static void Mist(Transform group,string name,Vector3 position,float width,float startSize,float rate)
    {
        ParticleSystem p=Particle(group,name,position,mistMat);
        var main=p.main;
        main.startLifetime=new ParticleSystem.MinMaxCurve(2.1f,4.2f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(.02f,.23f);
        main.startSize=new ParticleSystem.MinMaxCurve(startSize*.75f,startSize*1.62f);
        main.startColor=new ParticleSystem.MinMaxGradient(new Color(.88f,.94f,.91f,.28f),new Color(.97f,.99f,.96f,.51f));
        main.maxParticles=cinema?600:220;
        var emission=p.emission;emission.rateOverTime=rate;
        var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(width,.28f,1.20f);
        var vel=p.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.Local;
        vel.y=new ParticleSystem.MinMaxCurve(.22f,.86f);
        vel.x=new ParticleSystem.MinMaxCurve(-.36f,.36f);
        vel.z=new ParticleSystem.MinMaxCurve(.02f,.45f);
        var color=p.colorOverLifetime;color.enabled=true;
        Gradient g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)},
            new[]{new GradientAlphaKey(0f,0f),new GradientAlphaKey(.56f,.28f),new GradientAlphaKey(.46f,.63f),new GradientAlphaKey(0f,1f)});
        color.color=new ParticleSystem.MinMaxGradient(g);
        var size=p.sizeOverLifetime;size.enabled=true;
        AnimationCurve sizeCurve=new AnimationCurve(new Keyframe(0,.33f),new Keyframe(.5f,.85f),new Keyframe(1,1.28f));
        size.size=new ParticleSystem.MinMaxCurve(1,sizeCurve);
    }
    static void Droplets(Transform group,string name,Vector3 position,float width,float rate,float power)
    {
        ParticleSystem p=Particle(group,name,position,dropletsMat);
        var m=p.main;m.startLifetime=new ParticleSystem.MinMaxCurve(.27f,.96f);
        m.startSpeed=new ParticleSystem.MinMaxCurve(power*.5f,power*1.7f);
        m.startSize=new ParticleSystem.MinMaxCurve(.020f,.074f);
        m.startColor=new ParticleSystem.MinMaxGradient(new Color(.78f,.87f,.83f,.72f),new Color(.98f,1f,.97f,.96f));
        m.gravityModifier=1.10f;m.maxParticles=cinema?1800:700;
        var em=p.emission;em.rateOverTime=rate;
        var sh=p.shape;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=new Vector3(width,.08f,.35f);
        var vel=p.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.Local;
        vel.x=new ParticleSystem.MinMaxCurve(-1.7f,1.7f);
        vel.y=new ParticleSystem.MinMaxCurve(1.1f,2.5f);
        vel.z=new ParticleSystem.MinMaxCurve(-.95f,1.18f);
        var color=p.colorOverLifetime;color.enabled=true;
        Gradient grad=new Gradient();grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(.1f,0),new GradientAlphaKey(1f,.13f),new GradientAlphaKey(0f,1f)});
        color.color=new ParticleSystem.MinMaxGradient(grad);
    }
    static void CreateParticles(Transform grp)
    {
        Mist(grp,"Lower_Plunge_Mist_Low",new Vector3(0,.07f,1.48f),5.4f,.64f,cinema?48:20);
        Mist(grp,"Expanding_Canyon_Mist",new Vector3(0,.38f,1.50f),6.8f,.91f,cinema?26:10);
        Mist(grp,"High_Rising_Billow",new Vector3(0,1.75f,1.10f),3.8f,.86f,cinema?12:4);
        for(int i=0;i<(cinema?7:3);i++)
        {
            float x=(i-(cinema?3:1))* (cinema?.75f:1.7f);
            Droplets(grp,"Impact_Droplet_Emitter_"+i,new Vector3(x,-.025f,1.49f),.73f,cinema?95:52,1.38f);
        }
        for(int i=0;i<(cinema?6:3);i++)
        {
            float x=(i-(cinema?2.5f:1f))* (cinema?1.0f:1.6f);
            Mist(grp,"Windblown_Veil_Mist_"+i,new Vector3(x,Height*.51f,.84f),.8f,.32f,cinema?2.9f:1.4f);
        }
    }
}
