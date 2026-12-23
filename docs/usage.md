# Unity stylized model tool

Use Unity 6000.3 with URP 17.3 and Render Graph. In Package Manager, choose **Install package from tarball** and select the release archive, or use **Install package from disk** with the package.json inside Assets/VRLStylized in a separate checkout. Keep one copy of the toolkit in a project. Install a glTF importer separately if needed.

Open **Tools > VRL > Stylized Model**. Pin a character with **Use selected model**. The header keeps the target and material visible while switching tabs. Search for a tool by name or keyword, then click the result to open it. Use **Pin** in results to build a **Favorites** list. Escape returns to the current page. **Reset** clears navigation filters and returns to Setup without changing assets or favorites.

- **Setup** checks URP and model compatibility. Apply Toon to a scene character, compare the original, or use **Additional Tools > Create Toon demo**. Conversion includes inactive children, MeshRenderers and SkinnedMeshRenderers.
- **Material** edits the selected shared material. **Character** handles socket regions, face calibration, bangs and animation-driven outlines.
- **Lighting** controls scene lights. **Rendering** includes debug views and shared renderer settings. Use **Renderer effects** to isolate a group or select **All effects**.
- **Performance** estimates resource costs and previews quality changes. **Presets** holds character mappings, material styles and batch actions.

The window lists the selected model's distinct Toon materials in a dropdown. It also supports selecting Toon material assets directly. Edit base texture/color, shadow tint, light threshold, band softness, ambient fill, highlights, alpha clipping and culling. Changes support Undo and affect every object sharing that material. Change light rotation/position/intensity in the scene to inspect bands, highlights and realtime shadows. Save the scene to retain assignments and original-material backup records. **Restore original materials** and Undo restore assignments; generated material assets remain available. Repeated Apply does not overwrite backup records. Source assets and animation data are not changed.

Use **Target model** for any scene model or imported model/prefab asset. For an asset, click **Add target model to scene**, then **Apply Toon to selected models**. Scene objects can be styled immediately. **Use selected model** pins the current selection; **Clear target** returns to selection-following behavior. A pinned target takes precedence for all material/outline operations, including preset application, comparison and restoration. Source assets are never styled directly. No fixed filename or model path is required. The old final.glb-specific button was removed; the existing sample asset remains optional.

For Blender models, place `.blend` in Assets and let Unity convert it using a locally installed Blender, or export FBX/GLB from Blender. Assign the resulting imported model asset to Target model after successful import. FBX uses Unity's importer; GLB uses the installed glTFast importer. Blender procedural shader graphs are not reproduced by this material tool; bake/export textures separately. Instantiation preserves the imported animation setup but does not construct an Animator controller. Animated widths still require a readable skinned mesh. Actual `.blend` conversion has not been tested in this project.

First release supports opaque and alpha-clipped base textures, color, UV scale/offset and culling. Transparent slots are skipped; normal/metallic/emission maps, baked lighting, motion vectors and SSAO depth normals are not yet implemented. Use URP Forward/Forward+ with per-pixel additional lights. This is a Toon shader, not a PBR material replacement. Shadows must also be enabled in the URP asset and on the light/renderer. Existing scene lights contribute to the demo.

**Tools > VRL > Validate Toon shader** checks conversion and compiles representative shader variants. Batch entry point: `VRL.Stylized.StylizedValidation.Run`.

## Material comparison and presets

The model tool now includes **Original material / Toon / Cool/warm** comparison buttons. Original view keeps backup records and generated materials; switching back retains edited parameters. **Restore originals and end comparison** restores assignments and removes backup records. Style buttons affect all converted materials under selected scene models. While viewing originals, controls still edit the stored stylized materials. Shared material assets affect all their users.

Choose **Material style > Cool/warm** to expose cool/warm colors. The colors modulate textured diffuse lighting, with scene-light color, attenuation and shadows retained. Threshold and softness control the transition; each style retains its dedicated palette, while lighting/highlight controls are shared.

**Save current material as new preset** creates an editor ScriptableObject asset. Select it in the preset field, then apply to the current material or all selected stylized materials. Version 1 stores style, palettes, threshold, softness, ambient and highlights; texture, base tint, UVs, clipping, culling and original-material records are excluded. Applying supports Undo; saving does not overwrite existing assets. Use Unity's scene/project save commands after editing.

## Graphic Toon and outlines

Use **Apply Graphic Toon look to selected materials** for colored shadow bands, texture color simplification and rim lighting.

Click **Enable VRL Rendering in URP** once, then set **Outline width (pixels)** to 2 for a clear initial check. The custom `VRL Screen Outline` feature records visible stylized surfaces in a mask and expands their screen-space silhouette. Width/color remain per material and are included in presets. Zero-width stylized surfaces still mask their interior. Opaque scene depth prevents hidden model surfaces from contributing and rejects expansion onto nearer foreground geometry. Alpha-blended surfaces are excluded; alpha-clipped surfaces use their base texture cutoff.

On editor reload, an enabled legacy `VRL Outline` Render Objects feature is migrated automatically: it is disabled and the new screen outline is installed. Other renderer features remain intact. Alternate Quality pipeline assets need separate setup. This implementation requires Unity 6 URP Render Graph mode. It does not use hull extrusion or stencil bit reservations. Screen-space dilation uses five rings of eight samples; cost scales with camera resolution, and subpixel widths can be unstable. It draws outer silhouettes rather than internal facial/material detail lines. Transparent foreground occlusion follows transparent rendering order.

C# runtime and editor integration compiled against installed Unity/URP assemblies. Actual mask/composite output, MSAA and camera configuration still require visual verification in Unity.

## Animation-driven widths

Select the character root and click **Enable animation-driven outlines on selected models**. This adds `DeformationOutline` to readable SkinnedMeshRenderers, enables the screen outline feature, sets material **Deformation influence** to 1 and gives zero-width materials a 2-pixel starting width. It does not create an Animator controller or start animation. Play an existing animation to evaluate the effect.

