#include <cctype>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <regex>
#include <string>

namespace fs = std::filesystem;

// Lists CryEngine localization XML/CSV sources without touching game files.
int main(int argc, char** argv) {
    if (argc != 3) {
        std::cerr << "usage: cryengine_xml_adapter <game-root> <output-list>\n";
        return 2;
    }
    const fs::path root = fs::weakly_canonical(argv[1]);
    std::ofstream out(argv[2], std::ios::binary);
    if (!out) return 3;
    std::size_t count = 0;
    for (const auto& entry : fs::recursive_directory_iterator(root, fs::directory_options::skip_permission_denied)) {
        if (!entry.is_regular_file()) continue;
        auto ext = entry.path().extension().string();
        for (auto& ch : ext) ch = static_cast<char>(std::tolower(static_cast<unsigned char>(ch)));
        if (ext == ".xml" || ext == ".csv" || ext == ".ini" || ext == ".pak") {
            out << fs::relative(entry.path(), root).generic_string() << '\n';
            if (++count >= 50000) break;
        }
    }
    return out.good() ? 0 : 4;
}
