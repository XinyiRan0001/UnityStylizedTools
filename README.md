# Unity Stylized Tools

Independent Unity editor tools for stylized model materials, outlines and an experimental mirror preview. This repository is separate from VulkanRenderingLab and is not a standalone Unity project.

Target: Unity 6000.3.11f1 with URP/Core 17.3. Import `Assets/VRLStylized` into an existing URP project, then open **Tools > VRL > Stylized Model**. Static and skinned models are supported. GLB import requires a separate importer.

The tools provide Toon materials, presets, original-material restoration, Undo support and a RenderGraph outline feature. `Assets/VRLMirror` contains a separate editor-only Unified Ray Tracing preview; it is not a production runtime reflection system.

See [usage and validation limits](docs/usage.md). Some editor controls currently use Chinese labels. Unity compilation and visual acceptance must be performed in the target Unity installation; extraction does not establish compatibility with other versions.

No Unity Library, imported caches, course notes or personal documents are part of this repository.
