CASCADE PRO | CINEMATIC WATERFALL | UNITY 6
========================================================
A substantially more realistic, one-click upgrade from the Instant Falls kit.
This is a NEW folder and menu. It will NOT overwrite Instant Falls.

QUICK INSTALL
-------------
1. Open your Unity 6 project (Built-in render pipeline or URP).
2. In Unity select Assets > Import Package > Custom Package...
3. Select CascadePro_Cinematic_Waterfall_Unity6.unitypackage.
4. Check ALL items and click Import.
5. Wait for Unity to finish compiling.
6. Select Tools > Cascade Pro > CREATE CINEMATIC WATERFALL.
7. In the Hierarchy, select CascadePro_Cinematic_Waterfall. Press F to frame.
8. View it from the FRONT (+Z direction, facing -Z) and press Play.
9. Use the Move tool (W) to place it in your level. Impact pool is near y=0; the crest is about y=8.

If you need something cheaper to render instead, choose:
    Tools > Cascade Pro > Create LIGHTWEIGHT waterfall.

WHAT'S DIFFERENT
----------------
* Approximately 8.1m waterfall with several staggered, independently animated falling-water layers.
* Animated vertical water fibers, refractive-looking simulated specular highlights and surface normals.
* Irregular breaking foam flowing down the water surface, especially near the lower impact zone.
* Fine streaming rivulets, translucent spray veils, curved upper rock lip and incoming stream.
* Animated deep-water plunge pool plus overlapping moving foam rings.
* Much denser subdivided geological rock meshes with weathering, wet basalt albedo and normal textures.
* Separate fine airborne droplets, drifting low mist, lifted spray, plus a handful of mid-fall mist emitters.
* Native Unity meshes, materials and prefabs saved automatically in Assets/CascadePro/Generated.
* No Blender, FBX, OBJ, Shader Graph, package dependency or runtime MonoBehaviour required.

HOW TO CUSTOMIZE
----------------
The generated prefab Hierarchy has these togglable groups:
  01_Layered_Falling_Water
  02_Crest_And_Overflow
  03_Deep_Pool_And_Whitewater
  04_Optional_Wet_Cliffs
  05_Mist_Spray_Droplets

Already have your own cliffs? Disable 04_Optional_Wet_Cliffs.
Already have a river/pool? Disable 03_Deep_Pool_And_Whitewater and place the impact at the water surface.
Use your scene's light and fog. Mild bloom and a directional key light enhance glints.

The individual material assets live in:
  Assets/CascadePro/Generated/Materials

Tips:
- CP_Falling_Sheet... -> adjust Flow Speed, Foam Intensity, Opacity and Whitewater Color.
- CP_Translucent_Veil... -> adjust Opacity to control how thick the fall appears.
- CP_Deep_Plunge_Pool... -> adjust Impact Foam, Water Tint, Animation Speed.
- CP_Wet_Basalt... -> edit Smoothness, wet rock tint and normal maps.

Use separate materials for different waterfall instances if you want them to look different.
Re-running the builder updates its generated materials/meshes, so make a duplicate of any custom material first.

LIMITATIONS / IMPORTANT
-----------------------
- Built for Unity 6 with URP or Built-in. HDRP has not been implemented.
- Water uses layered procedural shading; it is NOT full Navier-Stokes fluid simulation, physically traced refraction, real caustics, or cinematic VFX-baked photogrammetry.
- Transparency overdraw, particle count and rock triangle count make the CINEMATIC option suited to desktop games, not mobile. Use the LIGHTWEIGHT option for mobiles.
- All waterfall animations run in Play mode via _Time and particles. Unity Scene view may show water sheets statically until animated-preview mode is enabled.
- The generated model has no physical collision by default. Add your own colliders where needed to your level.
- Texture resolution 1024 x 1024 for primary textures, 512 x 512 for droplet/mist sprites.
- Unity was not installed in the asset-building environment, so the final editor import and runtime shader test must be done in your own Unity project.

IF SOMETHING IS PINK/MISSING
---------------------------
1. Open Window > General > Console and read the FIRST red shader compilation error.
2. Confirm your render pipeline: URP or Built-in (not HDRP).
3. If shader assets are missing, reimport the whole package and ensure all boxes are checked.
4. If the Tools menu is missing, fix the first C# compiler error in the Console.
5. Send a screenshot of the first red Console error; don't start manually replacing shader files.

If the look seems too dark, that's intentional for a believable shadowed cliff: give the rock and water angled key lighting, a reflection probe in URP/Built-in, and check camera exposure. Realistic waterfalls are strongly affected by environment lighting.