The CPU prototype samples `BakeMesh(false)` at 30 Hz, compares local edge lengths to source mesh edges, averages length-weighted log stretch at vertices, and smooths the signed signal. A point-sampled float texture indexed by vertex ID supplies the signal to the mask pass. Positive stretch widens the line; compression narrows it. Rigid motion and renderer transform scale do not change the local edge-length measure. Morph targets also influence the measure. This is a surface-strain approximation, not a physical pressure solver, and only changes outer silhouettes supported by the screen outline.

Material controls: **Deformation influence**, **Minimum dynamic width**, **Maximum dynamic width** (0–5 render pixels). Component controls: sensitivity, smoothing and updates per second. Width limits and influence are saved in presets; per-renderer sampling components are scene configuration. Disable the component or set influence to zero to return to static widths. For a custom neutral pose, use the component context menu **Capture current pose as reference**; this reference lasts for the current session and resets on reload/re-enable. Defaults use the source mesh reference pose.

No mesh asset, bone transform or animation clip is modified. The component uses temporary baked meshes/textures and per-slot material property blocks; these disable SRP batching for affected renderers. Other scripts updating those same property block slots must preserve the strain texture/size entries. CPU skin baking, topology traversal and texture upload have a per-character cost, so use this for prototype validation before implementing a GPU production path. Read/Write-disabled meshes are skipped. Actual animated rendering remains to be verified in Unity; C# compilation and independent rigid/stretch/compression math checks passed.

## Toon light ramps

In **Tools > VRL > Stylized Model**, choose a converted material with **Material style** set to **Toon**. Open **Material > Shadows & Boundary > Custom Toon Ramp Editor**. Click **New Ramp** and save the asset. New presets include a 512 × 1 sRGB texture. Set **Ramp strength** to 1 and use the Final rendering view to see the colors.

1. Double-click the strip to insert a stop. Drag the handles below the strip, or use **Previous** and **Next** to reach closely spaced stops. Endpoints keep their positions. Select an interior stop to remove it.
2. Choose **Color** and the **Incoming edge** from the preceding stop. **Hard** switches at the stop. **Linear** blends evenly. **Smooth** eases at both ends. **Softness** controls how much of the preceding interval blends, ending at this stop. A value of 0.25 blends only the last quarter. Any hard edge enables point filtering for the whole texture.
3. For a narrow warm transition, add a peach stop just before the light color. Select the transition stop and click **Set Ramp Boundary to Stop** to align the material boundary used for the terminator and face sampling. The actual shadow shape still depends on the light and face settings.
4. **Save Ramp** writes the preset and its texture. Assign the same asset through **Ramp preset** on another Toon material, or edit the asset directly in the Inspector. Shared edits update all users. Choose **Make Unique** before changing a single material. Save the project to persist material assignments.

Older ramps retain the original gradient editor. **Copy to Nodes** creates a separate approximation, so check the result for fixed or perceptual gradients. Imported textures remain usable through **Ramp texture**.

The main directional light samples left to right from backlit to frontlit, with perpendicular surfaces at the midpoint. Cast shadows shift the sample toward the left endpoint. Strength 0 uses the original Toon diffuse shading and 1 replaces it completely. Highlights, ambient, additional lights and Cool/Warm shading keep their existing behavior. External horizontal textures should use Clamp. Presets reference the ramp texture and store strength while preserving the model base map.

## MatCap

Select a Toon or Cool/Warm material in **Tools > VRL > Stylized Model**. Under **MatCap**, pick **Pearl**, **Steel** or **Satin** to generate and assign a reusable linear texture in Assets/VRLStylized/Generated. Alternatively assign a square MatCap texture. Sample buttons enable the effect and keep your blend settings. Undo restores the material assignment and leaves generated assets available.

Try Satin with Add at 0.3 for a warm highlight, Steel with Replace at 0.8 for reflective metal, or Pearl with Multiply at 0.5 for soft color modulation. Rotation turns the pattern around the view axis. View-space normals drive the lookup. This is a camera-relative effect, independent of scene reflections. Replace at full strength hides scene lighting where the mask is white.

The optional mask uses the red channel and base texture UV scale/offset. Import data masks with sRGB disabled. Black preserves the original shading and white applies the chosen intensity. Presets carry the MatCap texture, tint, rotation, intensity, enable state and blend mode, preserving each target's mask. Existing materials default to disabled.

## Model Compatibility Checker

Select the character root in the scene and open **Setup > Model Compatibility Checker > Scan Current Model**. You can scan before converting materials. **Ping** locates a reported renderer, material or bone. Review errors first, then warnings and notes. Scan again after changing meshes or assignments.

The check covers mesh presence, UV0, normals, tangents, skin bindings, head candidates, material slots, shared materials and shader support. Head detection uses humanoid data, calibrated face frames or bone name hints. Verify candidates before calibration. The scan reads the active slots, so Original comparison can show different results from Toon.

**Sample UV overlap** tests repeated base UVs on a 128 × 128 grid per shared material. Mirrored islands and intentional tiling can trigger warnings. Small overlaps can be missed. A budget limits work on dense meshes and incomplete scans are flagged. No importer settings or mesh assets are changed.

## Character Preset Manager

1. Choose the source character root and switch to its Toon materials. Open **Presets > Character Preset Manager**. Check **Target role** for each active Toon material. The starting roles use enabled shading features and material or mesh names.
2. Click **Save New Character Preset**. The asset stores one appearance preset per active Toon material, including outline settings and references to ramps and MatCaps. Texture references must travel with the preset. Base textures, base tint, UV masks, mesh data, eye regions and head calibration stay on the target.
3. Choose the destination character, assign the saved **Character preset** and review **Apply from**. Matching uses asset identity within a role, then a unique name within that role, then a unique non-Other role. Unresolved slots default to **Skip**. You can map multiple targets to one source. Changing a role rematches that row. **Auto Match Again** resets all manual choices.
4. Click **Apply Preset**. This edits the mapped material assets and all their users. The source hair shading toggle travels with its style. Use Undo to revert the batch. To keep independently styled characters, give them separate material assets.

