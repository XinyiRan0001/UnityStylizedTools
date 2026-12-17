# Unity stylized model tool

Target: Unity 6000.3.11f1, URP/Core 17.3. Copy `Assets/VRLStylized` into the project.

Open **Tools > VRL > Stylized Model**. The pinned header shows **Target model** and **Material to edit**. Choose **Material** for per-material foldouts and presets, **Character** for conversion, comparison and face setup, or **Rendering** for renderer-wide effects. Click **Character > Additional Tools > Create Toon demo** to add a sphere, floor and directional light to the current scene, or select an imported model instance in the Hierarchy and click **Apply Toon to selected models**. This includes inactive children, MeshRenderers and SkinnedMeshRenderers. Import FBX through Unity normally; GLB requires a separate glTF importer.

The window lists the selected model's distinct Toon materials in a dropdown. It also supports selecting Toon material assets directly. Edit base texture/color, shadow tint, light threshold, band softness, ambient fill, highlights, alpha clipping and culling. Changes support Undo and affect every object sharing that material. Change light rotation/position/intensity in the scene to inspect bands, highlights and realtime shadows. Save the scene to retain assignments and original-material backup records. **Restore original materials** and Undo restore assignments; generated material assets remain available. Repeated Apply does not overwrite backup records. Source assets and animation data are not changed.

Use **Target model** for any scene model or imported model/prefab asset. For an asset, click **Add target model to scene**, then **Apply Toon to selected models**. Scene objects can be styled immediately. **Use selected model** pins the current selection; **Clear target** returns to selection-following behavior. A pinned target takes precedence for all material/outline operations, including preset application, comparison and restoration. Source assets are never styled directly. No fixed filename or model path is required. The old final.glb-specific button was removed; the existing sample asset remains optional.

For Blender models, place `.blend` in Assets and let Unity convert it using a locally installed Blender, or export FBX/GLB from Blender. Assign the resulting imported model asset to Target model after successful import. FBX uses Unity's importer; GLB uses the installed glTFast importer. Blender procedural shader graphs are not reproduced by this material tool; bake/export textures separately. Instantiation preserves the imported animation setup but does not construct an Animator controller. Animated widths still require a readable skinned mesh. Actual `.blend` conversion has not been tested in this project.

First release supports opaque and alpha-clipped base textures, color, UV scale/offset and culling. Transparent slots are skipped; normal/metallic/emission maps, baked lighting, motion vectors and SSAO depth normals are not yet implemented. Use URP Forward/Forward+ with per-pixel additional lights. This is a Toon shader, not a PBR material replacement. Shadows must also be enabled in the URP asset and on the light/renderer. Existing scene lights contribute to the demo.

**Tools > VRL > Validate Toon shader** checks conversion and compiles representative shader variants. Batch entry point: `VRL.Stylized.StylizedValidation.Run`.

## Earlier mirror experiment

The model tool now includes **Original material / Toon / Cool/warm** comparison buttons. Original view keeps backup records and generated materials; switching back retains edited parameters. **Restore originals and end comparison** restores assignments and removes backup records. Style buttons affect all converted materials under selected scene models. While viewing originals, controls still edit the stored stylized materials. Shared material assets affect all their users.

Choose **Material style > Cool/warm** to expose cool/warm colors. The colors modulate textured diffuse lighting, with scene-light color, attenuation and shadows retained. Threshold and softness control the transition; each style retains its dedicated palette, while lighting/highlight controls are shared.

**Save current material as new preset** creates an editor ScriptableObject asset. Select it in the preset field, then apply to the current material or all selected stylized materials. Version 1 stores style, palettes, threshold, softness, ambient and highlights; texture, base tint, UVs, clipping, culling and original-material records are excluded. Applying supports Undo; saving does not overwrite existing assets. Use Unity's scene/project save commands after editing.

Target: Unity 6000.3.11f1, URP/Core 17.3. Copy `Assets/VRLMirror` into a Unity project's Assets folder.

Open **Tools > VRL > Mirror Preview**, then **Build / refresh preview**. The preview traces a static cube and a horizontal analytic mirror using UnifiedRayTracing. Hardware is selected when supported, otherwise compute traversal is used. Only the reflected cube changes when switching styles.

This editor-only diagnostic does not modify scenes, pipeline assets, graphics API or source materials. Reference mode displays triangle barycentrics, not PBR. It is not yet a runtime URP reflection feature. Scene geometry, actual materials, `.vrlmirrors` import, dynamic meshes, shadows and nested reflections are follow-up work.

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

In **Tools > VRL > Stylized Model**, select a converted material in Toon mode and click **Create and assign new ramp**. Save the new .asset, then click **Gradient**. The editor bakes a 256 x 1 sRGB texture into the asset as you edit. Use Fixed for crisp bands or Blend for smooth transitions. Only RGB contributes. Save Project to persist changes. Editing a shared gradient affects all its users. To reuse one, expand the asset and drag its texture into **Ramp texture**.

The main directional light samples left to right from backlit to frontlit, with perpendicular surfaces at the midpoint. Cast shadows shift the sample toward the left endpoint. Strength 0 uses the original Toon diffuse shading and 1 replaces it completely. Highlights, ambient, additional lights and Cool/Warm shading keep their existing behavior. External horizontal textures should use Clamp. Presets reference the ramp texture and store strength while preserving the model base map.

## MatCap

Select a Toon or Cool/Warm material in **Tools > VRL > Stylized Model**. Under **MatCap**, pick **Pearl**, **Steel** or **Satin** to generate and assign a reusable linear texture in Assets/VRLStylized/Generated. Alternatively assign a square MatCap texture. Sample buttons enable the effect and keep your blend settings. Undo restores the material assignment and leaves generated assets available.

Try Satin with Add at 0.3 for a warm highlight, Steel with Replace at 0.8 for reflective metal, or Pearl with Multiply at 0.5 for soft color modulation. Rotation turns the pattern around the view axis. View-space normals drive the lookup. This is a camera-relative effect, independent of scene reflections. Replace at full strength hides scene lighting where the mask is white.

The optional mask uses the red channel and base texture UV scale/offset. Import data masks with sRGB disabled. Black preserves the original shading and white applies the chosen intensity. Presets carry the MatCap texture, tint, rotation, intensity, enable state and blend mode, preserving each target's mask. Existing materials default to disabled.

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

Select the whole character, choose the face material and open Face shading. Calibrate using eye anchors or socket UVs. Expand Bangs Shadow and choose the hair material on skinned or readable static meshes. Select the entire character root to include sibling meshes. Check Source meshes for hair geometry. If the mask shows eyelashes, choose the hair material and bake again. Bake and Assign Bangs Mask saves a new 512 x 512 linear mask. Baking uses the current pose and the geometry in front of the eye plane. It does not sample alpha cutouts. A custom linear mask can be assigned instead (white casts shadow). Use mipmaps for adjustable edge softness.

Rotate the main directional light to move the projection. Adjust Light Travel for the displacement and Vertical Drop to reveal the tips below the bangs. The effect fades for backlighting and is applied before socket lighting. The material retains its own mask when applying presets. Head movement follows FaceFrame. Independent strand animation and changes to the haircut require rebaking.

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
