# Russian localization

The localization uses matching entries from [ArcaneSS14/arcane-new](https://github.com/ArcaneSS14/arcane-new/commit/0fdc4001d11677b25d17875fd5c94f51f184a762).
English messages were matched by key and source text. Entity matching also checks
the declared name, description, suffix and parents. Additional translations and adaptations
are specific to this build.

To preview matching entries from a local Arcane checkout, run
`python Tools/_Rat/localize/import_matching.py <checkout>`. Add `--apply` to update
eligible values. Ambiguous definitions, partial overrides and markup are skipped.

The [localization port](https://github.com/ArcaneSS14/arcane-new/commit/fade3eb765f8ecd411d9382f77ed565adc99bed0)
credits Space Syndicate at `417cf6346d1a8d25c479b8628fed903c16cebcef` and Arcane
at `fccc709a1ee41d4471f081014218997f8b7c6548`.
The language switch adapts [Arcane PR 99](https://github.com/ArcaneSS14/arcane-new/pull/99)
by AL-S ([source](https://github.com/ArcaneSS14/arcane-new/commit/0f6c5668614d967179fde85f1d8927bc0693961c)).
The localization workflow and Fluent checks are adapted from
[ss14-art/ss14-core](https://github.com/ss14-art/ss14-core/commit/eebd06f6307ce0a07f2b2fb644ee88805e104100).
The mobster accent uses the Russian variants from
[Space Syndicate PR 2141](https://github.com/space-syndicate/space-station-14/pull/2141)
by lzk228, reformatted in
[72e8d723](https://github.com/space-syndicate/space-station-14/commit/72e8d7231033f4791cbf965e2053557ff59a933a)
by MetalSage. Other accent substitutions are adapted for Russian speech.

See [AGPL-3.0-or-later](../../LICENSE/LICENSE-AGPLv3.TXT) for Arcane contributions
and [MIT](../../LICENSE/LICENSE-MIT.TXT) for MIT-licensed upstream material.
