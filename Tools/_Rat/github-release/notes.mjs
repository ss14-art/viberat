import { readFile, writeFile } from "node:fs/promises";
import { execFileSync } from "node:child_process";
import yaml from "../changelog/node_modules/js-yaml/index.js";

const repository = process.env.GITHUB_REPOSITORY;
const version = process.env.GITHUB_SHA;
const api = (path) => JSON.parse(execFileSync("gh", ["api", path], { encoding: "utf8" }));
const releases = api(`repos/${repository}/releases?per_page=100`);
const previous = releases.find((release) => !release.draft && !release.prerelease &&
    release.tag_name.startsWith("build-") && release.tag_name !== `build-${version}`);
const current = yaml.load(await readFile("Resources/Changelog/Ratlog.yml", "utf8"));
let oldUrls = new Set();
if (previous) {
    const file = api(`repos/${repository}/contents/Resources/Changelog/Ratlog.yml?ref=${previous.tag_name}`);
    const old = yaml.load(Buffer.from(file.content, "base64").toString("utf8"));
    oldUrls = new Set(old.Entries.map((entry) => entry.url));
}
const entries = current.Entries.filter((entry) => !oldUrls.has(entry.url));
const headings = { Add: "Added", Fix: "Fixed", Tweak: "Changed", Remove: "Removed" };
const lines = [`Build **${version.slice(0, 12)}** · ${new Date().toISOString().slice(0, 10)}`, ""];
for (const [type, heading] of Object.entries(headings)) {
    const changes = entries.flatMap((entry) => entry.changes.filter((change) => change.type === type)
        .map((change) => `- ${change.message} ([#${entry.url.split("/").at(-1)}](${entry.url}))`));
    if (changes.length)
        lines.push(`### ${heading}`, "", ...changes.slice(0, 8),
            ...(changes.length > 8 ? [`- ${changes.length - 8} more entries in the game changelog.`] : []), "");
}
if (!entries.length)
    lines.push("Build update. There are no new game changelog entries.", "");
lines.push("### Run locally", "",
    "1. Install .NET Runtime 10 x64 and extract the server ZIP for your OS.",
    "2. Run Robust.Server.exe on Windows or ./Robust.Server on Linux.",
    "3. Connect to ss14://localhost:1212 using SS14 Launcher.", "",
    "The launcher downloads the matching client automatically.", "",
    "Use manifest.json from this release to update the server.");
if (previous)
    lines.push("", `[All build commits](https://github.com/${repository}/compare/${previous.tag_name}...build-${version})`);
await writeFile("release-notes.md", lines.join("\n") + "\n");
