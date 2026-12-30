import yaml from "js-yaml";
import { requireSuccess } from "./github-api.mjs";

export const changelogPath = "Resources/Changelog/_Rat/Ratlog.yml";
const legacyChangelogPath = "Resources/Changelog/Ratlog.yml";

// Release tags before the move still contain the original path. Never try the
// legacy path for a permission, rate-limit, server or decoding failure.
export async function historicalRatlogUrls(request, tag) {
    const file = (path) => "/contents/" + path + "?ref=" + encodeURIComponent(tag);
    let response = await request(file(changelogPath));
    if (response.status === 404)
        response = await request(file(legacyChangelogPath));

    const data = await requireSuccess(response, "Could not read Ratlog from release " + tag);
    const previous = yaml.load(Buffer.from(data.content, "base64").toString("utf8"));
    return new Set(previous.Entries.map((entry) => entry.url));
}
