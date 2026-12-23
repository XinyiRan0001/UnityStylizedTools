# Unity Stylized Character Rendering Toolkit

A **C# and HLSL** toolkit for authoring and inspecting stylized characters in **Unity URP**. Artists can shape the shadow across a face, adjust highlights on hair and fabric, and compare the result with the original materials under the same light.

[Install v0.1.2](#quick-start) · [Try the shadow comparison](#inspect-facial-shadows-in-motion) · [Explore the code](#implementation) · [Artist guide](docs/usage.md)

| Before · Original materials | After · Stylized Toon |
| :---: | :---: |
| ![Original character with dark facial shadows and bright highlights](docs/images/stylized-model-preview1.png) | ![Same character with a controlled pink shadow across the face and arms](docs/images/stylized-model-preview2.png) |

*The screenshots show an earlier editor layout. In v0.1.2, open the comparison from **Setup → Open Before / After**.*

## Inspect facial shadows in motion

When the key light crosses the nose, the fringe can cast a second shadow over the shaded side of the face. Multiplying both shadows can make that overlap too dark. The toolkit lets you isolate the contribution of the fringe and choose how the two shadows combine.

1. **Set up the face.** On a converted character, open **Character → Face shading**. Calibrate the head in a neutral pose using eye sockets or eye markers. Generate and enable the [Face SDF](docs/usage.md#face-sdf-shading).
2. **Bind the fringe.** Under **Bangs Shadow**, choose the fringe material and check the source meshes. Select **Dynamic → Bind Dynamic Hair** to follow animated strands, or bake a mask for a fixed silhouette.
3. **Hold a pose.** Open **Setup → Open Before / After**. In Edit Mode, use the [Animation Preview Controller](docs/usage.md#animation-preview-controller) to scrub a clip, then select **Freeze Pose**. The pose stays fixed while the camera and light remain live.
4. **Sweep the light.** Select **Shadow Comparison**, place the divider over the nose and enable **Auto Light Rotation**. Both sides use the same Toon materials. The left side suppresses the fringe shadow and the right side shows the selected blend.
5. **Check the overlap.** In **Rendering → Rendering Debug View**, choose **Shadow Overlap**. Red marks the facial shadow, green marks the fringe and yellow shows where they meet. Return to **Final** to judge the color.

Under **Character → Face shading → Bangs Shadow**, try these [blending modes](docs/usage.md#shadow-blending).

| Mode | How it handles the overlap |
| --- | --- |
| Multiply | Applies the fringe tint over the shaded face. This is the default for existing materials. |
| Min | Estimates the darker shadow factor in each color channel to limit double darkening. |
| Unified Shadow | Combines the masks before applying the face palette or lighting ramp. Use it for a single shadow color across the face and fringe. |
| Artistic Blend | Adjusts **Overlap Protection** between Multiply at 0 and Min at 1. |

## Quick start

**Development environment** · Unity 6000.3.11f1, URP 17.3, Render Graph, C# and HLSL.

1. Download the [UPM package for v0.1.2](dist/com.vrl.stylized-0.1.2.tgz). In **Window → Package Manager**, choose **Install package from tarball** and select the downloaded file. For local development, use **Install package from disk** with [package.json](Assets/VRLStylized/package.json) in a separate checkout.
2. Open **Tools → VRL → Stylized Model**. In **Setup**, check the active URP configuration.
3. Select the character root in the Hierarchy, click **Use selected model**, then run **Model Compatibility Checker → Scan Current Model**. Review the findings and click **Apply Toon to selected models**.
4. Pick a material under **Material to edit**. For a garment, open **Material → Cloth Shading**, enable it and try **Silk**. Rotate the directional light to inspect the highlight across folds.
5. Use **Setup → Open Before / After** to compare the result with the original materials. Save the scene to retain material assignments and backup records.

**Try the sample** · In Package Manager, import **Toon Material Studio** from **Samples**. Open `MaterialStudio.unity` and select the studio root to explore Porcelain, Satin and Copper. You can also use **Setup → Additional Tools → Create Toon demo** in a test scene.

**Enable screen-space effects** · Click **Rendering → Enable VRL Rendering in URP** once, then enable effects on the renderer your camera uses. Choose **File → Save Project**. This step changes shared renderer assets and is optional for base Toon shading.

**Upgrading** · Keep one installation per project. If you already use the source under `Assets/VRLStylized`, keep that installation or migrate it before adding the UPM package. Preserve the original `.meta` files and generated assets.

## Character workflow

The **UV Region Picker** lets you place eyebrow and eye socket regions on the base texture using a box or a UV island. See the [picker guide](docs/usage.md#uv-region-picker).

Search tools by name or keyword and click **Pin** to keep them in **Favorites**. **Reset** returns to Setup without editing model settings.

The pinned **Target model** stays active while you select a light or camera. **Clear target** returns to the current selection. The **Material to edit** menu includes mesh names to help distinguish similar material slots.

| Tab | What you can control |
| --- | --- |
| **Setup** | [Compatibility checks](docs/usage.md#model-compatibility-checker), conversion, comparison and demo |
| **Material** | Toon and Cool / Warm shading, [Custom Toon Ramp Editor](docs/usage.md#toon-light-ramps), painted shadows, shading normals, stylized highlights, cloth, hair, MatCap, emission, rim light, outline width |
| **Character** | Eye socket lighting, Face SDF calibration, dynamic and baked hair shadows, [shadow blending](docs/usage.md#shadow-blending) and animation-driven outlines |
| **Presets** | [Character presets](docs/usage.md#character-preset-manager), material styles and batch actions |
| **Performance** | [Shader Performance Analyzer](docs/usage.md#shader-performance-analyzer), [Shader Feature Optimization](docs/usage.md#shader-feature-optimization) |
| **Rendering** | [Rendering Debug View](docs/usage.md#rendering-debug-view), Inner and outer outlines, normal smoothing, screen-space rim light, contact shadows, bloom, color grading and camera depth of field |
| **Lighting** | Scene key light, Toon fill and rim lights, plus Studio, Daylight, Sunset and Night presets |

### Author shadow masks and edit normals

- **Shadow Mask** controls the main-light shadow pattern. In **Both** mode, use an external texture editor to paint black for shadow, 50% gray to keep the original lighting and white to lift the shadow.
- **Normal Editing** blends shading normals toward a direction, ellipsoid or cylinder. A separate mask limits the edit to selected regions. The source mesh and outline normals stay intact.
- **Smooth Normal Outline** filters the normal buffer used for internal lines. Compare **Normal Edges** with smoothing on and off to identify false seams. Depth edges and the outer silhouette stay independent.

Both material tools can create a linear PNG for painting in an external editor. Return **Material Preview** and **Debug View** to **Final** after inspection.

### Control what changes

Material edits affect every object sharing that material. Style presets preserve the target's base texture, UVs and model-specific masks. **Original** keeps the edited Toon materials available for comparison. **Restore originals and end comparison** restores the assignments and removes the backup records. Generated assets remain in `Assets/VRLStylized/Generated`.

Renderer settings can affect multiple characters. **Character Only** color grading selects visible VRL Toon surfaces by Unity layer. Use **Character Layers** to isolate one character. **Emission Only** bloom keeps ordinary bright surfaces out of the glow. Depth of field applies to the camera you choose.

## Compatibility and limits

- Supports static and skinned mesh renderers, including inactive children. Import FBX through Unity. GLB and glTF require a separate importer such as glTFast.
- Conversion preserves supported base textures, tint, UV scale and offset, culling and alpha clipping. Transparent slots are skipped. Assign emission separately. Source normal maps, metallic maps and procedural Blender materials are not converted.
- Animation-driven outline width uses CPU mesh sampling and requires a readable skinned mesh. Screen-space normal smoothing needs no mesh bake.
- Contact shadows depend on visible opaque and alpha-clipped Toon geometry. Off-screen or fully hidden objects cannot cast this effect.
- Screen-space effects use URP Render Graph. Use Forward or Forward+ with per-pixel additional lights for the documented lighting workflow.
- The [performance analyzer](docs/usage.md#shader-performance-analyzer) estimates draw pressure and texture memory from assigned resources. Verify frame time and draw calls on the target device with Unity Profiler and Frame Debugger.
- The [split preview](docs/usage.md#live-before--after) follows the source camera’s post-processing settings. Camera stacks, temporal anti-aliasing history and HDR display output are excluded. Generic clips require matching transform paths. Humanoid clips require a compatible avatar.

## Implementation

The toolkit separates material shading, camera effects and editor previews. The renderer can run in a player build without the authoring window.

### From animated geometry to a face shadow

[FaceFrame.cs](Assets/VRLStylized/Runtime/FaceFrame.cs) tracks the head and supplies its axes and dimensions to the shader. In Dynamic mode, [HairSilhouette.shader](Assets/VRLStylized/Shaders/HairSilhouette.shader) projects the selected hair geometry onto a 512 × 512 head-space texture. The face shader offsets the lookup using the main light direction and selects a mip level for edge softness. This planar approximation gives artists direct control over projection distance and softness. It does not model the full depth between individual strands and the face.

### How the comparison stays consistent

[ComparisonPose.cs](Assets/VRLStylized/Editor/ComparisonPose.cs) can bake a running skinned pose or build a hidden rig for [clip sampling](Assets/VRLStylized/Editor/AnimationPreviewController.cs). [SplitComparisonWindow.cs](Assets/VRLStylized/Editor/SplitComparisonWindow.cs) renders both images through one preview camera. During shadow comparison, it temporarily overrides the fringe contribution on the face renderer and restores the original state after rendering.

### Source map

| Source | Responsibility |
| --- | --- |
| [Toon.shader](Assets/VRLStylized/Shaders/Toon.shader) | Surface lighting, material masks, face projection and geometry passes |
| [StylizedOutlineFeature.cs](Assets/VRLStylized/Runtime/StylizedOutlineFeature.cs) | URP Render Graph passes, visible-surface masks and camera effects |
| [OutlineComposite.shader](Assets/VRLStylized/Shaders/OutlineComposite.shader) | Outline detection, contact shadows, rim light, bloom, grading and depth-aware blur |
| [Runtime components](Assets/VRLStylized/Runtime) | Head tracking, deformation sampling, lighting and camera focus |
| [UVRegionGeometry.cs](Assets/VRLStylized/Editor/UVRegionGeometry.cs) | Groups triangles into UV islands using shared edges and union-find for the UV picker |
| [ToonRamp.cs](Assets/VRLStylized/Editor/ToonRamp.cs) | Converts editable color stops and transitions into a 512 × 1 lighting texture |
| [Editor tools](Assets/VRLStylized/Editor) | Material conversion, calibration, baking, presets and validation |

## Validation

Run **Tools → VRL → Validate Toon shader**. Look for `VRL_TOON_VALIDATION_PASSED` in the Console. The [validation script](Assets/VRLStylized/Editor/StylizedValidation.cs) checks material conversion, preset behavior, pass ordering and representative shader compilation. For Unity batch mode, use `-executeMethod VRL.Stylized.StylizedValidation.Run`.

For a visual check, rotate the main light, compare original and Toon materials, then inspect the character in motion. Verify the face projection and painted masks on each new model.
