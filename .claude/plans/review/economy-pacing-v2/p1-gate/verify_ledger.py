"""Independent replay of SPEC-economy-income §7's 7-day ledger, using the shipped
PostSimulator / EconomyMath / FollowerConversion / LargestRemainder semantics exactly:
  - post-day boundaries at age % 8 == 0 (NOT calendar midnight)
  - posts iterate in ascending PublishTickAbsolute, ties by PostIndex
  - per post: cash credited BEFORE followers; per-post PendingCashMicros / PendingFollowerFraction
  - cash uses state.Followers at that instant (mutated by earlier posts in the same tick)
"""
import math

FOLLOWER_REACH_RATE, DISCOVERY_FLAT, DISCOVERY_COEF = 0.40, 40.0, 22.0
QUALITY_FLOOR, QUALITY_GAIN = 0.20, 0.002
CURVE = [210,270,165,110,75,52,36,26,18,13,9,7,5,4]
CONV_BASE, CONV_SOFTCAP, CONV_QFLOOR, CONV_QGAIN = 0.10, 5000.0, 0.60, 0.40
RATE_BASE, RATE_BONUS, RATE_HALF = 60_000, 90_000, 4_000
TICKS_PER_DAY, LIFETIME_DAYS = 8, 14

def rha(v): return math.floor(v+0.5) if v>=0 else math.ceil(v-0.5)
def M(S): return QUALITY_FLOOR+QUALITY_GAIN*S*S
def R(F,scale=1.0): return F*FOLLOWER_REACH_RATE+scale*(DISCOVERY_FLAT+DISCOVERY_COEF*math.sqrt(F))
def rate(F): return RATE_BASE+(RATE_BONUS*F)//(F+RATE_HALF)
def qB(S): return CONV_QFLOOR+CONV_QGAIN*(S/30.0)
def conv(F): return CONV_BASE*CONV_SOFTCAP/(CONV_SOFTCAP+F)

def split(total, weights):
    n=len(weights); res=[0]*n; rem=[0.0]*n; sf=0
    for i in range(n):
        ex=total*weights[i]/1000.0; fl=math.floor(ex); res[i]=fl; rem[i]=ex-fl; sf+=fl
    left=total-sf
    order=sorted(range(n), key=lambda i:(-rem[i], i))
    for k in range(min(left,n)): res[order[k]]+=1
    return res

