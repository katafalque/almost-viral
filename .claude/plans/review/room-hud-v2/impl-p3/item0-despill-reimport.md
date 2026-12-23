# Item 0 — despilled prop re-import (fold-in from P2d)

- Sources: `mockups-r3/props/` (27 despilled props) + `phase3-assets/spr_prop_bed_front.png`
  (refreshed post-despill). Pre-copy check: all 27 + bed_front differed from the
  imported assets by md5 (despill is real). `spr_decor_plaque_1m.png` md5-differs but
  is **pixel-identical** (diff bbox None) — the despill pass re-encoded the PNG while
  leaving its 4 exempted gem pixels untouched, exactly as despill_report.md documents.
- Overwrote all 28 PNGs IN PLACE under `Assets/_Game/Art/Pixel/Props/`; `.meta` files
  untouched (aggregate sha256 of all 28 .meta identical before/after; see
  item0-guid-check.txt). Room shell not touched (0 contamination per despill report).
- GUID spot-checks (before / after copy / after AssetDatabase.Refresh — all identical):
  spr_prop_desk 43da56c5..., spr_prop_plant a9566737..., spr_decor_plaque_1m
  5e035591..., spr_prop_bed_front 47498c76...
- Suite after refresh: **559/559** (tests-item0-559.xml) — pre-existing baseline held
  before any Phase-3 code landed.
- Fringe-gone proof: `fringe_check_desk_100pct.png` (desk + plant + character close-up
  crop at 100% device scale, camX 341) — eyes-on clean AND machine-checked with the
  despill classifier band (hue 290-335, chroma>10, r>=b-2): **0 pixels** in-band in
  the crop.
- Console note: `AssetDatabase.Refresh()` invoked through the CLI eval path emitted a
  batch of 30 identical Unity-internal Asserts ("currentFileSystemTime.ticks != 0",
  Temp/FSTimeGet-*) — stack-traced to the Pipeline eval dispatcher, not to any asset;
  did not recur on subsequent imports/test runs/domain reloads; final console is
  clean (console-clean.txt: only the known Account-API warning + test-runner Logs).
