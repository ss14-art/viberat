import { spawnSync } from "node:child_process";

// Keep the same authenticated gh transport as the release-list request.
// --include writes the actual HTTP status and headers to stdout even when
// gh exits nonzero for an HTTP error. Never infer status from stderr text.
export function ghReadRequest(repository, run = spawnSync) {
    return (path) => {
        const result = run("gh", ["api", "--include", "repos/" + repository + path], { encoding: "utf8" });
        if (result.error)
            throw result.error;
        if (result.signal || !Number.isInteger(result.status))
            throw new Error("gh api was interrupted.");

        const stdout = result.stdout;
        const split = typeof stdout === "string" ? /\r?\n\r?\n/.exec(stdout) : null;
        if (!split)
            throw new Error("gh api returned no complete HTTP response (exit " + result.status + ").");

        const statusLine = stdout.slice(0, split.index).split(/\r?\n/, 1)[0];
        const match = /^HTTP\/\d+(?:\.\d+)? (\d{3})(?:[ \t]+[^\r\n]*)?$/.exec(statusLine);
        const status = match ? Number(match[1]) : 0;
        if (status < 200 || status > 599)
            throw new Error("gh api returned an invalid HTTP status line.");

        const body = stdout.slice(split.index + split[0].length);
        if (/^\s*HTTP\/\d/.test(body))
            throw new Error("gh api returned multiple HTTP responses.");
        if (result.status !== 0 && status < 400)
            throw new Error("gh api failed after HTTP " + status + " (exit " + result.status + ").");

        // Historical lookup only falls back on an actual 404 response.
        return { status, ok: status >= 200 && status < 300, json: () => JSON.parse(body) };
    };
}
