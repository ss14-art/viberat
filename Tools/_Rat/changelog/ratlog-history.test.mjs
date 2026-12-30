import assert from "node:assert/strict";
import { test } from "node:test";
import yaml from "js-yaml";
import { historicalRatlogUrls } from "./ratlog-history.mjs";

const tag = "build-012345";
const owner = "/contents/Resources/Changelog/_Rat/Ratlog.yml?ref=" + tag;
const legacy = "/contents/Resources/Changelog/Ratlog.yml?ref=" + tag;
const oldUrl = "https://github.com/owner/repo/pull/4";
const newUrl = "https://github.com/owner/repo/pull/13";

function response(entries) {
    return Response.json({ content: Buffer.from(yaml.dump({ Entries: entries.map((url) => ({ url })) })).toString("base64") });
}

test("a release with an owner-local Ratlog never reads the legacy path", async () => {
    const requests = [];
    const urls = await historicalRatlogUrls(async (path) => {
        requests.push(path);
        assert.equal(path, owner);
        return response([oldUrl, newUrl]);
    }, tag);
    assert.deepEqual([...urls], [oldUrl, newUrl]);
    assert.deepEqual(requests, [owner]);
});

test("a pre-migration release preserves previous URLs when its legacy path is used", async () => {
    const requests = [];
    const urls = await historicalRatlogUrls(async (path) => {
        requests.push(path);
        return path === owner ? Response.json({}, { status: 404 }) : response([oldUrl]);
    }, tag);
    assert.deepEqual(requests, [owner, legacy]);
    // The first release after migration must not publish the old entry again.
    const current = [{ url: oldUrl }, { url: newUrl }];
    assert.deepEqual(current.filter((entry) => !urls.has(entry.url)), [{ url: newUrl }]);
});

for (const status of [403, 429, 500]) {
    test("an owner path HTTP " + status + " does not trigger a legacy lookup", async () => {
        const requests = [];
        await assert.rejects(historicalRatlogUrls(async (path) => {
            requests.push(path);
            return Response.json({}, { status });
        }, tag), new RegExp("HTTP " + status));
        assert.deepEqual(requests, [owner]);
    });
}

test("a missing legacy file fails instead of treating previous release history as empty", async () => {
    const requests = [];
    await assert.rejects(historicalRatlogUrls(async (path) => {
        requests.push(path);
        return Response.json({}, { status: 404 });
    }, tag), /HTTP 404/);
    assert.deepEqual(requests, [owner, legacy]);
});

test("a malformed owner file is not hidden by a legacy lookup", async () => {
    const requests = [];
    await assert.rejects(historicalRatlogUrls(async (path) => {
        requests.push(path);
        return Response.json({ content: Buffer.from("Entries: [").toString("base64") });
    }, tag));
    assert.deepEqual(requests, [owner]);
});
