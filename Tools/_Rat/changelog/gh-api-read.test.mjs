import assert from "node:assert/strict";
import { test } from "node:test";
import yaml from "js-yaml";
import { ghReadRequest } from "../github-release/gh-api-read.mjs";
import { historicalRatlogUrls } from "./ratlog-history.mjs";

const tag = "build-012345";
const repo = "owner/repo";
const owner = "repos/" + repo + "/contents/Resources/Changelog/_Rat/Ratlog.yml?ref=" + tag;
const legacy = "repos/" + repo + "/contents/Resources/Changelog/Ratlog.yml?ref=" + tag;
const oldUrl = "https://github.com/owner/repo/pull/4";

function cliResponse(http, exit, body = {}, stderr = "") {
    // gh uses LF for the status line and CRLF for the headers and blank line.
    return {
        status: exit, signal: null,
        stdout: "HTTP/2.0 " + http + "\nContent-Type: application/json\r\n\r\n" + JSON.stringify(body),
        stderr,
    };
}

function contents(urls) {
    return { content: Buffer.from(yaml.dump({ Entries: urls.map((url) => ({ url })) })).toString("base64") };
}

test("a successful historical lookup inherits gh authentication without requiring new environment variables", async () => {
    const calls = [];
    const read = ghReadRequest(repo, (program, args, options) => {
        assert.equal(program, "gh");
        assert.deepEqual(options, { encoding: "utf8" });
        calls.push(args);
        return cliResponse("200 OK", 0, contents([oldUrl]));
    });
    assert.deepEqual([...await historicalRatlogUrls(read, tag)], [oldUrl]);
    assert.deepEqual(calls, [["api", "--include", owner]]);
});

test("nonzero gh exit carrying an explicit HTTP 404 falls back to the historical file", async () => {
    const calls = [];
    const read = ghReadRequest(repo, (_, args) => {
        calls.push(args[2]);
        return args[2] === owner
            ? cliResponse("404 Not Found", 1, { message: "Not Found" })
            : cliResponse("200 OK", 0, contents([oldUrl]));
    });
    assert.deepEqual([...await historicalRatlogUrls(read, tag)], [oldUrl]);
    assert.deepEqual(calls, [owner, legacy]);
});

for (const status of [403, 429, 500]) {
    test("HTTP " + status + " in stdout is not overridden by misleading stderr", async () => {
        const calls = [];
        const read = ghReadRequest(repo, (_, args) => {
            calls.push(args[2]);
            return cliResponse(status + " Error", 1, {}, "a diagnostic mentioning HTTP 404");
        });
        await assert.rejects(historicalRatlogUrls(read, tag), new RegExp("HTTP " + status));
        assert.deepEqual(calls, [owner]);
    });
}

for (const [label, result] of [
    ["authentication or transport failure without a status line", { status: 1, signal: null, stdout: "", stderr: "HTTP 404" }],
    ["spawn failure", { error: new Error("gh could not start") }],
    ["interrupted process even if stdout contains HTTP 404", { ...cliResponse("404 Not Found", 1), status: null, signal: "SIGTERM" }],
    ["nonzero exit after HTTP 200", cliResponse("200 OK", 1, contents([oldUrl]))],
    ["malformed status", { status: 1, signal: null, stdout: "404 Not Found\r\n\r\n{}", stderr: "" }],
    ["ambiguous multiple HTTP responses", { status: 1, signal: null,
        stdout: "HTTP/2.0 404 Not Found\r\n\r\nHTTP/2.0 200 OK\r\n\r\n{}", stderr: "" }],
]) {
    test(label + " fails without a legacy request", async () => {
        const calls = [];
        const read = ghReadRequest(repo, (_, args) => {
            calls.push(args[2]);
            return result;
        });
        await assert.rejects(historicalRatlogUrls(read, tag));
        assert.deepEqual(calls, [owner]);
    });
}

test("invalid JSON after HTTP 200 still fails without fallback", async () => {
    const calls = [];
    const read = ghReadRequest(repo, (_, args) => {
        calls.push(args[2]);
        return { status: 0, signal: null, stdout: "HTTP/2.0 200 OK\r\n\r\nnot json", stderr: "" };
    });
    await assert.rejects(historicalRatlogUrls(read, tag), SyntaxError);
    assert.deepEqual(calls, [owner]);
});
