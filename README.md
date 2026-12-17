# Unity Stylized Tools

An artist-facing toolkit for shading stylized characters in Unity URP. Convert a scene model to Toon materials, paint where shadows fall, shape the highlights on hair and fabric, and compare the result with the original materials under the same lights.

![Toon-shaded character in Unity Scene view alongside the VRL Stylized Model editor](docs/images/stylized-model-preview.png)

**[Quick start](#quick-start)** · **[Character workflow](#character-workflow)** · **[Detailed guide](docs/usage.md)** · **[Validation](#validation)**

## Quick start

The repository contains source folders for an existing Unity project. The development target is **Unity 6000.3.11f1** with **URP and Core 17.3** and Render Graph enabled. Other versions have not been verified.

1. Copy [Assets/VRLStylized](Assets/VRLStylized) into your project at `Assets/VRLStylized`, including the `.meta` files. Keep this path so the editor can create generated materials.
2. Wait for Unity to finish compiling, then open **Tools → VRL → Stylized Model**.
3. Select a character root in the Hierarchy and click **Use selected model**. In **Character**, click **Apply Toon to selected models**.
4. Choose a garment under **Material to edit**. Open **Material → Cloth Shading**, enable it and try **Silk**. Rotate the directional light to see the highlight move across folds.
5. In **Character**, switch between **Original**, **Toon** and **Cool / Warm** to compare the same model. Save the scene to keep the assignments and backup records.

**Trying it without a character?** Open **Character → Additional Tools → Create Toon demo** in a test scene. The tool adds a sphere, floor and directional light. Existing scene lights also contribute.

For screen-space effects, click **Rendering → Enable VRL Rendering in URP** once. This updates renderer assets in the active pipeline. Enable individual effects on the renderer your camera uses, then choose **File → Save Project**. Base Toon shading works independently of this step.

## Character workflow

The pinned **Target model** stays active while you select a light or camera. **Clear target** returns to the current selection. The **Material to edit** menu includes mesh names to help distinguish similar material slots.

| Tab | What you can control |
| --- | --- |
| **Material** | Toon and Cool / Warm shading, ramps, painted shadows, shading normals, stylized highlights, cloth, hair, MatCap, emission, rim light, outline width and presets |
| **Character** | Model conversion, before-and-after comparison, eye socket lighting, Face SDF calibration, bangs shadow baking and animation-driven outlines |
| **Rendering** | Inner and outer outlines, normal smoothing, screen-space rim light, contact shadows, bloom, color grading and camera depth of field |
| **Lighting** | Scene key light, Toon fill and rim lights, plus Studio, Daylight, Sunset and Night presets |

### Shape facial shadows

Select the face material and open **Character → Face shading**. Choose the face mesh in a neutral pose. Calibrate from the eye sockets or assign two eye bones or markers. Generate the Face SDF, then choose the hair material under **Bangs Shadow** and bake the mask. Rotate the key light to check the shadow direction.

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

## Optional mirror experiment

[Assets/VRLMirror](Assets/VRLMirror) is a separate editor-only Unified Ray Tracing experiment. **Tools → VRL → Mirror Preview** displays a static cube and an analytic mirror. The character toolkit does not depend on this folder.
