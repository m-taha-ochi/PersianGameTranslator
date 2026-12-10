/// @function pgt_extract_gml_literals(source)
/// @description Extracts quoted string literals from GameMaker Language source.
/// @param {String} source
/// @returns {Array<String>}
function pgt_extract_gml_literals(source) {
    var result = [];
    var length = string_length(source);
    var index = 1;
    while (index <= length) {
        var ch = string_char_at(source, index);
        if (ch == '"') {
            index += 1;
            var value = "";
            var closed = false;
            while (index <= length) {
                ch = string_char_at(source, index);
                if (ch == '\\' && index < length) {
                    index += 1;
                    value += string_char_at(source, index);
                } else if (ch == '"') {
                    closed = true;
                    break;
                } else {
                    value += ch;
                }
                index += 1;
            }
            if (closed && string_length(string_trim(value)) > 0) array_push(result, value);
        }
        index += 1;
    }
    return result;
}
