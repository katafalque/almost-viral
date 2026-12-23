#!/bin/zsh
# Serial Codex generation runner. Usage: run_gen.sh name1 [name2 ...]
ROOT=/Users/alperen/Documents/Katafalk/Influence
W=$ROOT/.claude/plans/review/ui-pixel-phase1/work
REFS=$ROOT/.claude/art-bible/refs
GEN=$W/gen
mkdir -p "$GEN"

for NAME in "$@"; do
  OUT=$GEN/$NAME.png
  LOG=$GEN/$NAME.log
  rm -f "$OUT"
  {
    cat "$W/prompts/style_block.txt"
    echo ""
    cat "$W/prompts/$NAME.txt"
    echo ""
    echo "Render the background as one flat solid pure magenta #FF00FF. Save the result PNG to $OUT"
  } > "$GEN/$NAME.prompt.txt"

  echo "=== $NAME start $(date +%H:%M:%S) ===" >> "$GEN/batch.log"
  cat "$GEN/$NAME.prompt.txt" | codex exec -C "$ROOT" -s workspace-write --skip-git-repo-check \
      -i "$REFS/pixel_style_master.png" -i "$REFS/pixel_char_master.png" -i "$REFS/game_current.jpeg" \
      > "$LOG" 2>&1 &
  PID=$!
  ELAPSED=0
  while [ $ELAPSED -lt 420 ]; do
    if [ -s "$OUT" ]; then sleep 5; break; fi
    if ! kill -0 $PID 2>/dev/null; then break; fi
    sleep 15; ELAPSED=$((ELAPSED+15))
  done
  if kill -0 $PID 2>/dev/null; then
    if [ ! -s "$OUT" ]; then kill $PID 2>/dev/null; echo "TIMEOUT $NAME" >> "$GEN/batch.log"; fi
    wait $PID 2>/dev/null
  fi
  if [ -s "$OUT" ]; then echo "OK $NAME $(date +%H:%M:%S)" >> "$GEN/batch.log"; else echo "FAIL $NAME $(date +%H:%M:%S)" >> "$GEN/batch.log"; fi
  sleep 30
done
echo "BATCH DONE $(date +%H:%M:%S)" >> "$GEN/batch.log"
