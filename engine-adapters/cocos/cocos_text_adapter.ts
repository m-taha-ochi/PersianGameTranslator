/** Cocos Creator TypeScript localization helper. Extracts explicit localization keys. */
export interface CocosTextEntry { file: string; line: number; key: string; }

const KEY_CALL = /(?:localize|i18n\.t|t)\s*\(\s*["']([^"']+)["']\s*\)/g;

export function extractCocosKeys(source: string, file = ""): CocosTextEntry[] {
    const entries: CocosTextEntry[] = [];
    const lines = source.split(/\r?\n/);
    lines.forEach((line, index) => {
        KEY_CALL.lastIndex = 0;
        let match: RegExpExecArray | null;
        while ((match = KEY_CALL.exec(line)) !== null) {
            entries.push({ file, line: index + 1, key: match[1] });
        }
    });
    return entries;
}
