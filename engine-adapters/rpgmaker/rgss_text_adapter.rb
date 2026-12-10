# frozen_string_literal: true
# Read-only RPG Maker XP/VX/VX Ace (RGSS) string extractor.
# Uses Ruby's standard library only and never evaluates game scripts.

module PgtRgssTextAdapter
  STRING_CALL = /\b(?:pbMessage|msgbox|message|print)\s*\(\s*["']((?:\\.|[^"'])*)["']/
  VOCAB_ASSIGN = /\bVocab::[A-Z0-9_]+\s*=\s*["']((?:\\.|[^"'])*)["']/

  def self.extract(source, filename = "")
    rows = []
    source.each_line.with_index(1) do |line, line_number|
      [STRING_CALL, VOCAB_ASSIGN].each do |pattern|
        line.to_enum(:scan, pattern).each do
          match = Regexp.last_match
          rows << { file: filename, line: line_number, text: match[1] }
        end
      end
    end
    rows
  end
end
