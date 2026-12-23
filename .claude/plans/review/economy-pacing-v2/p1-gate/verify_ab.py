"""Orchestrator gate verification for SPEC-economy-costs (A) and SPEC-economy-income (B).
Recomputes every number independently from the SHIPPED Core formulas, not the spec's prose."""
import math

# ---- BalanceConfig.Default() (verified against Core/BalanceConfig.cs) ----
POST_LIFETIME = 14
FOLLOWER_REACH_RATE = 0.40
DISCOVERY_FLAT = 40.0
DISCOVERY_COEF = 22.0
QUALITY_FLOOR = 0.20
QUALITY_GAIN = 0.002
RNG_MIN, RNG_SPAN = 0.85, 0.30
CURVE = [210,270,165,110,75,52,36,26,18,13,9,7,5,4]
CONV_BASE, CONV_SOFTCAP = 0.10, 5000.0
CONV_QFLOOR, CONV_QGAIN = 0.60, 0.40
TICKS_PER_DAY = 8
# EconomyConfig
RATE_BASE, RATE_BONUS, RATE_HALF = 60_000, 90_000, 4_000
# CreationConfig.Default()
EFFORT_YIELD = [0.0,1.6,3.0,4.2,5.2,6.0,6.6,7.0,7.2]
CATEGORY_FLOOR = 1.0
BASE_POINTS, BASE_CAP = 12, 6
STRONG = 1150
FRESHNESS_W = 250

def rha(v):
    return math.floor(v+0.5) if v >= 0 else math.ceil(v-0.5)

def M(S): return QUALITY_FLOOR + QUALITY_GAIN*S*S
def R(F, scale=1.0): return F*FOLLOWER_REACH_RATE + scale*(DISCOVERY_FLAT + DISCOVERY_COEF*math.sqrt(F))
def rate(F): return RATE_BASE + (RATE_BONUS*F)//(F+RATE_HALF)
def qB(S): return CONV_QFLOOR + CONV_QGAIN*(S/30.0)
def conv_rate(F): return CONV_BASE*CONV_SOFTCAP/(CONV_SOFTCAP+F)
def total_likes(S, F, scale=1.0, x=1.0, T=1.0, B=1.0, H=1.0):
    return max(1, int(rha(M(S)*R(F,scale)*x*T*B*H)))