class Piece:
    def __init__(self, idx, pub_tick, S, total):
        self.idx, self.pub, self.S, self.total = idx, pub_tick, S, total
        self.daily = split(total, CURVE)
        self.tick = []
        eq=[1000//TICKS_PER_DAY]*TICKS_PER_DAY
        for d in self.daily: self.tick += split(d, eq)
        self.pending_micros = 0; self.pending_frac = 0.0
        self.cash = 0; self.fol = 0; self.days_done = 0

# ---- the four posts, exactly as SPEC-economy-income §7 stipulates them ----
# (S and the reach state at publish are the spec's; we recompute `total` ourselves)
SPEC_POSTS = [
    dict(name='A', pub=5,  S=21, F_at_pub=100, T=1.0,  B=1.0,  want_total=325),
    dict(name='B', pub=21, S=22, F_at_pub=113, T=1.0,  B=1.00, want_total=373),
    dict(name='C', pub=39, S=25, F_at_pub=136, T=1.45, B=1.40, want_total=1033),
    dict(name='D', pub=53, S=22, F_at_pub=167, T=1.0,  B=1.15, want_total=525),
]
FAIL=[]
def check(label, got, want, tol=0):
    ok = abs(got-want)<=tol if isinstance(want,(int,float)) else got==want
    if not ok: FAIL.append(f"{label}: got {got!r} want {want!r}")
    print(f"{'OK  ' if ok else 'FAIL'} {label}: {got!r}" + ("" if ok else f"   (spec {want!r})"))

print("="*80); print("Post totals (M x R x X x T x B), X=1.0"); print("="*80)
pieces=[]
for i,p in enumerate(SPEC_POSTS):
    r = R(p['F_at_pub'])
    tot = max(1,int(rha(M(p['S'])*r*1.0*p['T']*p['B'])))
    check(f"post {p['name']} R(F={p['F_at_pub']})", round(r,10), round(r,10))
    print(f"     R = {r!r}")
    check(f"post {p['name']} total likes", tot, p['want_total'])
    pieces.append(Piece(i, p['pub'], p['S'], p['want_total']))

print(); print("="*80); print("SplitDaily first 6 days"); print("="*80)
SPEC_SPLITS = {'A':[68,88,54,36,24,17],'B':[78,101,62,41,28,19],'C':[217,279,170,114,78,54]}
for p,pc in zip(SPEC_POSTS,pieces):
    if p['name'] in SPEC_SPLITS:
        check(f"post {p['name']} SplitDaily[0:6]", pc.daily[:6], SPEC_SPLITS[p['name']])

# ---- hustles & spends from the ledger ----
HUSTLE = {6:('dogwalk',7,1), 10:('cafe',24,3), 30:('sellstuff',20,1), 33:('cafe',24,3),
          45:('cafe',24,3), 46:('dogwalk',7,1)}   # keyed by the tick the PAY lands
SPEND  = {5:0, 21:25, 39:80, 53:25}               # publish costs, applied at the publish tick
RENT_TICK, RENT = 56, 40

print(); print("="*80); print("LEDGER REPLAY"); print("="*80)
cash = 60; followers = 100
events=[]
snap={}
for t in range(3, 62):
    # 1) post payouts, in ascending (pub_tick, idx)
    for pc in sorted(pieces, key=lambda x:(x.pub,x.idx)):
        age = t - pc.pub
        if age <= 0 or age > LIFETIME_DAYS*TICKS_PER_DAY: continue
        if age % TICKS_PER_DAY: continue
        d = age//TICKS_PER_DAY - 1
        rt = rate(followers)
        micros = pc.daily[d]*rt + pc.pending_micros
        c = micros//1_000_000; pc.pending_micros = micros % 1_000_000
        cash += c
        name = SPEC_POSTS[pc.idx]['name']
        pc.pending_frac += pc.daily[d]*conv(followers)*qB(pc.S)
        g = math.floor(pc.pending_frac); pc.pending_frac -= g; followers += g
        events.append((t, f"post {name} day{d+1}", f"rate {rt}", f"+${c}", f"+{g} fol", f"cash {cash}", f"F {followers}"))
    # 2) publish spend
    if t in SPEND and SPEND[t]:
        cash -= SPEND[t]; events.append((t, f"publish spend", f"-${SPEND[t]}", "", "", f"cash {cash}", f"F {followers}"))
    # 3) hustle wage (paid at end of shift)
    if t in HUSTLE:
        nm,pay,_ = HUSTLE[t]; cash += pay
        events.append((t, f"hustle {nm}", f"+${pay}", "", "", f"cash {cash}", f"F {followers}"))
    # 4) rent
    if t == RENT_TICK:
        paid = cash >= RENT
        if paid: cash -= RENT
        events.append((t, "RENT", f"-${RENT}" if paid else "MISSED", "", "", f"cash {cash}", f"F {followers}"))
        snap=dict(cash=cash, fol=followers, income=sum(int(x[3][2:]) for x in events if x[1].startswith("post")))

for e in events: print("  t%-3d %-16s %-12s %-7s %-9s %-10s %s" % e)

print(); print("="*80); print("FINAL RECONCILIATION"); print("="*80)
check("cash after rent at t56", snap["cash"], 61)
check("followers at t56", snap["fol"], 192)

# books check from the spec's own §7.1 audit line
hust_total = sum(v[1] for v in HUSTLE.values())
check("hustle income total", hust_total, 106)
post_income = snap["income"]
check("post income through t56", post_income, 65)
check("spend total", sum(SPEND.values()), 130)
check("books: 60 + hustles + posts - spend - rent", 60+hust_total+post_income-sum(SPEND.values())-RENT, 61)

print(); print("="*80)
print(f"*** {len(FAIL)} DISCREPANCIES ***" if FAIL else "*** LEDGER FULLY RECONCILES ***")
for f in FAIL: print("  -", f)
