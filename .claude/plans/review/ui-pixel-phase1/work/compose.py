import sys
from PIL import Image
S="/private/tmp/claude-501/-Users-alperen-Documents-Katafalk-Influence/94728902-853d-4e3c-823f-36766368bd17/scratchpad"
K="/Users/alperen/Documents/Katafalk/Influence/.claude/plans/review/ui-pixel-phase1/kit"
R="/Users/alperen/Documents/Katafalk/Influence/.claude/plans/review/ui-pixel-phase1"

def scale9(img, tw, th, b):
    w,h = img.size
    out = Image.new("RGBA",(tw,th),(0,0,0,0))
    # corners
    out.paste(img.crop((0,0,b,b)),(0,0))
    out.paste(img.crop((w-b,0,w,b)),(tw-b,0))
    out.paste(img.crop((0,h-b,b,h)),(0,th-b))
    out.paste(img.crop((w-b,h-b,w,h)),(tw-b,th-b))
    # edges
    top = img.crop((b,0,b+1,b)).resize((tw-2*b,b), Image.NEAREST)
    bot = img.crop((b,h-b,b+1,h)).resize((tw-2*b,b), Image.NEAREST)
    lef = img.crop((0,b,b,b+1)).resize((b,th-2*b), Image.NEAREST)
    rig = img.crop((w-b,b,w,b+1)).resize((b,th-2*b), Image.NEAREST)
    out.paste(top,(b,0)); out.paste(bot,(b,th-b)); out.paste(lef,(0,b)); out.paste(rig,(tw-b,b))
    cen = img.crop((b,b,b+1,b+1)).resize((tw-2*b,th-2*b), Image.NEAREST)
    out.paste(cen,(b,b))
    return out

def L(name): return Image.open(f"{K}/{name}.png").convert("RGBA")

base = Image.open(f"{S}/game_grid_base.png").convert("RGBA")
W,H = base.size  # 258x567
scr = base.copy()
def put(img, x, y): scr.alpha_composite(img, (x, y))

panel = L("ui_panel_frame")
put(L("ui_topbar"), 0, 0)
put(L("icon_plus"), 212, 6)
put(L("icon_profile"), 234, 6)
# burst frames over room right of character
put(L("fx_heart_burst_01"), 148, 150)
put(L("fx_heart_burst_02"), 176, 132)
put(L("fx_heart_burst_03"), 208, 150)
# post card
put(scale9(panel, 234, 88, 8), 12, 340)
put(L("icon_topic_gaming"), 22, 350)
put(L("icon_topic_cooking"), 54, 350)
put(L("icon_topic_fitness"), 86, 350)
put(L("icon_day_chip"), 206, 352)
put(L("icon_heart_outline"), 22, 400)
put(L("icon_heart_filled"), 46, 400)
put(L("icon_share"), 70, 400)
# score card
put(scale9(panel, 234, 74, 8), 12, 436)
pf, pe = L("ui_score_pip"), L("ui_score_pip_empty")
for i in range(10):
    put(pf if i < 7 else pe, 24 + i*10, 450)
for i in range(10):
    put(pf if i < 4 else pe, 24 + i*10, 468)
put(scale9(L("ui_chip_overdone"), 56, 16, 5), 150, 486)
# buttons
put(scale9(L("ui_btn_primary"), 112, 24, 8), 12, 516)
put(scale9(L("ui_btn_primary_pressed"), 112, 24, 8), 134, 516)
put(scale9(L("ui_btn_secondary"), 117, 24, 8), 12, 543)
put(scale9(L("ui_btn_secondary_pressed"), 117, 24, 8), 129, 543)

scr.save(f"{S}/sheet_1x.png")
scr.resize((W*2, H*2), Image.NEAREST).save(f"{R}/contact_sheet_over_game.png")
scr.resize((W*4, H*4), Image.NEAREST).save(f"{R}/contact_sheet_over_game_4x.png")
print("sheet done")