**Include scene lighting** saves or applies the selected directional light rotation, color, intensity, shadow strength and VRL fill/rim rig. Applying can add or disable the controller. **Include shared URP effects** transfers VRL outline, screen rim, hair transparency, contact shadow, bloom and grading settings on the chosen renderer. These options affect other characters and default to off. Enable each option when saving and again when applying. Project layer assignments, debugging modes and camera settings stay local.

## Shader Performance Analyzer

Select the character root in the scene, open **Performance > Shader Performance Analyzer** and click **Analyze Current Model**. Use Final view when comparing results on a device. Scan again after changing settings. Click a material or texture name to locate it in the project.

- The scan counts active, enabled renderers under the selection. It includes enabled LOD alternatives without checking visibility. Material slots and triangle submissions describe one base draw per assigned slot before batching, culling, shadows or additional passes. Use Unity's Frame Debugger to check actual draw calls.
- **Materials and enabled features** lists configured effects. Dynamic hair masks add camera-dependent work. Similar material properties and matching image hashes are candidates for inspection, not automatic merge decisions.
- **Textures by estimated size** counts unique assigned texture objects, including maps assigned to disabled effects. The estimate uses the current graphics format and mip chain. It excludes CPU copies, driver overhead and temporary effect buffers. Streaming, platform overrides and runtime residency can change actual usage.
- For mobile, review the largest maps, compression and unnecessary CPU copies first. Keep Read/Write when a tool depends on it. Measure frame time and GPU memory on target hardware with Unity Profiler.

## Shader Feature Optimization

Open **Performance > Shader Feature Optimization** and review the list before choosing **Apply Previewed Changes**. Changes affect all users of the selected materials. Save a character preset before making persistent changes. Undo reverts the last batch. These are authoring controls, not automatic build target switches.

| Tier | Toon material changes | Optional shared renderer changes |
| --- | --- | --- |
| Standard | Disable hair flow | Disable contact shadows and normal smoothing |
| Mobile | Standard plus disable hair ring, MatCap, cloth reflection, skin scattering and stylized specular | Standard plus disable bloom, screen rim, hair transparency, grading and inner outlines |
| High Quality | Restore values tracked by this window for the current targets | Include the same renderer to restore its tracked settings |

The tool keeps the last pre-reduction values in the editor window. Closing the window can discard this history. Re-enabling an effect manually takes precedence over restoration. **Include shared URP effects** affects every camera on that renderer. **Sync Alpha Clip** independently aligns the local alpha-test keyword to the material toggle and can change cutout visibility. Undo restores the previous keyword. Other Toon effects use shader parameters. Reducing features does not strip shader variants or unload textures. Check the result visually and profile the device.

## Rendering Debug View

Open **Tools > VRL > Stylized Model > Rendering** and choose **View** at the top. Inspect all VRL Toon surfaces in Scene or Game. Switch tabs to adjust materials or lighting with the preview active. Click **Return to Final** on any tab or close the window to restore the previous rendering settings. The preview uses editor shader globals and leaves material assets unchanged.

| View | What to look for |
| --- | --- |
| Base Color | Base texture and tint before lighting and color simplification |
| World Normal | Edited world normals encoded as RGB. Look for abrupt seams |
| Shadow | Main light band with paint and face adjustments. White indicates light |
| Face SDF | Directional face band inside the face mask, before shared body shading |
| Specular | Stylized specular, hair highlights and cloth reflection, excluding MatCap and standard specular |
| Rim Light | Material and lighting controller rim, excluding the screen space pass |
| UV Checker | Adjust Tiles to inspect base UV stretching and seams |
| Emission | Surface radiance before bloom |
| Shadow Overlap | Red shows facial shadow and green shows fringe. Yellow marks overlap. |
| Hair Shadow | Bangs shadow weight before socket compositing. White indicates stronger shadow |
| Shadow Mask | Effective paint adjustment. Gray is neutral, black darkens and white lightens |

VRL renderer passes pause while debugging, including outlines, contact shadow, hair transparency, bloom, grading and depth of field. Other camera effects can still change displayed colors. Inactive effects can produce a black preview. **Final** restores any previously selected material or inner outline preview.

## Inner outlines

In Tools > VRL > Stylized Model, enable outlines in the active URP renderers, then check **Inner outline** for the renderer your camera uses. This opt-in setting applies to all visible Toon surfaces on that renderer, including Cool/Warm. It is independent of material presets, outer width and animation. Save Project to persist renderer settings.

Start at radius 1, both sensitivities 0.5 and opacity 0.75. Depth Edges isolates changes in relative eye depth on the nearer side. Normal Edges highlights changes in mesh normals. Combined Edges shows their maximum. Debug modes replace stylized surfaces with a grayscale view and hide outer lines. Return to Final before saving. Set either sensitivity to zero to disable that signal.

An additional render pass draws visible opaque and alpha-clipped Toon normals to a signed floating-point buffer. A four-tap filter compares opposing depths to reduce lines on sloping surfaces, rejecting uncovered neighbors. Smooth thresholds soften transitions. Radius is a sampling distance in render pixels, so opposing normal edges may span twice the radius. Thin features, distant surfaces and MSAA boundaries can still flicker. No temporal filtering is applied. The extra passes are skipped when disabled.

## Eye socket lighting

