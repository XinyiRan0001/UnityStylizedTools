# Unity stylized model tool

Target: Unity 6000.3.11f1, URP/Core 17.3. Copy `Assets/VRLStylized` into the project.

Open **Tools > VRL > Stylized Model**. Click **Create Toon demo** to add a sphere, floor and directional light to the current scene, or select an imported model instance in the Hierarchy and click **Apply Toon to selected models**. This includes inactive children, MeshRenderers and SkinnedMeshRenderers. Import FBX through Unity normally; GLB requires a separate glTF importer.

The window draws Chinese controls directly and lists the selected model's distinct Toon materials in a dropdown. It also supports selecting Toon material assets directly. Edit base texture/color, shadow tint, light threshold, band softness, ambient fill, highlights, alpha clipping and culling. Changes support Undo and affect every object sharing that material. Change light rotation/position/intensity in the scene to inspect bands, highlights and realtime shadows. Save the scene to retain assignments and original-material backup records. **Restore original materials** and Undo restore assignments; generated material assets remain available. Repeated Apply does not overwrite backup records. Source assets and animation data are not changed.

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

Click **Enable outlines in active URP renderers** once, then set **Outline width (pixels)** to 2 for a clear initial check. The custom `VRL Screen Outline` feature records visible stylized surfaces in a mask and expands their screen-space silhouette. Width/color remain per material and are included in presets. Zero-width stylized surfaces still mask their interior. Opaque scene depth prevents hidden model surfaces from contributing and rejects expansion onto nearer foreground geometry. Alpha-blended surfaces are excluded; alpha-clipped surfaces use their base texture cutoff.

On editor reload, an enabled legacy `VRL Outline` Render Objects feature is migrated automatically: it is disabled and the new screen outline is installed. Other renderer features remain intact. Alternate Quality pipeline assets need separate setup. This implementation requires Unity 6 URP Render Graph mode. It does not use hull extrusion or stencil bit reservations. Screen-space dilation uses five rings of eight samples; cost scales with camera resolution, and subpixel widths can be unstable. It draws outer silhouettes rather than internal facial/material detail lines. Transparent foreground occlusion follows transparent rendering order.

C# runtime and editor integration compiled against installed Unity/URP assemblies. Actual mask/composite output, MSAA and camera configuration still require visual verification in Unity.

## Animation-driven widths

Select the character root and click **Enable animation-driven outlines on selected models**. This adds `DeformationOutline` to readable SkinnedMeshRenderers, enables the screen outline feature, sets material **Deformation influence** to 1 and gives zero-width materials a 2-pixel starting width. It does not create an Animator controller or start animation. Play an existing animation to evaluate the effect.

The CPU prototype samples `BakeMesh(false)` at 30 Hz, compares local edge lengths to source mesh edges, averages length-weighted log stretch at vertices, and smooths the signed signal. A point-sampled float texture indexed by vertex ID supplies the signal to the mask pass. Positive stretch widens the line; compression narrows it. Rigid motion and renderer transform scale do not change the local edge-length measure. Morph targets also influence the measure. This is a surface-strain approximation, not a physical pressure solver, and only changes outer silhouettes supported by the screen outline.

Material controls: **Deformation influence**, **Minimum dynamic width**, **Maximum dynamic width** (0–5 render pixels). Component controls: sensitivity, smoothing and updates per second. Width limits and influence are saved in presets; per-renderer sampling components are scene configuration. Disable the component or set influence to zero to return to static widths. For a custom neutral pose, use the component context menu **Capture current pose as reference**; this reference lasts for the current session and resets on reload/re-enable. Defaults use the source mesh reference pose.

No mesh asset, bone transform or animation clip is modified. The component uses temporary baked meshes/textures and per-slot material property blocks; these disable SRP batching for affected renderers. Other scripts updating those same property block slots must preserve the strain texture/size entries. CPU skin baking, topology traversal and texture upload have a per-character cost, so use this for prototype validation before implementing a GPU production path. Read/Write-disabled meshes are skipped. Actual animated rendering remains to be verified in Unity; C# compilation and independent rigid/stretch/compression math checks passed.
