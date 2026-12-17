# SpaceshipDemo Shader Graph sources

These three Shader Graph files originate from Unity Technologies' SpaceshipDemo repository, commit `07e190ced857bfddd0b8639562517b343603beb8`:

- `Shaders/ARUI-VFX-Dot-HardStep.shadergraph`
- `Shaders/ARUI-VFX-Dot-SmoothStep.shadergraph`
- `Shaders/ParticleStrip-SoftwareLineQuad.shadergraph`

The upstream `LICENSE.md` is included in this folder. Copyright remains with Unity Technologies ApS.

## LUO adaptation

The source graphs retain their upstream graph contents and existing asset GUIDs. LUO adds an active URP `UniversalTarget` with `UniversalUnlitSubTarget` and VFX support, following the Shader Graph package's `VFXDefault.shadergraph` structure. This lets the installed URP 14.0.9 / Visual Effect Graph 14.0.9 importer create the `ShaderGraphVfxAsset` subasset referenced by the existing ARUI `.vfx` files. The adaptation avoids changing those VFX GUID references.

The original source graphs were HDRP-oriented. The additional URP target is a project compatibility adaptation; it is not an upstream Unity change.