Choose the socket material in the header and open **Character > Eye Socket Lighting**. Leave Socket fill at zero for painted eyes. Socket UV regions define two atlas islands by center and half size. The same shadow color and strength apply to the upper lid and a soft patch behind the pupil. Shadow line height sets a horizontal boundary in socket UV space from bottom (0) to top (1). The upper half is shaded at 0.5. Shadow Line Softness controls the transition width as a fraction of socket height. Zero keeps a hard edge. Pupil shadow size and softness control only the circular patch. Pupil shadow X and Y are offsets in units of the socket half size. Rotate the URP main directional light to update both shadows. Lid Light Influence controls tilt and height relative to the rest line. Pupil Light Influence shifts the projected patch away from the light relative to its X/Y offsets. Set both to zero for static shading. The socket islands must run from inner to outer corner in U. The shader uses the calibrated head frame when available, otherwise the material face axes. Eye gaze is not tracked. Set pupil shadow size to zero for lid shading alone, or set shadow strength to zero for a flat fill. Changes belong to the socket material and are independent of style presets.

## Face SDF shading

Select the character root in a neutral pose. In **Tools > VRL > Stylized Model**, choose the face material in **Material to edit**, then expand **Character > Face shading** and choose **Face mesh**. For an atlas with two configured eye sockets, click **Calibrate from eye sockets** on the matching skinned renderer. Alternatively, assign Eye A and Eye B to eye bones or markers and click **Calibrate from eye anchors**. This works without eye UVs on static and skinned faces. The tool suggests Humanoid bones when available. For other rigs, choose a Head anchor and an Up reference under the same scene root. Calibration adds or updates FaceFrame on the chosen renderer. Check the tracked head and adjust the component center, forward, right, width and height if needed. The green axis of Up reference should point up. Swap the two eye markers if the projection faces backwards. Save the scene to retain calibration.

Choose **Generate and assign Face SDF** to save a linear 256 x 256 texture and enable the effect. The curve runs from chin to forehead along X. Its Y value places the side-light boundary across the face. Each texel stores signed distance to the piecewise linear curve, with the lit side above 0.5. Regenerate after editing. Imported SDF textures should have sRGB disabled and brighter values on the right. Existing textures are preserved when generating a new one.

Rotate the main directional light in both yaw and pitch. Vertical Light Influence defaults to 1. Side lighting uses the authored SDF, diagonal lighting tilts its boundary, and overhead lighting shades the lower face. Set the slider to 0 to restore the horizontal-only light response. No texture regeneration is needed. Shadow strength blends the face response with the original shading. Positive offset expands the lit side. Softness widens the transition. The socket fill still composites last. Face settings stay local to the material when applying a style preset. The projected area fades near its edges and behind the face plane. It is an approximation and can include nearby geometry sharing that material. Head tracking uses a per-slot material property block and can affect SRP batching.

For a dedicated face material without two configured socket regions, the fallback uses base UVs and object-local forward and right vectors. Shared or mirrored atlas UVs require the head frame. Disabling the frame on a configured two-socket atlas restores ordinary shading.

**Match material shadows** defaults to on. In Toon mode, the face samples the material ramp across the SDF transition. Shadow ramp position sets the dark endpoint, Ramp boundary sets the midpoint, and the bright endpoint is the right edge. Keep the dark endpoint below the midpoint. Lower values move toward the dark end. Without a ramp the face uses the material shadow tint and cel strength. Cool/Warm uses the cool color. Turn matching off to use the independent face shadow color.
Clean Face Lighting is on by default when Face SDF is active. Inside the calibrated face mask, the SDF alone separates the light and shadow colors. Shadow strength controls contrast. Main light color and uniform ambient fill remain, while cast shadows, MatCap, standard highlights, rim and additional lighting are excluded. Socket shading and screen outlines remain independent. Turn it off to restore layered lighting.

## Light / Shadow Boundary

In Stylized Model, select a material and increase **Line width (px)** from zero. Try 2 px, opacity 0.65 and softness 0.35. This colored band follows the main light threshold or the face SDF transition. For a ramp, place **Ramp boundary** at the middle of the gradient transition (0.52 for the sample). It follows shading on the surface independently of screen outlines. Socket lighting remains on top.

Width is estimated from screen derivatives. Subpixel widths reduce opacity. Abrupt cast shadows and discontinuous normals can limit visible thickness. These settings are saved with style presets.

## Body shading

Auto uses clean lighting outside the face region when Clean Face Lighting is on and both socket regions are configured. Match Face forces this on the current material, including separate skin materials. Original keeps standard lighting. The selected material provides the palette, ramp, face shadow strength and boundary settings. Separate materials do not automatically copy colors from another asset.

Light threshold positions the boundary on the body. Body Shadow Softness adjusts its transition independently of the face SDF. Matched surfaces use the main light direction and interpolated normals, excluding cast shadows, additional lights, MatCap and rim highlights. The inner outline pass remains independent. The body mode and softness are material-specific.

## Hair Shading

In Tools > VRL > Stylized Model, select a hair material under Material to edit. Expand **Hair Shading** and turn on **Enable Hair Shading**. Rotate the main directional light and orbit the Scene view. The band replaces standard specular highlights and responds to the main light, its shadows and the camera. MatCap remains independent. Reduce MatCap intensity if the hair looks too bright.

Start with local strand direction (0, 1, 0), strength 0.55, width 0.11 and softness 0.035. The direction is projected onto the surface and fades where it is parallel to the normal. This approximation requires no mesh tangents and does not follow individual animated strands. Highlight Position slides the band. Set Highlight Breakup to zero for a continuous band or increase it for UV-based variation. A linear red-channel mask uses the base map UVs. White allows highlights and black removes them. Secondary Strength zero hides the narrower band.

Presets saved from enabled hair materials transfer highlight colors and band parameters to other enabled hair materials. Enable state, strand direction and mask remain local to each material.

### Flow Map and Ring Highlight

