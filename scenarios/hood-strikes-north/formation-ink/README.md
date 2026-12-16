# 0.7.6 — Formation Ink

A visual-only refinement of existing joined brigade seams for Hood Strikes North. A steady join is a continuous steel-blue or bone rule. A strained join is three brass stitches. A buckled join has two angled rust marks and an open center. The dark keyline and differing silhouettes improve contrast without depending on hue. The observer still sees enemy stress only where both linked counters are visible.

The renderer uses the joined tile pair already identified by the formation graph. It does not recover a neighbor by interpreting the width of a drawing instruction. The line-pressure damage, strain, combat modifiers, visibility limits, command reach, and selection rules are unchanged. This release overlays only HSN.FieldCommand.dll and the manifest onto 0.7.5; no scenario, unit graphic, or field-order change.

To reproduce, layer the three source files in Port/Runtime over the verified Hood Field Command port. Build the project against the same Hex of Steel 8.5.2 references. Run the existing Spring tests with the extra seam tests and use pack_lines.py (HSN_FIELD_BASE points to the unmodified 0.7.5 Field Command source). The offline proof uses the original Bradley and Lane art. It is not a Steam capture.
