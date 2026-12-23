# Unity Stylized Tools

An artist-facing toolkit for shading stylized characters in Unity URP. Convert a scene model to Toon materials, paint where shadows fall, shape the highlights on hair and fabric, and compare the result with the original materials under the same lights.

![ character in Unity Scene view](docs/images/stylized-model-preview1.png)
![Toon-shaded character in Unity Scene view alongside the VRL Stylized Model editor](docs/images/stylized-model-preview2.png)

**[Quick start](#quick-start)** · **[Character workflow](#character-workflow)** · **[Detailed guide](docs/usage.md)** · **[Validation](#validation)**

## Quick start

The toolkit targets **Unity 6000.3** with **URP 17.3** and Render Graph. Use one installation per project. Existing Assets installations can stay in place. Keep the original .meta files and any generated materials when upgrading.

1. Open **Window → Package Manager**. Choose **Install package from tarball** and select [com.vrl.stylized-0.1.2.tgz](dist/com.vrl.stylized-0.1.2.tgz), or **Install package from disk** and select [package.json](Assets/VRLStylized/package.json) in a separate checkout. The package declares its URP and Collections dependencies.
2. Wait for Unity to finish compiling, then open **Tools → VRL → Stylized Model**.
3. Select a character root in the Hierarchy and click **Use selected model**. In **Setup**, click **Apply Toon to selected models**.
4. Choose a garment under **Material to edit**. Open **Material → Cloth Shading**, enable it and try **Silk**. Rotate the directional light to see the highlight move across folds.
5. Choose **Setup → Open Before / After** and drag the divider across the model. Choose a clip in [Animation Preview Controller](docs/usage.md#animation-preview-controller), scrub to a frame and use **Freeze Pose** to hold it while sweeping the light. Select **Shadow Comparison** to isolate the fringe over Face SDF. **Pause View** holds both images. See [Live Before / After](docs/usage.md#live-before--after) for camera and display controls.
6. In **Setup**, switch between **Original**, **Toon** and **Cool / Warm** to compare the same model. Save the scene to keep the assignments and backup records.

**Package sample** — Import **Toon Material Studio** under Samples in Package Manager. Open MaterialStudio.unity and select the studio root to explore three materials.

**Trying it without a character?** Open **Setup → Additional Tools → Create Toon demo** in a test scene. The tool adds a sphere, floor and directional light. Existing scene lights also contribute.

For screen-space effects, click **Rendering → Enable VRL Rendering in URP** once. This updates renderer assets in the active pipeline. Enable individual effects on the renderer your camera uses, then choose **File → Save Project**. Base Toon shading works independently of this step.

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

### Shape facial shadows

Select the face material and open **Character → Face shading**. Choose the face mesh in a neutral pose. Calibrate from the eye sockets or assign two eye bones or markers. Generate the Face SDF, then choose the hair material under **Bangs Shadow** and select **Dynamic → Bind Dynamic Hair** or bake a static mask. Rotate the key light to check the shadow direction.

The head frame follows the character. The baked fringe silhouette stays fixed relative to the head. Rebuild it after changing the hairstyle or calibration. The [face setup guide](docs/usage.md#face-sdf-shading) covers UV layouts, head anchors and projection bounds.

### Paint light and edit normals

- **Shadow Mask** controls the main-light shadow pattern. In **Both** mode, paint black for shadow, 50% gray to keep the original lighting and white to lift the shadow.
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

## Implementation

| Source | Responsibility |
| --- | --- |
| [Toon.shader](Assets/VRLStylized/Shaders/Toon.shader) | Surface lighting, material masks, face projection and geometry passes |
| [StylizedOutlineFeature.cs](Assets/VRLStylized/Runtime/StylizedOutlineFeature.cs) | URP Render Graph passes, visible-surface masks and camera effects |
| [OutlineComposite.shader](Assets/VRLStylized/Shaders/OutlineComposite.shader) | Outline detection, contact shadows, rim light, bloom, grading and depth-aware blur |
| [Runtime components](Assets/VRLStylized/Runtime) | Head tracking, deformation sampling, lighting and camera focus |
| [Editor tools](Assets/VRLStylized/Editor) | Material conversion, calibration, baking, presets and validation |

## Validation

Run **Tools → VRL → Validate Toon shader**. Look for `VRL_TOON_VALIDATION_PASSED` in the Console. The [validation script](Assets/VRLStylized/Editor/StylizedValidation.cs) checks material conversion, preset behavior, pass ordering and representative shader compilation. For Unity batch mode, use `-executeMethod VRL.Stylized.StylizedValidation.Run`.

For a visual check, rotate the main light, compare original and Toon materials, then inspect the character in motion. Verify the face projection and painted masks on each new model.
