/// @function pgt_extract_gml_literals(source)
/// @description Returns string literals passed to common GameMaker text/draw functions.
/// @param {String} source
/// @returns {Array<String>}
function pgt_extract_gml_literals(source) {
    var result = [];
    var pattern = @"(?:draw_text|show_message|message_text|scr_localize)\s*\(\s*""([^""]+)""";
    var cursor = 1;
    var found = string_pos(pattern, source);
    while (found > 0) {
        var tail = string_copy(source, found, string_length(source) - found + 1);
        var match = string_pos('"', tail);
        if (match <= 0) break;
        var end_match = string_pos('"', string_copy(tail, match + 1, string_length(tail)));
        if (end_match <= 0) break;
        array_push(result, string_copy(tail, match + 1, end_match - 1));
        cursor = found + match + end_match;
        source = string_copy(source, cursor, string_length(source) - cursor + 1);
        found = string_pos(pattern, source);
    }
    return result;
}