def largest_remainder(total, weights):
    s = sum(weights)
    base = [total*w//s for w in weights]
    rem = total - sum(base)
    fr = sorted(range(len(weights)), key=lambda i: (-(total*weights[i] % s), i))
    for i in range(rem): base[fr[i]] += 1
    return base

# ---- score model ----
FORMATS = {
 'vlog':     dict(w=dict(C=200,V=175,P=100,E=275), b=dict(C=0.0,V=0.0,P=-0.3,E=0.5)),
 'tutorial': dict(w=dict(C=125,V=175,P=300,E=150), b=dict(C=0.0,V=0.0,P=0.5,E=-0.5)),
}
def cat_score(points, bias, baseline, aff=STRONG, jitterU=0.5):
    raw = CATEGORY_FLOOR + EFFORT_YIELD[min(points,8)]*(aff/1000.0) + bias + baseline
    raw += (jitterU-0.5)*1.0
    return max(1, min(10, rha(raw)))

def score_sum(fmt, alloc, baselines, freshness=10):
    f = FORMATS[fmt]
    sc = {k: cat_score(alloc.get(k,0), f['b'][k], baselines.get(k,0.0)) for k in 'CVPE'}
    sc['F'] = freshness
    perm = (f['w']['C']*sc['C'] + FRESHNESS_W*sc['F'] + f['w']['V']*sc['V']
            + f['w']['P']*sc['P'] + f['w']['E']*sc['E'])
    S = max(3, min(30, rha(3.0*perm/1000.0)))
    return sc, perm, S

TIERS = {
 'scrappy':  dict(cost=0,  pts=0, base=0.0, outcomes=[(1000,0)]),
 'standard': dict(cost=25, pts=1, base=0.3, outcomes=[(250,15),(750,0)]),
 'premium':  dict(cost=80, pts=3, base=0.9, outcomes=[(150,120),(350,40),(500,-10)]),
}
BASE_COST = dict(vlog=0, challenge=5, story=10, review=14, tutorial=18)

def best_alloc(fmt, budget, tier):
    """Brute force the true best allocation (caps 6, Freshness not allocatable)."""
    t = TIERS[tier]; bl = {'V': t['base'], 'P': t['base']}
    best = None
    for c in range(0, min(BASE_CAP, budget)+1):
        for v in range(0, min(BASE_CAP, budget-c)+1):
            for p in range(0, min(BASE_CAP, budget-c-v)+1):
                e = budget-c-v-p
                if e < 0 or e > BASE_CAP: continue
                sc, perm, S = score_sum(fmt, dict(C=c,V=v,P=p,E=e), bl)
                if best is None or perm > best[1]:
                    best = (dict(C=c,V=v,P=p,E=e), perm, S, sc)
    return best

FAIL = []
def check(label, got, want, tol=0):
    ok = (abs(got-want) <= tol) if isinstance(want,(int,float)) else (got==want)
    if not ok: FAIL.append(f"{label}: got {got!r} want {want!r}")
    print(f"{'OK ' if ok else 'FAIL'} {label}: {got!r}" + ("" if ok else f"  (spec says {want!r})"))

print("="*78); print("SPEC A §6.1 — score ladders"); print("="*78)
LADDER = {
 ('vlog','scrappy'):  (dict(C=6,V=0,P=0,E=6), 7050, 21),
 ('vlog','standard'): (dict(C=6,V=1,P=0,E=6), 7400, 22),
 ('vlog','premium'):  (dict(C=6,V=3,P=0,E=6), 8200, 25),
 ('tutorial','scrappy'):  (dict(C=0,V=6,P=6,E=0), 7050, 21),
 ('tutorial','standard'): (dict(C=1,V=6,P=6,E=0), 7300, 22),
 ('tutorial','premium'):  (dict(C=3,V=6,P=6,E=0), 7975, 24),
}
for (fmt,tier),(alloc,perm_w,S_w) in LADDER.items():
    t = TIERS[tier]
    sc, perm, S = score_sum(fmt, alloc, {'V':t['base'],'P':t['base']})
    check(f"{fmt}/{tier} sumPermille", perm, perm_w)
    check(f"{fmt}/{tier} S", S, S_w)
    check(f"{fmt}/{tier} M", round(M(S),4), round(M(S_w),4))
    budget = BASE_POINTS + t['pts']
    check(f"{fmt}/{tier} budget spent", sum(alloc.values()), budget)
    ba, bperm, bS, _ = best_alloc(fmt, budget, tier)
    if bperm > perm:
        FAIL.append(f"{fmt}/{tier} NOT optimal: spec {alloc}->{perm} but {ba}->{bperm} (S {bS})")
        print(f"  !! spec allocation is NOT optimal: {ba} -> perm {bperm}, S {bS}")
    else:
        print(f"     (optimality confirmed: no allocation beats {perm})")

print(); print("="*78); print("SPEC A §6 — follower levels: R, rate"); print("="*78)
for F, R_w, rate_w in [(200,431.1269837220809,64285),(4000,3031.402170474087,105000),(40000,20440.0,141818)]:
    check(f"R({F})", round(R(F),10), round(R_w,10))
    check(f"rate({F})", rate(F), rate_w)

print(); print("="*78); print("SPEC A §6.2 — Vlog likes & cash"); print("="*78)
VLOG_EXP = {
 200:   dict(scrappy=[(466,29)], standard=[(504,32),(579,37)], premium=[(563,36),(875,56),(1375,88)]),
 4000:  dict(scrappy=[(3280,344)], standard=[(3541,371),(4072,427)], premium=[(3956,415),(6154,646),(9670,1015)]),
 40000: dict(scrappy=[(22116,3136)], standard=[(23874,3385),(27455,3893)], premium=[(26674,3782),(41493,5884),(65204,9247)]),
}
for F, per_tier in VLOG_EXP.items():
    for tier, rows in per_tier.items():
        S = LADDER[('vlog',tier)][2]
        outs = TIERS[tier]['outcomes']
        # spec lists premium as overcooked, solid, blessed (ascending likes); reorder
        order = {'scrappy':[0],'standard':[1,0],'premium':[2,1,0]}[tier]
        for row_i, oi in enumerate(order):
            pct = outs[oi][1]
            lk = total_likes(S, F, B=1.0+pct/100.0)
            cash = lk*rate(F)//1_000_000
            lk_w, cash_w = rows[row_i]
            check(f"vlog F={F} {tier} out{pct:+d} likes", lk, lk_w)
            check(f"vlog F={F} {tier} out{pct:+d} cash", cash, cash_w)

print(); print("="*78); print("SPEC A §2.2 — E[reach] and §6.4 EV claims"); print("="*78)
for tier, want in [('scrappy',1.000),('standard',1.0375),('premium',1.270)]:
    ev = sum(p/1000*(1+pct/100) for p,pct in TIERS[tier]['outcomes'])
    check(f"E[reach] {tier}", round(ev,6), want, tol=1e-9)

def ev_net(fmt, F, tier):
    S = LADDER[(fmt,tier)][2]
    cost = BASE_COST[fmt] + TIERS[tier]['cost']
    ev = 0.0
    for p,pct in TIERS[tier]['outcomes']:
        lk = total_likes(S,F,B=1.0+pct/100.0)
        ev += (p/1000)*(lk*rate(F)//1_000_000)
    return ev - cost, ev

for F, tier, want in [(200,'scrappy',29.00),(200,'standard',8.25),(200,'premium',-29.20),
                      (4000,'scrappy',344.0),(4000,'standard',360.0),(4000,'premium',505.85),
                      (40000,'scrappy',3136.0),(40000,'standard',3487.0),(40000,'premium',5257.45)]:
    net,_ = ev_net('vlog',F,tier)
    check(f"vlog F={F} {tier} E[$] net", round(net,2), want, tol=0.01)

print(); print("="*78); print("SPEC A §6.3 — Tutorial E[$] net"); print("="*78)
for F, tier, want in [(200,'scrappy',11.0),(200,'standard',-9.75),(200,'premium',-51.0),
                      (4000,'scrappy',326.0),(4000,'standard',342.0),(4000,'premium',448.10),
                      (40000,'scrappy',3118.0),(40000,'standard',3469.0),(40000,'premium',4878.90)]:
    net,_ = ev_net('tutorial',F,tier)
    check(f"tutorial F={F} {tier} E[$] net", round(net,2), want, tol=0.01)

print(); print("="*78); print("SPEC A §4 / G2 — anti-softlock cheapest total"); print("="*78)
cheapest = min(BASE_COST.values()) + min(t['cost'] for t in TIERS.values())
check("CheapestTotal(formats,tiers)", cheapest, 0)
check("free tier is index 0 and costs 0", TIERS['scrappy']['cost'], 0)

print(); print("="*78); print("SPEC A §2.4 — budget/cap coherence"); print("="*78)
for gear,mast,tier,bud_w in [(0,0,'scrappy',12),(0,0,'premium',15),(3,3,'premium',21),(7,3,'premium',25)]:
    bud = BASE_POINTS + gear + mast + TIERS[tier]['pts']
    check(f"budget gear{gear}/mast{mast}/{tier}", bud, bud_w)
# caps: 4 allocatable categories x 6 base (+gear cap bonus), MaxCategoryCap 8
for caps_sum, bud in [(24,12),(24,15),(27,21),(30,25)]:
    if bud > caps_sum: FAIL.append(f"cap coherence broken: budget {bud} > caps {caps_sum}")
print(f"OK  cap coherence: 12<=24, 15<=24, 21<=27, 25<=30")

print(); print("="*78); print("SPEC B §3.4 — consequence-week malus table"); print("="*78)
MIN_EFF = 5
def apply_burnout(S_raw, permille): return max(MIN_EFF, rha(S_raw*permille/1000.0))
for S_raw,k,burn,perm_w,Seff_w,M_w,likes_w in [(21,0,1000,900,19,0.922,277),(25,0,1000,900,23,1.258,377),
                                               (21,1,650,585,12,0.488,146),(8,2,400,360,5,0.250,75)]:
    perm = burn*900//1000
    Seff = apply_burnout(S_raw, perm)
    likes = max(1,int(rha(M(Seff)*300.0)))
    check(f"consequence S{S_raw} k{k} permille", perm, perm_w)
    check(f"consequence S{S_raw} k{k} S_eff", Seff, Seff_w)
    check(f"consequence S{S_raw} k{k} M", round(M(Seff),4), M_w, tol=1e-9)
    check(f"consequence S{S_raw} k{k} likes", likes, likes_w)
check("clean S21 R=300 likes (baseline for -14.8%)", max(1,int(rha(M(21)*300.0))), 325)
check("clean S25 R=300 likes (baseline for -13.2%)", max(1,int(rha(M(25)*300.0))), 435)

print(); print("="*78); print("SPEC B §4 — bill coverage guardrail"); print("="*78)
HUSTLES = {'cafe':dict(ticks=3,pay=24,unlimited=True),'dogwalk':dict(ticks=1,pay=7,unlimited=True),
           'sellstuff':dict(ticks=1,pay=[20,15,10,5],unlimited=False)}
ceiling = max((3//h['ticks'])*h['pay'] for h in HUSTLES.values() if h['unlimited'])*7
check("WeeklyCeilingFromCreationHours", ceiling, 168)
check("cafe weekly", (3//3)*24*7, 168)
check("dogwalk weekly", (3//1)*7*7, 147)
BILLS = [(0,40),(2000,80),(10000,130)]
maxbill = max(a for _,a in BILLS)
check("max bill x 1.25 margin <= ceiling", maxbill*1.25 <= ceiling, True)
check("max bill x margin", maxbill*1.25, 162.5)
check("max possible debt (2x top tier)", maxbill*2, 260)
check("full-cap weekly (1 cafe + 1 walk)/day", (24+7)*7, 217)
check("sellstuff lifetime", sum(HUSTLES['sellstuff']['pay']), 50)

print(); print("="*78); print("SPEC B §2.3 — hustle fade table"); print("="*78)
for F, want_cash in [(100,20),(200,29),(4000,344),(40000,3136)]:
    lk = total_likes(21,F); cash = lk*rate(F)//1_000_000
    check(f"scrappy post income F={F}", cash, want_cash)
check("rate(100)", rate(100), 62195)
check("cafe as % of post @100", round(24/20*100), 120)
check("cafe as % of post @200", round(24/29*100), 83)
check("cafe as % of post @4000", round(24/344*100), 7)

print(); print("="*78)
if FAIL:
    print(f"*** {len(FAIL)} DISCREPANCIES ***")
    for f in FAIL: print("  -", f)
else:
    print("*** ALL CHECKS PASS ***")