1. Select a hair material, enable Hair Shading and start with a nonzero local axis. Orbit the camera with the main light facing the hair.
2. Click **Create and Assign Wavy Flow Sample** and save the suggested asset. Compare Flow Influence 0 and 1. For custom maps, use Default texture type, disable sRGB and encode UV direction as RG = 0.5 + 0.5 * direction. Right is (1, 0.5), up is (0.5, 1), and neutral gray falls back to the local axis. Flow uses mesh UVs and drives the main and secondary bands. The sample illustrates direction changes and is not fitted to a particular hairstyle.
3. Set Ring Strength to 0.45 and Highlight Strength to zero to isolate the ring. Adjust Ring Height, Width and Softness, then restore the strand highlights. Ring Motion changes how far the band shifts with the light and camera. The ring follows surface normal angles around the local strand axis. Flat hair cards may show a patch rather than a continuous arc.
4. Use the shared red-channel mask to remove all three highlights where needed. Hair presets include ring settings. Flow map and influence stay with the target material.

### Bangs Shadow

**Dynamic Hair Shadow** — Select the character root and face material. Open **Character > Face shading** and calibrate the head frame once. Under **Bangs Shadow > Dynamic**, choose the fringe material, check **Source meshes**, then click **Bind Dynamic Hair**. This enables shadowing and stores the renderer references on the face frame. Rebind after replacing meshes or changing the hair material. Save the scene or prefab to retain the binding.

Move the fringe or play a bone animation in Game view. Rotate the main directional light and adjust **Light Travel**, **Vertical Drop**, **Shadow Strength**, **Shadow Tint** and **Edge Softness**. Dynamic mode renders a 512 × 512 silhouette for each active frame and eligible Game or Scene camera. It follows mesh deformation and projects onto the head plane. Source slots sharing the selected material contribute together. Standard base texture alpha clipping is supported. Custom vertex shader motion and arbitrary transparency shaders are outside this pass.

**Baked mode**

Select the whole character, choose the face material and open Face shading. Calibrate using eye anchors or socket UVs. Expand Bangs Shadow and choose the hair material on skinned or readable static meshes. Select the entire character root to include sibling meshes. Check Source meshes for hair geometry. If the mask shows eyelashes, choose the hair material and bake again. Bake and Assign Bangs Mask saves a new 512 x 512 linear mask. Baking uses the current pose and the geometry in front of the eye plane. It does not sample alpha cutouts. A custom linear mask can be assigned instead (white casts shadow). Use mipmaps for adjustable edge softness.

Rotate the main directional light to move the projection. Adjust Light Travel for the displacement and Vertical Drop to reveal the tips below the bangs. The effect fades for backlighting and is applied before socket lighting. The material retains its own mask when applying presets. Head movement follows FaceFrame. Use Dynamic to follow animated strands. Switch back to Baked to reuse the saved mask.

### Shadow Blending

Choose the face material and open **Character > Face shading > Bangs Shadow > Shadow Blending**. Enable Face SDF and use a calibrated head with either a baked mask or Dynamic Hair. Start with **Unified Shadow** for a single face palette.

| Mode | Effect |
| --- | --- |
| Multiply | Original behavior. Tint multiplies the finished shading, darkening overlap. |
| Min | Estimates the darker multiplier per RGB channel from the face shadow swatch and fringe tint. It reduces repeated attenuation. Custom ramps and extra lighting can change the final color. |
| Unified Shadow | Combines the two masks before the face palette, ramp and grading. The stronger mask wins. Fallback Tint applies outside the face and as Face Strength fades. |
| Artistic Blend | Set Overlap Protection to 0 for Multiply, 1 for Min or an intermediate value. |

Use **Rendering > Rendering Debug View > Shadow Overlap** to inspect the masks, then return to Final. In **Setup > Open Before / After**, choose Shadow Comparison, freeze a pose and sweep the key light across the nose. The right side uses the selected blend. Material and character presets store the mode and protection without replacing the hairstyle binding.

## Screen Space Rim Light

Open Tools > VRL > Stylized Model. If the renderer controls are missing, click **Enable VRL Rendering in URP**. Enable **Screen Space Rim Light** for the renderer used by the camera. No model selection is required. Save Project to persist the renderer settings. This option defaults to off and is independent of Inner Outline and each material's Fresnel rim. Set material Rim strength to zero to compare the screen effect alone.

Start with Width 3 render pixels, Intensity 0.65, Softness 0.6 and Silhouette Only on. Main Light uses the projected main light direction with the chosen HDR color. Frontal or rear lighting approaches an all-around rim. Manual uses a screen angle in degrees (0 right, 90 up). All Sides ignores light direction. Disable Silhouette Only to include overlapping Toon surfaces. Raise Depth Threshold to suppress shallow depth breaks. A threshold of 0.015 starts the fade at 1.5 percent of the center pixel's eye depth.

For a visibility check, use All Sides, a vivid magenta color, Width 8, Intensity 1.74 and Silhouette Only. Toggle the checkbox while watching the outside of the hair and shoulders in Game view. Switch to Manual and compare 0 and 180 degrees. Verify the values on the active renderer after refreshing Unity.

The tinted rim pass reuses the visible Toon outline mask and URP camera depth before transparents. It lights the inside of visible edges, including alpha-clipped contours. A zero outer outline width is supported. Inner Outline debug views hide the rim until Debug View returns to Final. The effect uses eight directions and four radial samples. Thin geometry, MSAA resolves and reduced render scale can affect the result. Width is measured before upscaling. No scene shadow attenuation or transparent depth is sampled.
## Stylized Specular

In Tools > VRL > Stylized Model, choose a Toon material and enable Stylized Specular above MatCap. Start with Metal on a curved surface. Rotate the main Directional Light or orbit the camera to move the highlight. Increase Size to widen it and Edge Softness to blur its boundary. Skin and Fabric give softer, weaker highlights. These buttons change tint, intensity, size and softness only.

