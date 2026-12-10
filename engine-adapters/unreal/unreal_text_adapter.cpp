#include <filesystem>
#include <fstream>
#include <iostream>
#include <regex>
#include <string>

namespace fs = std::filesystem;

// Extracts readable Unreal loose localization/config text for the managed host.
// Binary PAK/IoStore and .locres are handled by the CUE4Parse-backed C# core.
int main(int argc, char** argv) {
    if (argc != 3) {
        std::cerr << "usage: unreal_text_adapter <game-root> <output-list>\n";
        return 2;
    }
    const fs::path root = fs::weakly_canonical(argv[1]);
    std::ofstream out(argv[2], std::ios::binary);
    if (!out) return 3;
    const std::regex wanted(R"(\.(ini|int|json|csv|po|pot|txt)$)", std::regex::icase);
    std::size_t count = 0;
    for (const auto& entry : fs::recursive_directory_iterator(root, fs::directory_options::skip_permission_denied)) {
        if (!entry.is_regular_file()) continue;
        const auto relative = fs::relative(entry.path(), root).generic_string();
        if (!std::regex_search(relative, wanted)) continue;
        out << relative << '\n';
        if (++count >= 50000) break;
    }
    return out.good() ? 0 : 4;
}
