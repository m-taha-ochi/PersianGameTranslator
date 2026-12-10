/* Construct 3 project JSON text collector. */
"use strict";

function collectConstructText(project) {
    const results = [];
    const seen = new Set();
    function visit(node, path) {
        if (!node || typeof node !== "object") return;
        if (Array.isArray(node)) {
            node.forEach((item, index) => visit(item, path + "[" + index + "]"));
            return;
        }
        for (const [key, value] of Object.entries(node)) {
            const next = path + "." + key;
            if (typeof value === "string" && /^(text|caption|tooltip|label|placeholder|dialogue|message)$/i.test(key) && value.trim()) {
                const identity = next + "\0" + value;
                if (!seen.has(identity)) {
                    seen.add(identity);
                    results.push({ path: next, text: value });
                }
            } else if (value && typeof value === "object") visit(value, next);
        }
    }
    visit(project, "$");
    return results;
}

if (typeof module !== "undefined") module.exports = { collectConstructText };