The optional red-channel mask uses the base UVs. White permits highlights and black blocks them. Style presets leave this texture on the target material. Hair Shading takes priority. Stylized Specular replaces standard highlights with one main-light highlight, including on matched skin. Disable it to restore the original per-light highlights.

## Emission and Stylized Bloom

Choose a Toon material in the header and open **Material > Emission**. Enable Emission, choose an HDR color and start at intensity 2. An empty map lights the entire surface. An RGB map uses the base texture UVs, with black blocking emission and white passing the full color. Emission adds visible surface color without lighting nearby geometry. Presets copy the emission settings and keep the target map.

Open **Rendering** and enable **Stylized Bloom** for the camera renderer. If missing, click **Enable VRL Rendering in URP**. Use Final for the inner outline debug view. Try Threshold 0.5, Intensity 0.8, Radius 16 and Softness 0.5. Radius controls blur extent in render pixels. Softness eases the brightness cutoff. Bloom Tint colors the halo.

Keep **Emission Only** on for selective glow. Bloom Contribution scales each material before the threshold. Zero preserves self-lighting without feeding the halo. With Emission Only off, the filter reads the full opaque scene and sky before transparents, including white surfaces and screen rim light. This mode ignores per-material contribution. Disable any separate Volume Bloom when comparing. Both new features default to off.

## Stylized Color Grading

Open **Tools > VRL > Stylized Model > Rendering**. If needed, click **Enable VRL Rendering in URP**. Enable **Stylized Color Grading** for the camera renderer. Try **Night** and toggle **Character Only** in Game view. Use **Final** in Inner Outline debug settings. Save Project to keep renderer settings.

Character Only defaults to all visible opaque and alpha-clipped VRL Toon surfaces, independent of the model picker and outline width. To isolate one character, assign a dedicated Unity layer to its mesh objects and choose that layer in **Character Layers**. Other Toon props on that layer also qualify. The camera must include the layer. The background, outer ink and glow beyond the silhouette remain unchanged. With Character Only off, the effect includes the opaque scene and sky. Grading runs after VRL bloom and before transparent objects, UI overlays and subsequent URP post-processing.

Neutral resets the look while keeping scope and layer choices. Anime increases contrast and saturation. Pastel softens contrast. Sunset warms the highlights. Night cools and dims the scene. Cinematic pairs cool shadows with warmer highlights. Strength blends the look with the source. Exposure uses stops. Temperature and Tint shift the white balance. The three HDR colors multiply shadows, midtones and highlights. Increase Color Balance to extend the shadow tint into brighter areas.

## Stylized Lighting Controller

Open **Tools > VRL > Stylized Model > Lighting**. Use **Find Scene Main Light** to prefer the active Sun Source or find the brightest enabled directional light. If none exists, create a directional key. With multiple lights, assign the intended Sun Source in the Lighting window first. Click **Add Lighting Controller** once on the key and save the scene. The controller stores its current color, intensity, shadow strength and local rotation.

**Key Light** edits the actual scene light. Rotate Yaw and Elevation to move main-light shading, calibrated face and bangs shadows, and the screen rim in Main Light mode. **Studio**, **Daylight**, **Sunset** and **Night** change the key and enable the two Toon lights. These directions use world space. Adjust Yaw for the orientation of the model. Ctrl+Z undoes the last edit.

**Fill Light** adds soft diffuse color, weighted toward darker surfaces. **Rim Light** adds a directional highlight near grazing angles. The two accents use yaw offsets from the key and independent elevations. Rim Width follows surface normals. For a pixel-width silhouette, use Rendering > Screen Space Rim Light. Toon accents affect all VRL Toon surfaces, including clean face shading, before the bangs and socket layers. They do not cast extra shadows or illuminate ordinary materials.

To return to the initial look, click **Restore Original Key** and turn off **Enable Fill and Rim**. Removing or disabling the controller alone leaves scene light edits intact. For a newly created key, delete the key object if you no longer need it.

## Contact Shadow

In **Tools > VRL > Stylized Model > Rendering**, enable **Contact Shadow** on the camera renderer. If the controls are missing, use **Enable VRL Rendering in URP**. Select Final in Inner Outline debug settings. Use an active main Directional Light at an angle. Compare a collar against the neck or a sleeve against the torso as you rotate the key in Lighting.

Start with Strength 0.42, Ray Length 0.045, Depth Range 0.065, Depth Bias 0.0015 and Softness 0.8 for a human-scale model. Ray Length controls how far to trace toward the light. Depth Range rejects large separations along the view axis. Both use world units. Scale them with the model. Increase Depth Bias to reduce false shading and keep it below Depth Range. Softness fades the end of the trace. White Shadow Tint leaves the surface unchanged.

**Protect Face & Sockets** excludes active Face SDF and filled socket regions from receiving contact shading. For painted eyes or other materials, set **Material > Shadows & Boundary > Contact Shadow Receive** to zero. This preserves shadow casting.

This optional screen-space effect uses visible opaque and alpha-clipped VRL Toon surfaces only. It runs before outlines, bloom and grading. Off-screen, fully hidden and transparent casters are unavailable. Nearly frontal lighting produces little lateral offset. Use regular scene shadows for longer distances.

## Cloth Shading

Select a garment in **Material to edit**. Open **Material > Cloth Shading**, enable it, then try Cotton for a subdued broad reflection, Silk for a stretched highlight, or Velvet for stronger grazing sheen. The buttons preserve Fiber Tint, Fiber Angle and the mask. Rotate the directional key and orbit the camera to inspect folds. For a clear comparison, temporarily lower MatCap and rim intensity.

Edge Sheen increases reflection near grazing angles. Surface Reflection controls the central highlight. Roughness widens both responses. Anisotropy stretches the surface highlight along the mesh UV direction. Compare Fiber Angle at 0 and 90 degrees on Silk. Missing or collapsed UVs fall back to round reflections. No tangent stream is required.

