"""Gate verification for SPEC-economy-time (C) and SPEC-economy-migration (D).
Burnout semantics taken from the shipped PacingService: k = count(now - PublishTickAbsolute < 8),
permille table {1000,650,400} clamped at index 2, S_eff = max(5, RHA(raw*permille/1000))."""
import math
exec(open('/private/tmp/claude-501/-Users-alperen-Documents-Katafalk-Influence/58e30456-533f-4e58-a746-282465c5cc39/scratchpad/verify_ab.py').read().split('FAIL = []')[0])

FAIL=[]
def check(label, got, want, tol=0):
    ok = abs(got-want)<=tol if isinstance(want,(int,float)) and isinstance(got,(int,float)) else got==want
    if not ok: FAIL.append(f"{label}: got {got!r} want {want!r}")
    print(f"{'OK  ' if ok else 'FAIL'} {label}: {got!r}" + ("" if ok else f"   (spec {want!r})"))

BURN=[1000,650,400]; WINDOW=8; MIN_EFF=5
def k_at(now, pubs): return sum(1 for p in pubs if now-p < WINDOW)
def permille(k): return BURN[min(k,len(BURN)-1)]
def s_eff(raw,perm): return max(MIN_EFF, rha(raw*perm/1000.0))

print("="*78); print("SPEC C §7.2 — the SPAM timeline as literally tabulated (ticks 5,9,13,17,21)"); print("="*78)
pubs=[]; SPEC_ROWS=[(5,0,1000,21,1.082,466),(9,1,650,14,0.592,255),(13,2,400,8,0.328,141),
                    (17,2,400,8,0.328,141),(21,2,400,8,0.328,141)]
R200=R(200)
for t,k_w,p_w,se_w,m_w,lk_w in SPEC_ROWS:
    k=k_at(t,pubs); p=permille(k); se=s_eff(21,p); lk=max(1,int(rha(M(se)*R200)))
    check(f"t{t} k", k, k_w)
    if k==k_w:
        check(f"t{t} permille", p, p_w); check(f"t{t} S_eff", se, se_w)
        check(f"t{t} M", round(M(se),4), m_w, tol=1e-9); check(f"t{t} likes", lk, lk_w)
    pubs.append(t)

print(); print("--- the same cadence with the REAL 3.5-tick spacing (alternating 3/4) ---")
pubs=[]; t=5; seq=[]
for i in range(8):
    seq.append((t,k_at(t,pubs))); pubs.append(t); t += 3 if i%2==0 else 4
print("   ", [(a,b) for a,b in seq])
steady = seq[-1][1]
check("steady-state k under alternating 3/4 spacing", steady, 2)

print(); print("="*78); print("SPEC C §12 test 11 — the cadence the TEST pins"); print("="*78)
pubs=[]; got=[]
for t in [0,3,6,9,12]:
    got.append(k_at(t,pubs)); pubs.append(t)
check("k at ticks 0,3,6,9,12", got, [0,1,2,2,2])
check("permille at those k", [permille(x) for x in got], [1000,650,400,400,400])
pubs=[]; got=[]
for t in [0,8,16]:
    got.append(k_at(t,pubs)); pubs.append(t)
check("k at ticks 0,8,16", got, [0,0,0])

