using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SunVault.DuneForge
{
    // Editor-only; no runtime components or external assets required.
    public sealed class DuneForgeWindow : EditorWindow
    {
        enum Style { SweepingRidges, RollingDunes, BrokenCrescents }
        enum EditMode { AddToExisting, ReplaceWithDunes }
        [SerializeField] Terrain terrain;
        [SerializeField] TerrainData backup;
        [SerializeField] Style style = Style.SweepingRidges;
        [SerializeField] EditMode mode = EditMode.AddToExisting;
        [SerializeField] int seed = 1847;
        [SerializeField] float height = 5f, spacing = 34f, direction = 25f, curvature = .65f;
        [SerializeField] float variation = .65f, strength = 1f, windward = .72f, edgeFade = 12f;
        [SerializeField] float replaceBase = 1f;
        [SerializeField] bool localArea, saveBackup = true;
        [SerializeField] Vector2 areaCenter = new Vector2(.5f,.5f), areaSize = new Vector2(150f,150f);
        [SerializeField] float areaFade = 20f, protectPadding = 5f, protectFade = 15f;
        [SerializeField] List<GameObject> landmarks = new List<GameObject>(new GameObject[12]);
        [SerializeField] bool protectRiver;
        [SerializeField] Transform riverRoute;
        [SerializeField] float riverWidth = 16f, riverBankFade = 12f;
        [SerializeField] bool showLandmarks = true;
        Texture2D preview;
        Vector2 scroll;
        string previewInfo = "Generate a preview to see the proposed terrain.";
        const int PreviewSize = 192;
        const string BackupFolder = "Assets/DuneForgeBackups";
        struct Footprint { public float x0,x1,z0,z1; }
        struct Settings
        {
            public float height,spacing,cs,sn,curve,variation,strength,windward,edgeFade,baseY;
            public float sx,sy,sz,ox,oz,areaX,areaZ,areaW,areaD,areaFade,padding,protectFade;
            public int seed; public Style style; public EditMode mode; public bool local;
            public Footprint[] protectedAreas;
            public Vector2[] riverPoints;
            public float riverHalfWidth, riverFade;
        }
        [MenuItem("Tools/Sun Vault Dune Forge/Open Dune Generator")]
        static void Open() { var w = GetWindow<DuneForgeWindow>("Dune Forge"); w.minSize = new Vector2(385,470); w.UseSelectionIfEmpty(); }
        void OnEnable() { UseSelectionIfEmpty(); EnsureSlots(12); }
        void EnsureSlots(int count)
        {
            if (landmarks == null) landmarks = new List<GameObject>();
            while (landmarks.Count < count) landmarks.Add(null);
        }
        void AddSelection()
        {
            foreach (var go in Selection.gameObjects)
            {
                if (go == null || go == terrain.gameObject || !go.scene.IsValid() ||
                    go.GetComponentInChildren<Terrain>(true) != null || landmarks.Contains(go)) continue;
                int slot = landmarks.IndexOf(null);
                if (slot >= 0) landmarks[slot] = go; else landmarks.Add(go);
            }
        }
        void OnDisable() { if (preview != null) DestroyImmediate(preview); }
        void UseSelectionIfEmpty()
        {
            if (terrain != null) return;
            if (Selection.activeGameObject != null) terrain = Selection.activeGameObject.GetComponent<Terrain>();
            if (terrain == null && Terrain.activeTerrains.Length == 1) terrain = Terrain.activeTerrains[0];
        }
        void Preset(Style s)
        {
            style = s;
            if (s == Style.SweepingRidges) { height=5; spacing=34; curvature=.65f; variation=.65f; windward=.72f; }
            else if (s == Style.RollingDunes) { height=2.5f; spacing=27; curvature=.55f; variation=.58f; windward=.57f; }
            else { height=8; spacing=52; curvature=.85f; variation=.85f; windward=.76f; }
        }
        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("SUN VAULT / DUNE FORGE  v1.1", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Sculpt natural, asymmetric dunes into Unity Terrain. Preview does not edit the scene. Heights and distances are in metres.", MessageType.Info);
            terrain = (Terrain)EditorGUILayout.ObjectField("Target Terrain",terrain,typeof(Terrain),true);
            if (GUILayout.Button("Use selected Terrain")) { terrain = Selection.activeGameObject == null ? null : Selection.activeGameObject.GetComponent<Terrain>(); }
            if (terrain == null || terrain.terrainData == null) { EditorGUILayout.HelpBox("Select your existing Terrain GameObject or drag it here.",MessageType.Warning); EditorGUILayout.EndScrollView(); return; }
            TerrainData data = terrain.terrainData;
            EditorGUILayout.LabelField("Terrain size / resolution", $"{data.size.x:0} x {data.size.z:0} m / {data.heightmapResolution}");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("01  Dune shape",EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Sweeping")) Preset(Style.SweepingRidges);
            if (GUILayout.Button("Gentle")) Preset(Style.RollingDunes);
            if (GUILayout.Button("Dramatic")) Preset(Style.BrokenCrescents);
            EditorGUILayout.EndHorizontal();
            style = (Style)EditorGUILayout.EnumPopup("Shape",style);
            mode = (EditMode)EditorGUILayout.EnumPopup("Height mode",mode);
            if (mode == EditMode.ReplaceWithDunes) {
                replaceBase = Mathf.Clamp(EditorGUILayout.FloatField("Base elevation (m)",replaceBase),0,data.size.y);
                EditorGUILayout.HelpBox("Replace mode changes the existing terrain shape inside the active area. Base elevation is relative to the Terrain's Y position.",MessageType.Warning);
            }
            height = Mathf.Max(0,EditorGUILayout.FloatField("Dune height (m)",height));
            spacing = Mathf.Max(1,EditorGUILayout.FloatField("Crest spacing (m)",spacing));
            direction = EditorGUILayout.Slider("Wind direction (degrees)",direction,0,360);
            windward = EditorGUILayout.Slider("Windward slope fraction",windward,.5f,.85f);
            curvature = EditorGUILayout.Slider("Ridge curvature",curvature,0,1);
            variation = EditorGUILayout.Slider("Height / breakup variation",variation,0,1);
            strength = EditorGUILayout.Slider("Blend strength",strength,0,1);
            EditorGUILayout.BeginHorizontal(); seed=EditorGUILayout.IntField("Seed",seed); if(GUILayout.Button("Random",GUILayout.Width(70))) seed=UnityEngine.Random.Range(1,1000000); EditorGUILayout.EndHorizontal();
            edgeFade = Mathf.Max(0,EditorGUILayout.FloatField("Terrain edge fade (m)",edgeFade));
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("02  Where to sculpt",EditorStyles.boldLabel);
            localArea=EditorGUILayout.Toggle("Limit to elliptical area",localArea);
            if(localArea) {
                areaCenter.x=EditorGUILayout.Slider("Center X (terrain fraction)",areaCenter.x,0,1);
                areaCenter.y=EditorGUILayout.Slider("Center Z (terrain fraction)",areaCenter.y,0,1);
                areaSize=EditorGUILayout.Vector2Field("Area width / depth (m)",areaSize);
                areaSize.x=Mathf.Max(1,areaSize.x); areaSize.y=Mathf.Max(1,areaSize.y);
                areaFade=Mathf.Max(.01f,EditorGUILayout.FloatField("Area boundary fade (m)",areaFade));
            }
            EditorGUILayout.LabelField("Protect buildings and paths",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Drag the pyramid, temple, Sphinx or path objects below. Their current terrain heights will be preserved beneath their world-space bounding rectangles, with a smooth falloff outside. This does not automatically flatten existing hills.",MessageType.None);
            protectPadding=Mathf.Max(0,EditorGUILayout.FloatField("Protected padding (m)",protectPadding));
            protectFade=Mathf.Max(.01f,EditorGUILayout.FloatField("Protection fade (m)",protectFade));
            if(landmarks==null) landmarks=new List<GameObject>();
            int occupied=0; foreach(var go in landmarks) if(go!=null) occupied++;
            showLandmarks=EditorGUILayout.Foldout(showLandmarks,$"Protected objects ({occupied} assigned / {landmarks.Count} slots)",true);
            if(showLandmarks){
                for(int i=0;i<landmarks.Count;i++){
                    EditorGUILayout.BeginHorizontal();
                    landmarks[i]=(GameObject)EditorGUILayout.ObjectField($"Object {i+1}",landmarks[i],typeof(GameObject),true);
                    bool remove=GUILayout.Button("X",GUILayout.Width(25)); EditorGUILayout.EndHorizontal();
                    if(remove){landmarks.RemoveAt(i);i--;}
                }
            }
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("Add 1 slot")) landmarks.Add(null);
            if(GUILayout.Button("Add 10 slots")) EnsureSlots(landmarks.Count+10);
            EditorGUILayout.EndHorizontal();
            if(GUILayout.Button("Add all selected scene objects")) AddSelection();
            if(GUILayout.Button("Remove empty slots")) landmarks.RemoveAll(go=>go==null);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Optional river / winding path protection",EditorStyles.boldLabel);
            protectRiver=EditorGUILayout.Toggle("Protect river corridor",protectRiver);
            if(protectRiver){
                riverRoute=(Transform)EditorGUILayout.ObjectField("Waypoint parent",riverRoute,typeof(Transform),true);
                riverWidth=Mathf.Max(.1f,EditorGUILayout.FloatField("Protected width (m)",riverWidth));
                riverBankFade=Mathf.Max(.01f,EditorGUILayout.FloatField("Bank blend (m)",riverBankFade));
                EditorGUILayout.HelpBox("Create a scene Empty named RiverRoute with at least two Empty children along your river, in travel order. The corridor follows straight segments between children in Hierarchy order, with rounded joins. It preserves existing terrain heights, including your sculpted channel; it does not excavate or create water. Add more points for smooth bends.",MessageType.Info);
                if(riverRoute==null || !riverRoute.gameObject.scene.IsValid() || riverRoute.childCount<2)
                    EditorGUILayout.HelpBox("Assign a scene waypoint parent with at least two children before previewing or applying.",MessageType.Warning);
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("03  Preview and apply",EditorStyles.boldLabel);
            if(GUILayout.Button("Preview current settings (no changes)",GUILayout.Height(30))) MakePreview();
            if(preview!=null) {
                float side=Mathf.Min(EditorGUIUtility.currentViewWidth-38,350);
                Rect r=GUILayoutUtility.GetRect(side,side,GUILayout.ExpandWidth(false));
                EditorGUI.DrawPreviewTexture(r,preview,null,ScaleMode.ScaleToFit);
                EditorGUILayout.LabelField("Top-down shaded relief: north (+Z) at top",EditorStyles.miniLabel);
            }
            EditorGUILayout.HelpBox(previewInfo,MessageType.None);
            saveBackup=EditorGUILayout.Toggle("Create TerrainData backup",saveBackup);
            if(GUILayout.Button("APPLY DUNES TO TERRAIN",GUILayout.Height(36))) Apply();
            EditorGUILayout.LabelField("Ctrl+Z to undo, or restore a backup below.",EditorStyles.wordWrappedMiniLabel);
            backup=(TerrainData)EditorGUILayout.ObjectField("Height restore source",backup,typeof(TerrainData),false);
            using(new EditorGUI.DisabledScope(backup==null)) if(GUILayout.Button("Restore heights from backup")) Restore();
            EditorGUILayout.EndScrollView();
        }
        bool Validate(out TerrainData data)
        {
            data=terrain==null?null:terrain.terrainData;
            if(data==null){EditorUtility.DisplayDialog("Dune Forge","Assign a Terrain with valid TerrainData.","OK");return false;}
            if(Quaternion.Angle(terrain.transform.rotation,Quaternion.identity)>.01f || (terrain.transform.lossyScale-Vector3.one).sqrMagnitude>.0001f){EditorUtility.DisplayDialog("Dune Forge","This tool assumes a standard unrotated, unit-scale Unity Terrain. Change TerrainData size instead of Transform scale.","OK");return false;}
            if(protectRiver && (riverRoute==null || !riverRoute.gameObject.scene.IsValid() || riverRoute.childCount<2)){
                EditorUtility.DisplayDialog("Dune Forge","River protection is enabled. Assign a scene waypoint parent with at least two children, or disable river protection.","OK");return false;
            }
            return true;
        }
        Settings Capture(TerrainData data)
        {
            var pos=terrain.GetPosition(); var size=data.size; var list=new List<Footprint>();
            foreach(var go in landmarks){
                if(go==null || !go.scene.IsValid() || go.GetComponentInChildren<Terrain>(true)!=null)continue;
                bool found=false; Bounds b=new Bounds(go.transform.position,Vector3.zero);
                foreach(var r in go.GetComponentsInChildren<Renderer>(true)){ if(!found){b=r.bounds;found=true;}else b.Encapsulate(r.bounds); }
                if(!found) foreach(var c in go.GetComponentsInChildren<Collider>(true)){ if(!found){b=c.bounds;found=true;}else b.Encapsulate(c.bounds); }
                list.Add(new Footprint{x0=b.min.x,x1=b.max.x,z0=b.min.z,z1=b.max.z});
            }
            var route = new List<Vector2>();
            if(protectRiver && riverRoute!=null) for(int i=0;i<riverRoute.childCount;i++){
                Vector3 p=riverRoute.GetChild(i).position; route.Add(new Vector2(p.x,p.z));
            }
            float angle=direction*Mathf.Deg2Rad;
            return new Settings{height=height,spacing=spacing,cs=Mathf.Cos(angle),sn=Mathf.Sin(angle),curve=curvature,variation=variation,strength=strength,windward=windward,edgeFade=edgeFade,baseY=replaceBase,sx=size.x,sy=size.y,sz=size.z,ox=pos.x,oz=pos.z,areaX=areaCenter.x*size.x,areaZ=areaCenter.y*size.z,areaW=areaSize.x,areaD=areaSize.y,areaFade=areaFade,padding=protectPadding,protectFade=protectFade,seed=seed,style=style,mode=mode,local=localArea,protectedAreas=list.ToArray(),riverPoints=route.ToArray(),riverHalfWidth=riverWidth*.5f,riverFade=riverBankFade};
        }
        static float Smooth(float t){t=Mathf.Clamp01(t);return t*t*(3f-2f*t);}
        static float Noise(int x,int y,int seed)
        {
            unchecked { uint n=(uint)x*374761393u+(uint)y*668265263u+(uint)seed*2246822519u; n=(n^(n>>13))*1274126177u; n^=n>>16; return (n&0x00ffffffu)/16777215f; }
        }
        static float Value(float x,float y,int seed)
        {
            int ix=Mathf.FloorToInt(x),iy=Mathf.FloorToInt(y);float a=Smooth(x-ix),b=Smooth(y-iy);
            return Mathf.Lerp(Mathf.Lerp(Noise(ix,iy,seed),Noise(ix+1,iy,seed),a),Mathf.Lerp(Noise(ix,iy+1,seed),Noise(ix+1,iy+1,seed),a),b);
        }
        static float Dune(float x,float z,Settings s)
        {
            float wx=x+s.ox,wz=z+s.oz;
            float u=(wx*s.cs+wz*s.sn)/s.spacing, v=(-wx*s.sn+wz*s.cs)/s.spacing;
            float warp=(Value(u*.31f,v*.46f,s.seed)-.5f)*1.55f;
            float bow=.28f*Mathf.Sin(v*1.65f + Value(u*.16f,v*.15f,s.seed+81)*5.8f);
            float phase=u+s.curve*(warp+bow);
            float t=phase-Mathf.Floor(phase);
            // Gradual windward face, shorter leeward face, rounded crest and trough.
            float ridge=t<s.windward ? Smooth(t/s.windward) : Smooth((1-t)/(1-s.windward));
            float patch=Value(u*.41f,v*.7f,s.seed+333);
            float amp=Mathf.Lerp(1f,Mathf.Lerp(.35f,1.16f,patch),s.variation);
            if(s.style==Style.BrokenCrescents){float gaps=Value(u*.68f,v*.92f,s.seed+719);amp*=Mathf.Lerp(.18f,1f,Smooth((gaps-.19f)*1.85f));}
            else if(s.style==Style.RollingDunes){ridge=Mathf.Pow(ridge,.85f);}
            float secondary=(Value(u*1.4f,v*1.05f,s.seed+517)-.5f)*.08f*s.variation;
            return s.height*Mathf.Max(0f,ridge*amp+secondary*ridge);
        }
        static float Mask(float x,float z,Settings s)
        {
            float m=1;
            if(s.edgeFade>0) m*=Smooth(Mathf.Min(Mathf.Min(x,s.sx-x),Mathf.Min(z,s.sz-z))/s.edgeFade);
            if(s.local){float ax=(x-s.areaX)/(s.areaW*.5f),az=(z-s.areaZ)/(s.areaD*.5f); float r=Mathf.Sqrt(ax*ax+az*az); m*=Smooth((1-r)*Mathf.Min(s.areaW,s.areaD)*.5f/s.areaFade);}
            float wx=x+s.ox,wz=z+s.oz;
            foreach(var b in s.protectedAreas){
                float dx=Mathf.Max(0,Mathf.Max(b.x0-s.padding-wx,wx-b.x1-s.padding));
                float dz=Mathf.Max(0,Mathf.Max(b.z0-s.padding-wz,wz-b.z1-s.padding));
                m*=Smooth(Mathf.Sqrt(dx*dx+dz*dz)/s.protectFade); if(m<=0)return 0;
            }
            // Protect a continuous corridor, not just isolated waypoint footprints.
            if(s.riverPoints!=null && s.riverPoints.Length>=2){
                Vector2 p=new Vector2(wx,wz); float best=float.PositiveInfinity;
                for(int i=1;i<s.riverPoints.Length;i++){
                    Vector2 a=s.riverPoints[i-1],d=s.riverPoints[i]-a;
                    float len2=d.sqrMagnitude;
                    float t=len2>1e-8f?Mathf.Clamp01(Vector2.Dot(p-a,d)/len2):0f;
                    best=Mathf.Min(best,(p-(a+d*t)).sqrMagnitude);
                }
                m*=Smooth((Mathf.Sqrt(best)-s.riverHalfWidth)/Mathf.Max(.01f,s.riverFade));
            }
            return m*s.strength;
        }
        static float Target(float old,float x,float z,Settings s,out bool clipped)
        {
            float mask=Mask(x,z,s);float next=old;
            if(mask>0){float dune=Dune(x,z,s);next=s.mode==EditMode.AddToExisting?old+dune*mask:Mathf.Lerp(old,s.baseY+dune,mask);}
            clipped=next>s.sy||next<0;return Mathf.Clamp(next,0,s.sy);
        }
        void MakePreview()
        {
            if(!Validate(out var data))return;
            var s=Capture(data);int n=PreviewSize; float[,] grid=new float[n,n];float min=float.MaxValue,max=float.MinValue;int clips=0;
            for(int z=0;z<n;z++)for(int x=0;x<n;x++){
                float u=x/(float)(n-1),v=z/(float)(n-1);float old=data.GetInterpolatedHeight(u,v);
                float y=Target(old,u*s.sx,v*s.sz,s,out bool clip);if(clip)clips++;grid[z,x]=y;min=Mathf.Min(min,y);max=Mathf.Max(max,y);
            }
            if(preview!=null)DestroyImmediate(preview);
            preview=new Texture2D(n,n,TextureFormat.RGB24,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear};
            var colors=new Color[n*n];var sun=new Vector3(-.65f,.72f,-.38f).normalized;
            for(int z=0;z<n;z++)for(int x=0;x<n;x++){
                int x0=Mathf.Max(0,x-1),x1=Mathf.Min(n-1,x+1),z0=Mathf.Max(0,z-1),z1=Mathf.Min(n-1,z+1);
                float dx=(grid[z,x1]-grid[z,x0])/((x1-x0)*s.sx/(n-1));float dz=(grid[z1,x]-grid[z0,x])/((z1-z0)*s.sz/(n-1));
                float light=.43f+.65f*Mathf.Max(0,Vector3.Dot(new Vector3(-dx,1,-dz).normalized,sun));
                Color c=Color.Lerp(new Color(.65f,.46f,.26f),new Color(.98f,.82f,.56f),light);
                float u=x/(float)(n-1),v=z/(float)(n-1);if(Mask(u*s.sx,v*s.sz,s)<.001f)c=Color.Lerp(c,new Color(.37f,.49f,.42f),.28f);
                colors[z*n+x]=c;
            }
            preview.SetPixels(colors);preview.Apply();previewInfo=$"Preview elevation {min:0.0} to {max:0.0} m above terrain origin. {clips} clipped preview samples. Green tint marks untouched areas. Preview is a sampled relief map, not a scene render. Apply uses current settings and current terrain heights.";
        }
        void Apply()
        {
            if(!Validate(out var data))return;
            int n=data.heightmapResolution; var s=Capture(data);
            if(height==0 && mode==EditMode.AddToExisting){EditorUtility.DisplayDialog("Dune Forge","Set dune height above zero.","OK");return;}
            string warning=mode==EditMode.AddToExisting?"Dunes are added to existing heights. Re-applying stacks more dunes unless you undo or restore first.":"Existing heights in the active area will be blended toward the dune field.";
            warning+="\n\nThis edits the TerrainData asset (including any other Terrain sharing it). Existing paint, trees and detail data are not regenerated. Check placed objects after sculpting.";
            if(!EditorUtility.DisplayDialog("Apply terrain sculpt?",warning,"Apply","Cancel"))return;
            try {
                float[,] original=data.GetHeights(0,0,n,n);int clipped=0;bool changed=false;
                for(int z=0;z<n;z++){
                    if((z&31)==0 && EditorUtility.DisplayCancelableProgressBar("Dune Forge","Calculating heightmap (no changes yet)",z/(float)n))return;
                    float zz=z/(float)(n-1)*s.sz;
                    for(int x=0;x<n;x++){
                        float old=original[z,x]*s.sy;float y=Target(old,x/(float)(n-1)*s.sx,zz,s,out bool clip);if(clip)clipped++;
                        float normalized=y/s.sy; if(Mathf.Abs(normalized-original[z,x])>1e-7f)changed=true;original[z,x]=normalized;
                    }
                }
                EditorUtility.ClearProgressBar();
                if(!changed){EditorUtility.DisplayDialog("Dune Forge","No heights would change. Check blend, masks and terrain height range.","OK");return;}
                if(clipped>0 && !EditorUtility.DisplayDialog("Height range warning",$"{clipped:N0} samples exceed TerrainData height range and will be clamped. Consider a lower dune height or higher terrain height range.","Continue","Cancel"))return;
                if(saveBackup){
                    if(!AssetDatabase.IsValidFolder(BackupFolder))AssetDatabase.CreateFolder("Assets","DuneForgeBackups");
                    string path=AssetDatabase.GenerateUniqueAssetPath(BackupFolder+"/Terrain_Before_Dunes.asset");
                    var copy=Instantiate(data);copy.name="Terrain Before Dunes"; AssetDatabase.CreateAsset(copy,path);backup=copy; AssetDatabase.SaveAssets();Debug.Log("Dune Forge backup: "+path,terrain);
                }
                Undo.RegisterCompleteObjectUndo(data,"Dune Forge Sculpt");data.SetHeights(0,0,original);terrain.Flush();EditorUtility.SetDirty(data);EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);AssetDatabase.SaveAssets();SceneView.RepaintAll();
                previewInfo="Applied dunes. Undo or restore the backup before trying another additive seed. Preview again to inspect the next proposed change.";
                Debug.Log($"Dune Forge applied to {terrain.name}: {n} x {n} heights; {clipped} clipped.",terrain);
            }catch(Exception ex){Debug.LogException(ex);EditorUtility.DisplayDialog("Dune Forge failed",ex.Message,"OK");}finally{EditorUtility.ClearProgressBar();}
        }
        void Restore()
        {
            if(!Validate(out var data)||backup==null)return;
            if(backup==data || backup.heightmapResolution!=data.heightmapResolution || (backup.size-data.size).sqrMagnitude>.0001f){EditorUtility.DisplayDialog("Dune Forge","Choose a separate backup with the same heightmap resolution and terrain dimensions.","OK");return;}
            if(!EditorUtility.DisplayDialog("Restore terrain heights?","This replaces all heights on the target TerrainData with the selected backup. Paint and other terrain data are not restored.","Restore","Cancel"))return;
            int n=data.heightmapResolution;Undo.RegisterCompleteObjectUndo(data,"Restore Dune Forge Heights");data.SetHeights(0,0,backup.GetHeights(0,0,n,n));terrain.Flush();EditorUtility.SetDirty(data);EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);AssetDatabase.SaveAssets();SceneView.RepaintAll();previewInfo="Backup heights restored.";
        }
    }
}
