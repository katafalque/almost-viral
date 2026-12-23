#!/bin/zsh
# R3 stage-2 round-1 driver: serial codex exec calls, one image per session.
ROOT=/Users/alperen/Documents/Katafalk/Influence
WORK=$ROOT/.claude/plans/review/room-hud-v2/work-r3s2
STYLE=$ROOT/.claude/art-bible/refs/pixel_style_master.png
SHELLREF=$ROOT/.claude/plans/review/room-hud-v2/concepts-r3/concept1_shell.png

run_gen() {
  local name=$1
  local guide=$2
  local size prompt
  size=$(head -1 "$WORK/raw/$name.prompt.txt" | sed 's/size: //')
  prompt=$(tail -n +3 "$WORK/raw/$name.prompt.txt")
  local -a args
  args=(-i "$STYLE" -i "$SHELLREF")
  if [ -n "$guide" ]; then args+=(-i "$WORK/raw/$guide"); fi
  echo "=== $name start $(date)" >> "$WORK/logs/driver.log"
  codex exec -C "$WORK" -s workspace-write --skip-git-repo-check "${args[@]}" -- \
    "Use the image generation tool to generate this image at size $size: $prompt Save the resulting PNG to $WORK/raw/$name.png" \
    > "$WORK/logs/$name.log" 2>&1
  echo "=== $name done rc=$? exists=$([ -f $WORK/raw/$name.png ] && echo yes || echo no) $(date)" >> "$WORK/logs/driver.log"
  sleep 25
}

run_gen shell ""
run_gen bed ""
run_gen desk ""
run_gen chair ""
run_gen shelf ""
run_gen rug ""
run_gen plant ""
run_gen phone_t2 ""
run_gen garland ""
run_gen ringlights_1x2 guide_1x2_tall.png
run_gen gear_3x3 guide_3x3.png
run_gen plaques_2x2 guide_2x2.png
run_gen frames_2x2 guide_2x2.png
echo "=== DRIVER COMPLETE $(date)" >> "$WORK/logs/driver.log"
