# Ratgore edit markers

Use either `// stopco-edit` or `// rat-edit` for local edits to existing inherited files. Both spellings are valid. Follow nearby usage and keep the same spelling within a pair. Leave new files and local `_Rat` paths unmarked.

Check [ownership](architecture-and-ownership.md#owner-local-paths) first. Preserve attribution and markers on untouched lines. When adapting a line from another fork, mark the resulting local change with one of the two Ratgore spellings.

## Marker syntax as it exists

Use a trailing comment for a single addition or replacement. For a contiguous run, place matching `start` and `end` comments on their own lines. Limit each pair to the actual change. Do not nest pairs, span unchanged context or rewrite existing markers just to change spelling.

```csharp
var limit = 5; // stopco-edit

// rat-edit start
if (count >= limit)
    return;
// rat-edit end
```

Use the format's comment syntax. In YAML and shell scripts use `# // rat-edit` or `# // stopco-edit` as in the repository workflows. In Markdown and XML use `<!-- // rat-edit start -->` and `<!-- // rat-edit end -->` or their stopco equivalents. Within a C# documentation block use XML comments inside `///` at valid XML boundaries. Keep markers out of string literals, Fluent values and generated data. If the format cannot safely carry a comment, report that limitation and document the divergence in the PR.

```yaml
# // stopco-edit start
- type: Sprite
  sprite: _Rat/Objects/Example.rsi
# // stopco-edit end
```

An optional reason can explain a non-obvious replacement or removal. Keep active code active. For a deletion with no replacement, leave a short marked comment at the removal site when needed to preserve intent. Avoid empty pairs and dead copies of deleted code.

## Added usings

Keep global directives before ordinary imports. Within each category group local additions after inherited imports, System first and then alphabetically. Mark only the added directives in inherited files.
