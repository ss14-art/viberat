import { readFile } from "node:fs/promises";
import { findBotComment, githubRequest, requireSuccess } from "./github-api.mjs";
import { readDescription } from "./pr-description.mjs";
import { bilingual } from "./messages.mjs";

const commentMarker = "<!-- rat-pr-check -->";

export function feedback({ typeWarning, typeWarningRu, acceptsCla }) {
    const english = [];
    const russian = [];
    if (typeWarning) {
        english.push(typeWarning + " This selection is needed to publish the changelog.");
        russian.push(typeWarningRu + " Эта отметка нужна для публикации ченджлога.");
    }
    if (!acceptsCla) {
        english.push("CLA acceptance is missing. Read the agreement and check the box if you accept it. A maintainer should verify this before merging.");
        russian.push("В разделе «Лицензионное соглашение» нет подтверждения CLA. Ознакомьтесь с соглашением и поставьте галочку, если принимаете его условия. Сопровождающему нужно проверить это перед слиянием.");
    }
    const format = (heading, items) => heading + (items.length ? "\n" + items.map((item) => "- " + item).join("\n") : "");
    return bilingual(
        format(english.length ? "Check the PR description." : "The PR description is valid. One type is selected and the CLA is accepted.", english),
        format(russian.length ? "Проверьте описание PR." : "Описание PR в порядке. Отмечен один тип и подтверждено лицензионное соглашение.", russian),
    );
}

export async function check(number, env) {
    const request = githubRequest(env);
    const pr = await requireSuccess(await request("/pulls/" + number), "Could not read the PR");
    if (pr.state !== "open")
        return true;
    const description = readDescription(pr.body, pr.user.login);
    const { typeWarning, acceptsCla } = description;
    const message = feedback(description);
    console.log(message);

    const existing = await findBotComment(request, number, commentMarker);
    const body = commentMarker + "\n" + message;
    if (existing && existing.body !== body)
        await requireSuccess(await request("/issues/comments/" + existing.id, "PATCH", { body }), "Could not update the check comment");
    else if (!existing && (typeWarning || !acceptsCla))
        await requireSuccess(await request("/issues/" + number + "/comments", "POST", { body }), "Could not post the check comment");

    return acceptsCla;
}

if (import.meta.main) {
    const { number } = JSON.parse(await readFile(process.env.GITHUB_EVENT_PATH, "utf8"));
    if (!await check(number, process.env))
        process.exitCode = 1;
}