Cloth uses the main light. Hair Shading takes priority. The optional Cloth Mask uses the red channel on the base UVs. White or no mask replaces standard or stylized highlights with cloth. Black retains the original response. Gray blends them. Style presets capture the cloth settings while retaining the target mask. Cloth changes shading only and does not simulate fabric motion.

## Depth of Field

Open **Tools > VRL > Stylized Model > Rendering > Depth of Field**. Enable VRL Rendering in URP if the renderer feature is missing. Pick a scene camera and click **Add Depth of Field to Camera**. Inspect the result in Game view. Disable other Volume depth of field overrides to avoid applying blur twice. Save the scene to keep the camera component.

Pin the character root in **Target model**, then click **Focus on Character**. The tool prefers calibrated eye centers, then a Humanoid or named head bone, then the center of the selected renderers. Assign any scene transform as **Focus Target** for custom rigs. Local Offset is in target space. Depth is measured along the camera forward axis. **Lock Distance** switches to a fixed distance from the camera.

Use **Preview Focus** to inspect the sharp zone in green, foreground blur in orange and background blur in blue. Turn preview off for the final image. Sharp Range is the full width of the sharp depth interval. Near and Far Transition set the distance to full blur on each side. Set Foreground Blur to zero for background-only blur. Blur Radius is in render pixels.

This camera effect uses a separable depth-aware blur before URP post-processing. It relies on camera depth. Transparent objects without depth writes can inherit blur from the background. Screen-space overlay UI stays sharp. Disable the component to skip both passes.

## Smooth Normal Outline

In **Tools > VRL > Stylized Model > Rendering**, enable **Inner Outline** for the camera renderer. Set **Debug View** to **Normal Edges** and compare **Smooth Normal Outline** off and on. Return to **Final** to see the artwork. Try Normal Sensitivity 0.5 and inner Radius 1 pixel for the first check.

The filter operates on the visible Toon normal buffer before inner edge detection. It leaves mesh data, lighting normals, outer silhouettes and depth edges untouched. No readable mesh, spare UV channel or baking is required. The setting is renderer-wide. A UV seam with continuous normals needs no smoothing.

Start with Strength 1, Smooth Radius 3 render pixels, Max Angle 65 degrees and Depth Limit 0.015. Raise the radius for thicker inner lines. Lower Max Angle to retain sharp creases or raise it to smooth larger splits. Depth Limit is a fraction of eye depth. Lower it to avoid smoothing between overlapping parts. Nearby surfaces at similar depths and angles may still blend, and the result depends on screen scale.

## Shadow Mask and Normal Editing

Choose a Toon material in **Material to edit**. Under **Material**, use **Material Preview** to view the signed shadow adjustment, world-space edited normals or the normal mask. Return to **Final** before saving or switching materials. The preview is a material setting and can be affected by camera effects.

Both tools use the red channel on the base UVs. Assign a texture with sRGB off or click **Create and Assign Linear PNG** to create a new 1024 x 1024 uncompressed linear mask. Paint it in an external image editor and save over the PNG to refresh it in Unity. Mirrored or overlapping UVs share the same painted values. Style presets leave these model-specific settings and maps intact.

### Shadow Mask

Darken and Lift start with a white mask. Paint black to push the main-light shading toward shadow or light respectively. Both starts at 50 percent gray (128). Paint darker to add shadow or lighter to lift it. Invert swaps the inputs. Strength scales the adjustment. The Shadow Mask preview shows unchanged areas in gray. The adjustment works with Toon ramps, Match Face and Face SDF. Emission, socket lighting, bangs and contact shadows are separate layers.

### Normal Editing

Direction blends toward a local vector. Ellipsoid derives a smooth normal field from the local center and radii. Cylinder uses a local center and axis. Use **Fit to Mesh Bounds** to initialize a shape from a renderer, then refine its center and radii. For shared materials the same parameters apply to each mesh in its local coordinates. These shapes follow renderer space rather than individual bones. A white or empty mask applies the edit and black protects original normals. Start with Normal Blend 0.3 and rotate the main light. Clean Face SDF retains its independent shadow boundary. Editing affects surface shading and leaves mesh assets, animation and outline normals untouched.

## Live Before / After

Select a converted character root in the Hierarchy, pin it with **Use selected model**, then choose **Setup > Open Before / After**. Dock the comparison beside Scene view. The window keeps that renderer selection while you work. Reopen it from Setup to compare a different model.

**Scene** follows the last Scene camera. Frame the character with F in Scene view and orbit there. **Game** matches the selected game camera pose and framing. Choose the source camera in the window. Both sides use the same view and pose. The preview uses the backed-up original assignments and the stored stylized materials. Other scene objects, lights and shared camera effects remain in both views.

**Post Processing > Match Source** follows the Scene view Effects switch or the selected Game camera. The status shows the preview post-processing switch and color buffer format. HDR uses half-float buffers on supported hardware. **On** and **Off** override URP post-processing in the preview only. VRL renderer features remain independent. For a color check, use **Reset Light**, enable Scene Lighting, return debug views to Final and compare matching camera angles. Scene and Game can use different effects. Camera stacks, temporal anti-aliasing history and HDR display output are excluded.

Drag anywhere in the image or use the slider. **Swap** exchanges the sides, **Vertical / Horizontal** changes the divider direction and **Center** returns to 50%. **Pause View** freezes both images while leaving the divider active. Toggle **Labels** to remove the captions.

This is an Editor preview for Edit and Play modes. It renders twice per refresh, capped at 24 updates per second. Pause or close the window when profiling. A hidden camera renders the two material sets in sequence and restores the previous assignments immediately. Custom camera scripts, overlays and Scene view gizmos are excluded. Mesh renderers without compatible conversion backups remain unchanged. **Restore originals and end comparison** removes the backup records, so close the comparison window instead to retain them.

### Animation Preview Controller