print(); print("="*78); print("SPEC C §7.3 — the hourly table"); print("="*78)
lk_spam=max(1,int(rha(M(8)*R200))); lk_paced=max(1,int(rha(M(21)*R200)))
check("spam per-post likes (k=2, S_eff 8)", lk_spam, 141)
check("paced per-post likes (k=0, S 21)", lk_paced, 466)
check("posts/hr spam", 3600//20, 180); check("posts/hr paced", int(3600/38), 94)
check("ticks/hr spam", int(180*3+180*0.5), 630); check("ticks/hr paced", 94*3+94*5, 752)
check("days/hr spam", round(630/8,1), 78.8); check("days/hr paced", round(752/8,1), 94.0)
check("likes/hr spam", 180*lk_spam, 25380); check("likes/hr paced", 94*lk_paced, 43804)
check("likes ratio", round(94*lk_paced/(180*lk_spam),4), 1.7259, tol=1e-4)
r200=rate(200); c_spam=lk_spam*r200//1_000_000; c_paced=lk_paced*r200//1_000_000
check("spam cash/post", c_spam, 9); check("paced cash/post", c_paced, 29)
check("cash/hr spam", 180*c_spam, 1620); check("cash/hr paced", 94*c_paced, 2726)
f_spam=lk_spam*conv_rate(200)*qB(8); f_paced=lk_paced*conv_rate(200)*qB(21)
check("qB(8)", round(qB(8),5), 0.70667, tol=1e-5)
check("followers/post spam", round(f_spam,2), 9.58, tol=0.01)
check("followers/post paced", round(f_paced,2), 39.43, tol=0.01)
check("followers/hr spam", round(180*f_spam), 1724, tol=1)
check("followers/hr paced", round(94*f_paced), 3706, tol=1)
check("follower ratio", round(94*f_paced/(180*f_spam),3), 2.150, tol=1e-3)
check("spam post worth % of paced", round(M(8)/M(21)*100,1), 30.3, tol=0.1)

print(); print("="*78); print("SPEC C §7.3 — freshness fatigue"); print("="*78)
F_pen=clamp_=max(1,min(10, 10-rha(sum([4,3,2,1])*1.0)))
check("F after 4 repeats", F_pen, 1)
perm4800 = 200*9 + 250*1 + 175*1 + 100*1 + 275*9
check("Vlog sumPermille at F=1", perm4800, 4800)
S14 = max(3,min(30,rha(3.0*perm4800/1000.0))); check("S at F=1", S14, 14)
check("S_eff at F=1, k=2", s_eff(14,400), 6)
check("M at S_eff 6", round(M(6),4), 0.272, tol=1e-9)
check("as % of paced", round(M(6)/M(21)*100,1), 25.1, tol=0.1)

print(); print("="*78); print("SPEC C §7.4 — hustle-idle crossover"); print("="*78)
check("hustle loop $/cycle (cafe+walk)", 24+7, 31)
check("hustle $/hr at ~18s/cycle", round(3600/18*31), 6200)
R600=R(600); lk600=max(1,int(rha(M(21)*R600))); c600=lk600*rate(600)//1_000_000
check("R(600)", round(R600,1), 819.9, tol=0.05)
check("likes at F=600 paced", lk600, 887)
check("rate(600)", rate(600), 71739)
check("cash at F=600 paced", c600, 63)
print(f"     crossover: paced hourly at F=600 = 94 x ${c600} = ${94*c600}  vs hustle ${round(3600/18*31)}")

print(); print("="*78); print("SPEC C §8.2 — tint composites over #8C6243 (140,98,67)"); print("="*78)
BG=(140,98,67)
def comp(tint,a): return tuple(rha(BG[i]*(1-a)+tint[i]*a) for i in range(3))
for label,tint,a,want in [("noon a=0",(0,0,0),0.00,(140,98,67)),
                          ("06:00",(255,196,128),0.14,(156,112,76)),
                          ("18:00",(255,138,92),0.18,(161,105,72)),
                          ("00:00",(38,48,92),0.36,(103,80,76))]:
    check(f"tint {label}", comp(tint,a), want)

print(); print("="*78); print("SPEC D §4 — the gift table"); print("="*78)
def gift(b): return max(0,min(b,100))//5
for b,w in [(100,20),(63,12),(50,10),(7,1),(3,0),(-1,0),(250,20)]:
    check(f"GiftFor({b})", gift(b), w)
check("MaxGiftCash == GiftFor(intmax)", gift(2**31-1), 20)

print(); print("="*78); print("SPEC D §3.1 — lastBillDay = currentDay"); print("="*78)
for ticks,tpd,w in [(243,8,30),(26,8,3),(20,8,2),(0,8,0)]:
    check(f"day({ticks}/{tpd})", max(0,ticks)//tpd, w)

print(); print("="*78); print("SPEC C §11.6 — the suite ledger"); print("="*78)
check("retired total", 24+7+4+1, 36)
check("re-homed total", 9+2, 11)
check("new C+D", 16+11, 27)
check("after C+D", 609-36+11+27, 611)
check("phase-2 exit target", 611+18+20, 649)
check("step-1 intermediate", 609-31+9, 587)

print(); print("="*78)
print(f"*** {len(FAIL)} DISCREPANCIES ***" if FAIL else "*** ALL CHECKS PASS ***")
for f in FAIL: print("  -", f)
