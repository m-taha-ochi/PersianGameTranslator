/* RPG Maker MV/MZ database text extractor. Node-free; usable in browser tooling or the host. */
"use strict";

function collectRpgMakerText(value, path = "$", output = []) {
    if (typeof value === "string") {
        if (value.trim()) output.push({ path, text: value });
        return output;
    }
    if (Array.isArray(value)) {
        value.forEach((item, index) => collectRpgMakerText(item, path + "[" + index + "]", output));
    } else if (value && typeof value === "object") {
        for (const [key, child] of Object.entries(value)) {
            if (["note", "description", "message", "name", "nickname", "profile",
                 "displayName", "message1", "message2", "message3", "message4"].includes(key)) {
                collectRpgMakerText(child, path + "." + key, output);
            } else if (Array.isArray(child) || (child && typeof child === "object")) {
                collectRpgMakerText(child, path + "." + key, output);
            }
        }
    }
    return output;
}

if (typeof module !== "undefined") module.exports = { collectRpgMakerText };
