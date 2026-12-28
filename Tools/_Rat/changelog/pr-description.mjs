export const claCheckbox = "Я прочитал(а) и принимаю условия [Contributor License Agreement](https://github.com/ss14-art/viberat/blob/main/CLA.TXT).";
const entryTypes = { add: "Add", remove: "Remove", fix: "Fix", tweak: "Tweak" };

export function readDescription(body, login) {
    let section = "";
    let fence;
    let inChangelog = false;
    let author = login;
    let acceptsCla = false;
    const types = [];
    const entries = [];
    const media = [];

    for (const line of (body ?? "").replace(/<!--[^]*?(?:-->|$)/g, "").split(/\r?\n/)) {
        const code = line.match(/^ {0,3}(`{3,}|~{3,})(.*)$/);
        if (code) {
            if (!fence)
                fence = code[1];
            else if (code[1].startsWith(fence) && !code[2].trim())
                fence = undefined;
            continue;
        }
        if (fence || /^(?: {4}| {0,3}\t)/.test(line))
            continue;

        const heading = line.match(/^ {0,3}(#{1,6})\s+(.+?)\s*#*\s*$/);
        if (heading) {
            inChangelog = false;
            if (heading[1].length <= 2)
                section = heading[2].toLowerCase();
            continue;
        }

        const marker = line.match(/^\s*(?::cl:|🆑)(?:\s+(.*?))?\s*$/i);
        if (marker) {
            section = "";
            if (!entries.length) {
                inChangelog = true;
                author = marker[1] || login;
            }
            continue;
        }

        const checked = line.match(/^ {0,3}[-*+]\s+\[x\]\s+(.+?)\s*$/i)?.[1];
        if (section === "тип pr" && /^(feature|fix|tweak)$/i.test(checked ?? ""))
            types.push(checked);
        if (section === "лицензионное соглашение" && checked?.startsWith("Я прочитал(а) и принимаю условия [Contributor License Agreement](") && /\/CLA\.TXT\)\.$/i.test(checked))
            acceptsCla = true;
        if (section === "медиа")
            media.push(line);

        if (inChangelog) {
            const entry = line.match(/^\s*(?:[-*+]\s*)?(add|remove|fix|tweak):[ \t]*(\S.*?)\s*$/i);
            if (entry)
                entries.push({ type: entryTypes[entry[1].toLowerCase()], message: entry[2] });
        }
    }

    const typeWarning = types.length === 1 ? "" : types.length === 0
        ? "No change type is selected in the PR type section. Select one of Feature, Fix or Tweak."
        : "Multiple PR types are selected. Keep exactly one of Feature, Fix or Tweak.";
    const typeWarningRu = types.length === 1 ? "" : types.length === 0
        ? "В разделе «Тип PR» не выбран тип изменения. Отметьте один пункт из Feature, Fix и Tweak."
        : "В разделе «Тип PR» выбрано несколько пунктов из Feature, Fix и Tweak. Оставьте одну отметку.";
    return { author, acceptsCla, typeWarning, typeWarningRu, entries, media: media.join("\n") };
}
