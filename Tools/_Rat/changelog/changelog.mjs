import { readFile } from "node:fs/promises";
import { setTimeout as delay } from "node:timers/promises";
import yaml from "js-yaml";
import { findBotComment, githubRequest, requireSuccess } from "./github-api.mjs";
import { claCheckbox, readDescription } from "./pr-description.mjs";
import { bilingual } from "./messages.mjs";

const changelogPath = "Resources/Changelog/Ratlog.yml";
const deliveryMarker = "<!-- rat-changelog:discord:";
const mediaLink = /<img\b[^>]*?\s+src\s*=\s*["'](?<html>https?:\/\/[^"'<>\s]+)["'][^>]*>|!\[[^\]\n]*\]\(<?(?<markdown>https?:\/\/[^)<>\s]+)>?[^\n)]*\)|(?<link>https?:\/\/[^<>"'\s)\]]+)/gi;
const imageExtension = /\.(avif|gif|jpe?g|png|webp)$/i;
const categories = {
    Add: "➕ Добавлено",
    Fix: "🐛 Исправлено",
    Tweak: "🔧 Изменено",
    Remove: "➖ Удалено",
};

export function getImages(media) {
    const images = new Set();
    for (const { groups } of media.matchAll(mediaLink)) {
        const source = groups.html ?? groups.markdown ?? groups.link.replace(/[.,;]+$/, "");
        const url = URL.parse(source.replaceAll("&amp;", "&"));
        if (!url || url.username || url.password)
            continue;
        if (!imageExtension.test(url.pathname) && (groups.link || /\.(mp4|mov|webm)$/i.test(url.pathname)))
            continue;
        if (url.hostname === "github.com" && /^\/[^/]+\/[^/]+\/blob\//.test(url.pathname)) {
            url.hostname = "raw.githubusercontent.com";
            url.pathname = url.pathname.replace("/blob/", "/");
        }
        images.add(url.href);
        if (images.size === 10)
            break;
    }
    return [...images];
}

export function discordPayload(pr, { author, entries, media }) {
    const escape = (text) => text.replace(/[\\`*_~|\[\]<>]/g, "\\$&");
    const clip = (text, limit) => text.slice(0, limit).replace(/[\uD800-\uDBFF]$/u, "").trimEnd();
    const displayAuthor = author.length > 200 ? clip(author, 199) + "…" : author;
    const header = [
        "👤 " + escape(displayAuthor),
        "### Ченджлог • [PR #" + pr.number + "](<" + pr.html_url + ">)",
        escape(pr.title),
    ].join("\n");
    const timestamp = Math.floor(Date.parse(pr.merged_at) / 1000);
    const footer = "-# 🕒 <t:" + timestamp + ":d> • ID: " + pr.number;
    const groups = [];
    for (const [type, heading] of Object.entries(categories)) {
        const bullets = entries.filter((entry) => entry.type === type).map(({ message }) => "• " + message);
        if (bullets.length)
            groups.push([heading, ...bullets].join("\n"));
    }
    let changes = groups.join("\n\n");
    const changeLimit = 4000 - header.length - footer.length;
    if (changes.length > changeLimit) {
        const notice = "\n\n… Полный ченджлог в описании PR.";
        changes = clip(changes, changeLimit - notice.length) + notice;
    }

    const divider = { type: 14, spacing: 1, divider: true };
    const components = [{ type: 10, content: header }, divider, { type: 10, content: changes }];
    const images = getImages(media);
    if (images.length)
        components.push({ type: 12, items: images.map((url) => ({ media: { url } })) });
    components.push(divider, { type: 10, content: footer });
    return {
        flags: 36864,
        allowed_mentions: { parse: [] },
        components: [{ type: 17, components }],
        username: "Changelog",
    };
}

export function appendEntry(source, pr, { author, entries }) {
    const changelog = yaml.load(source, { schema: yaml.CORE_SCHEMA });
    const existing = changelog.Entries.find((entry) => entry.url === pr.html_url);
    if (existing) {
        if (existing.author === author && existing.changes.length === entries.length &&
            entries.every(({ type, message }, i) => type === existing.changes[i].type && message === existing.changes[i].message))
            return null;
        existing.author = author;
        existing.changes = entries;
        return yaml.dump(changelog, { noArrayIndent: true, lineWidth: -1 });
    }
    const lastId = changelog.Entries.reduce((max, entry) => Math.max(max, entry.id), 0);
    changelog.Entries.push({
        author,
        changes: entries,
        id: lastId + 1,
        time: pr.merged_at,
        url: pr.html_url,
    });
    return yaml.dump(changelog, { noArrayIndent: true, lineWidth: -1 });
}

export async function updateGameChangelog(pr, description, env) {
    const request = githubRequest(env, env.RATGORE_CHANGELOG_GITHUB_TOKEN || env.GH_TOKEN);

    if (await writeGameEntry(request, pr.base.ref, pr, description))
        return;

    console.log("Direct writes to " + pr.base.ref + " are blocked. Opening or updating a fallback changelog PR.");
    await openChangelogPr(request, env.GITHUB_REPOSITORY, pr, description);
}

async function writeGameEntry(request, branch, pr, description) {
    const file = "/contents/" + changelogPath;
    // Re-read the file after a concurrent update so both PRs keep their entries.
    for (let attempt = 0; attempt < 5; attempt++) {
        const response = await request(file + "?ref=" + encodeURIComponent(branch));
        if (!response.ok)
            throw new Error("Could not read " + changelogPath + " in branch " + branch + " (HTTP " + response.status + ").");
        const { content, sha } = await response.json();
        const updated = appendEntry(Buffer.from(content, "base64").toString("utf8"), pr, description);
        if (updated === null) {
            console.log("PR #" + pr.number + " is already in the changelog on branch " + branch + ".");
            return true;
        }
        const result = await request(file, "PUT", {
            message: "rat-changelog: PR #" + pr.number,
            branch,
            content: Buffer.from(updated).toString("base64"),
            sha,
        });
        if (result.ok) {
            console.log("The entry for PR #" + pr.number + " was added to branch " + branch + ".");
            return true;
        }
        if ([403, 409, 422].includes(result.status)) {
            const reason = await result.text();
            const rateLimited = result.headers.get("x-ratelimit-remaining") === "0" ||
                result.headers.has("retry-after") || /rate limit/i.test(reason);
            if (!rateLimited && (result.status === 403 ||
                /GH006|GH013|protected branch|repository rule violations|changes must be made through a pull request/i.test(reason)))
                return false;
        }
        if (result.status !== 409)
            throw new Error("GitHub rejected the changelog update on " + branch + " (HTTP " + result.status + ").");
        await delay((attempt + 1) * 500 + Math.random() * 500);
    }
    throw new Error("Concurrent writes prevented the game changelog update. Retry the job.");
}

async function findChangelogPr(request, repository, base) {
    for (let page = 1; ; page++) {
        const query = new URLSearchParams({ state: "open", base, per_page: "100", page: String(page) });
        const pulls = await requireSuccess(await request("/pulls?" + query), "Could not check open PRs");
        const existing = pulls.find(({ head }) => /^rat-changelog-batch-\d+$/.test(head?.ref) &&
            head.repo?.full_name?.toLowerCase() === repository.toLowerCase());
        if (existing || pulls.length < 100)
            return existing;
    }
}

async function openChangelogPr(request, repository, pr, description) {
    const base = pr.base.ref;
    for (let attempt = 0; attempt < 3; attempt++) {
        const existing = await findChangelogPr(request, repository, base);
        if (!existing) {
            await createChangelogPr(request, pr, description);
            return;
        }

        if (!await writeGameEntry(request, existing.head.ref, pr, description))
            throw new Error("GitHub blocked writes to fallback branch " + existing.head.ref + ".");

        const current = await requireSuccess(await request("/pulls/" + existing.number), "Could not check the fallback PR");
        if (current.state === "open") {
            console.log("The entry is in the fallback PR and awaits merge. " + current.html_url);
            return;
        }
        // A maintainer can merge the batch while a new entry is being added.
        if (await writeGameEntry(request, base, pr, description))
            return;
    }
    throw new Error("The fallback PR closed during the changelog update. Retry the job.");
}

async function createChangelogPr(request, pr, description) {
    const base = pr.base.ref;
    const head = "rat-changelog-batch-" + pr.number;
    const headRef = "/git/ref/heads/" + head;
    const branch = await request(headRef);
    if (branch.status === 404) {
        const baseRef = await request("/git/ref/heads/" + base.split("/").map(encodeURIComponent).join("/"));
        if (!baseRef.ok)
            throw new Error("Could not get the reference for branch " + base + " (HTTP " + baseRef.status + ").");
        const { object: { sha } } = await baseRef.json();
        const created = await request("/git/refs", "POST", { ref: "refs/heads/" + head, sha });
        if (!created.ok)
            throw new Error("Could not create branch " + head + " (HTTP " + created.status + ").");
    } else if (!branch.ok) {
        throw new Error("Could not check branch " + head + " (HTTP " + branch.status + ").");
    }

    if (!await writeGameEntry(request, head, pr, description))
        throw new Error("GitHub blocked writes to fallback branch " + head + ".");

    const created = await request("/pulls", "POST", {
        base,
        head,
        title: "[Tweak] Update Ratgore changelog",
        body: [
            "# Описание PR",
            bilingual("Adds game changelog entries when direct writes to the target branch are blocked.", "Пополняет игровой ченджлог, когда прямая запись в целевую ветку запрещена."),
            bilingual("Source PR links are in the YAML entries.", "Ссылки на исходные PR находятся в записях YAML."),
            "",
            "## Тип PR",
            "- [x] Tweak",
            "",
            "## Лицензионное соглашение",
            "- [ ] " + claCheckbox,
        ].join("\n"),
    });
    if (created.status === 403)
        throw new Error("GitHub blocked PR creation. Check Pull requests: write and Allow GitHub Actions to create and approve pull requests.");
    if (!created.ok)
        throw new Error("Could not open the changelog PR (HTTP " + created.status + ").");
    const { html_url } = await created.json();
    console.log("Changelog PR opened. " + html_url);
}

async function postDiscord(request, number, previous, webhook, payload) {
    const url = URL.parse(webhook ?? "");
    if (url?.origin !== "https://discord.com" || !/^\/api\/(?:v\d+\/)?webhooks\/\d+\/[\w.-]+$/.test(url.pathname))
        throw new Error("Set the Discord webhook URL in RATGORE_CHANGELOG_DISCORD_WEBHOOK.");
    url.searchParams.set("with_components", "true");
    url.searchParams.set("wait", "true");
    const save = async (comment, state, text) => {
        const path = comment ? "/issues/comments/" + comment.id : "/issues/" + number + "/comments";
        const english = state === "pending" ? "Discord delivery started. If interrupted, check the channel for this PR before retrying." : state === "retry" ? "Discord rejected the post. The job can be retried." : "Changelog posted to Discord. Message ID: " + state.slice("sent:".length) + ".";
        const body = deliveryMarker + state + " -->\n" + bilingual(english, text);
        return requireSuccess(await request(path, comment ? "PATCH" : "POST", { body }), "Could not save the Discord delivery status");
    };
    const delivery = await save(previous, "pending",
        "Отправка ченджлога в Discord начата. Если запуск прервался, проверьте канал по номеру PR перед повторной отправкой.");
    const result = await fetch(url, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(payload),
        redirect: "error",
        signal: AbortSignal.timeout(30_000),
    }).catch(() => {
        throw new Error("Could not confirm publication with Discord.");
    });
    if (!result.ok) {
        if (result.status >= 400 && result.status < 500 && result.status !== 408)
            await save(delivery, "retry", "Discord отклонил публикацию. Запуск можно повторить.");
        throw new Error("Discord rejected the post (HTTP " + result.status + ").");
    }
    const { id } = await result.json();
    if (typeof id !== "string" || !/^\d+$/.test(id))
        throw new Error("Discord did not return a message ID.");
    await save(delivery, "sent:" + id, "Ченджлог опубликован в Discord. ID сообщения: " + id + ".");
    console.log("Discord confirmed publication.");
}

export async function publishChangelog(number, env) {
    const request = githubRequest(env);
    const pr = await requireSuccess(await request("/pulls/" + number), "Could not fetch the current PR");
    if (!pr?.merged)
        return;
    const description = readDescription(pr.body, pr.user.login);
    if (!description.entries.length) {
        console.log("PR #" + pr.number + " has no entries in the :cl: block.");
        return;
    }
    if (description.typeWarning) {
        console.log("Changelog skipped. " + description.typeWarning);
        return;
    }
    const delivery = await findBotComment(request, number, deliveryMarker);
    if (delivery?.body.startsWith(deliveryMarker + "sent:")) {
        console.log("The changelog was already posted to Discord. " + delivery.html_url);
        return;
    }
    if (delivery && !delivery.body.startsWith(deliveryMarker + "retry -->"))
        throw new Error("The previous Discord delivery is unknown. Check the delivery record in PR #" + number + ".");

    await updateGameChangelog(pr, description, env);
    const payload = discordPayload(pr, description);
    await postDiscord(request, number, delivery, env.RATGORE_CHANGELOG_DISCORD_WEBHOOK, payload);
}

if (import.meta.main) {
    const { number } = JSON.parse(await readFile(process.env.GITHUB_EVENT_PATH, "utf8"));
    await publishChangelog(number, process.env);
}
