-- Defold localization helper: extract msg.set_text and gui.set_text literal arguments.
-- Standard Lua; no third-party modules and no project file modifications.
local M = {}

function M.extract(source, filename)
    local rows = {}
    local line_number = 0
    for line in (source .. "\n"):gmatch("(.-)\n") do
        line_number = line_number + 1
        for literal in line:gmatch("msg%.set_text%s*%([^,]+,%s*['\"]([^'\"]+)['\"]") do
            rows[#rows + 1] = { file = filename or "", line = line_number, text = literal }
        end
        for literal in line:gmatch("gui%.set_text%s*%([^,]+,%s*['\"]([^'\"]+)['\"]") do
            rows[#rows + 1] = { file = filename or "", line = line_number, text = literal }
        end
    end
    return rows
end

return M