Open **Setup > Open Before / After** in Edit Mode. Expand **Animation Preview Controller**. If the preview is cramped, enlarge the window or collapse the controller while playback continues.

1. Check **Animation Root**. Use the object with the Animator, or the parent that matches the relative paths in a generic clip. Include the face, skeleton and fringe in the selected character.
2. Pick an embedded or controller clip from **Clips**, or drag an AnimationClip from Project to **Animation Clip**. Expand an imported model in Project to find its clips. Use **Refresh** after reimporting.
3. Use **Play Clip**, **Pause Clip**, **Loop** and **Speed** (0.1 to 2 times). Drag the timeline to scrub and pause, or use **Prev Frame** and **Next Frame** at the clip sample rate. The split image still refreshes at up to 24 Hz.
4. Select **Shadow Comparison**. Click **Freeze Pose** to lock the time and continue rotating the preview light. Unlock to resume the prior playback state. **Pause View** holds the entire preview, including the light.
5. **Stop & Return to Scene Pose** removes the preview copy. Changing clips, reopening the comparison, closing the window or switching play modes also releases it.

The controller samples a single clip on a hidden copy. Generic clips require matching bone paths and blend shape names. Humanoid clips need a compatible Humanoid avatar and exposed bones. This preview does not run the character's Animator state machine, scripts, constraints or cloth simulation. In Play Mode, use the normal **Freeze Pose** control to capture the running game.

### Freeze Pose and Shadow Comparison

1. Choose the complete character root, including the hair. In **Character > Face shading**, calibrate the head and enable Face SDF. Enable **Bangs Shadow** and bind dynamic hair or assign a baked mask. Set the material preview and renderer debug view to Final.
2. Open **Setup > Open Before / After**. Frame the face in Scene view or select a stationary source camera. Click **Freeze Pose** during animation to capture the visible meshes. This includes the current skinned geometry and blend shapes. Scene animation continues. Camera motion, shader animation, cloth simulation and unrelated scene objects can still change the image.
3. Select **Shadow Comparison**. Both halves use Toon materials. **Face SDF** suppresses the VRL fringe contribution. **SDF + Bangs** uses the configured shadow. Ordinary scene shadows and other shading remain on both sides. Place the divider over the nose and use **Swap** to inspect the same region.
4. Adjust **Light Yaw** and **Light Elevation** or enable **Auto Light Rotation**. Speed is in degrees per second. Negative values reverse the sweep. The preview uses the scene Sun or the strongest active directional light. **Reset Light** stops the sweep and follows the scene again. Adjustments are temporary during each render.
5. **Pause View** holds the rendered images. Use **Resume** to relight. Toggle **Freeze Pose** off to follow live animation. Reopen the preview after changing bindings, mesh assignments or hairstyle. Closing the window or switching play mode clears the pose.

## UV Region Picker

Select the character root and choose the material containing the eyebrows or sockets. Open **Material > Hair Transparency**, set **Role** to **Feature** and **Feature Source** to **UV Regions**, then click **Open UV Region Picker**. For sockets use **Character > Eye Socket Lighting**.

1. Choose **Region A** or **Region B**. Green marks the active bounds and orange marks the other region. Use **Frame region** for a small existing selection, **Fit** for the whole texture, scroll to zoom and right-drag to pan.
2. Use **Island** to click a separate mesh feature or **Box** to drag around a feature painted on a larger face island. Escape cancels a drag. Each selection updates the material immediately. Use Undo to revert or **Clear** to remove the active bounds.
3. Inspect the result in Scene view. Island selection stores a rectangle, so check for other triangles inside it. Socket shading clips the corners. Use **Refresh** after mesh changes and reopen the picker after changing the target character.

The preview reads UV0 from matching static and skinned submeshes with base map tiling and offset. A mesh filter only changes the preview and counts. Repeated or overlapping UVs still affect every matching surface using that material. Split a wrapped region across A and B where possible. For identical UVs on unrelated surfaces, separate the materials. For intricate eyebrow shapes with distinct UVs, use **Painted Mask**. Without a matching mesh, only manual boxes are available. Geometry previews are limited to 250,000 triangle pieces and 16 tiles per axis per triangle.

## Hair Transparency

Enable **Rendering > Hair Transparency** for the camera renderer. In **Material > Hair Transparency**, set the fringe material to **Bangs**. Set the eyebrow material to **Feature**. Start at Feature Visibility 0.65. This overlays the feature base color and tint only where the nearest visible surface is marked as bangs. It preserves the hair depth and silhouette. The feature uses the original base texture UVs and alpha clipping.

For shared face materials, use Feature Source > UV Regions and enter two brow rectangles (min U, min V, max U, max V), or choose Painted Mask and assign a linear red-channel mask with white eyebrows on black. Empty regions and missing feature masks reveal nothing. Reassign any legacy feature mask in Painted Mask mode. Only choose Dedicated Mesh for a separate brow material. The optional bangs mask restricts the reveal to the front hair. Both masks can be created as black PNGs and painted externally.

Maximum Gap limits separation in view depth (world units). Side Fade attenuates oblique views. The two roles require separate Toon materials. Closely overlapping characters or intervening geometry behind the hair can require tighter masks and a smaller gap. Role assignments and maps stay local to the material.

## Skin Shading

Enable **Material > Skin Shading**. Start with Soft Face or Body, then move the main light to one side. Diffuse Wrap and Wrap Width add warm color along the shadow boundary, respecting Face SDF and painted shadows. Move the light behind the model to see Backlight Strength near the silhouette. Ears increases that effect. This is an artistic approximation without physical thickness measurement.

Skin Mask controls both responses. Thin Areas controls backlighting only. Use linear grayscale textures on the base UVs. White permits the effect and black blocks it. Empty maps are white. For shared skin materials, paint only the ears and other thin areas white in Thin Areas. Style presets transfer skin settings and keep the target maps.
