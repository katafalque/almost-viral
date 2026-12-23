#!/bin/zsh
ROOT=/Users/alperen/Documents/Katafalk/Influence
WORK=$ROOT/.claude/plans/review/room-hud-v2/work-r3s2
STYLE=$ROOT/.claude/art-bible/refs/pixel_style_master.png
SHELLREF=$ROOT/.claude/plans/review/room-hud-v2/concepts-r3/concept1_shell.png
name=desk_r3
size=$(head -1 "$WORK/raw/$name.prompt.txt" | sed 's/size: //')
prompt=$(tail -n +3 "$WORK/raw/$name.prompt.txt")
echo "=== $name start $(date)" >> "$WORK/logs/driver.log"
codex exec -C "$WORK" -s workspace-write --skip-git-repo-check -i "$STYLE" -i "$SHELLREF" -- \
  "Use the image generation tool to generate this image at size $size: $prompt Save the resulting PNG to $WORK/raw/$name.png" \
  > "$WORK/logs/$name.log" 2>&1
echo "=== $name done rc=$? exists=$([ -f $WORK/raw/$name.png ] && echo yes || echo no) $(date)" >> "$WORK/logs/driver.log"
echo "=== DRIVER R3 COMPLETE $(date)" >> "$WORK/logs/driver.log"
