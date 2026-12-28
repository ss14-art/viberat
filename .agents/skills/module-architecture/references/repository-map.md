Ratgore code belongs in `Content.Shared/_Rat/`, `Content.Server/_Rat/` or `Content.Client/_Rat/` according to its runtime layer. Put resources under `Resources/Prototypes/_Rat/`, `Resources/Textures/_Rat/`, `Resources/Audio/_Rat/`, `Resources/Maps/_Rat/` or `Resources/Locale/<culture>/_Rat/` as appropriate. Create the relevant directory on first use.

Use `SpaceStation14.slnx` and the owning project file to verify references. The directory does not create an assembly.

Verification projects include `Content.Tests`, `Content.IntegrationTests`, `Content.YAMLLinter`, and `Content.Packaging`.

`RobustToolbox/` is the engine boundary.
