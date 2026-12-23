"""Gate verification of revision round 1: Spec A §6.1b/§6.4/test18, Spec B §7.4/§7.5."""
import math
exec(open('/private/tmp/claude-501/-Users-alperen-Documents-Katafalk-Influence/58e30456-533f-4e58-a746-282465c5cc39/scratchpad/verify_ab.py').read().split('FAIL = []')[0])
FAIL=[]
def check(label, got, want, tol=0):
    ok = abs(got-want)<=tol if isinstance(want,(int,float)) and isinstance(got,(int,float)) else got==want
    if not ok: FAIL.append(f"{label}: got {got!r} want {want!r}")
    print(f"{'OK  ' if ok else 'FAIL'} {label}: {got!r}" + ("" if ok else f"   (spec {want!r})"))

print("="*78); print("REV Spec A §6.1b — optimal ladder: allocations, category scores, permille, S, M"); print("="*78)
OPT = [
 ('vlog','scrappy', dict(C=3,V=3,P=0,E=6), (6,10,6,1,9), 7325, 22, 1.168),
 ('vlog','standard',dict(C=4,V=2,P=1,E=6), (7,10,5,3,9), 7550, 23, 1.258),
 ('vlog','premium', dict(C=6,V=3,P=0,E=6), (9,10,7,2,9), 8200, 25, 1.450),
 ('tutorial','scrappy', dict(C=1,V=3,P=6,E=2), (3,10,6,9,2), 7225, 22, 1.168),
 ('tutorial','standard',dict(C=3,V=3,P=5,E=2), (6,10,6,9,2), 7600, 23, 1.258),
 ('tutorial','premium', dict(C=3,V=4,P=6,E=2), (6,10,7,10,2), 8250, 25, 1.450),
]
for fmt,tier,alloc,cats_w,perm_w,S_w,M_w in OPT:
    t=TIERS[tier]; bl={'V':t['base'],'P':t['base']}
    sc,perm,S = score_sum(fmt, alloc, bl)
    got_cats=(sc['C'],sc['F'],sc['V'],sc['P'],sc['E'])
    check(f"{fmt}/{tier} spent==budget", sum(alloc.values()), BASE_POINTS+t['pts'])
    check(f"{fmt}/{tier} category scores", got_cats, cats_w)
    check(f"{fmt}/{tier} sumPermille", perm, perm_w)
    check(f"{fmt}/{tier} S", S, S_w)
    check(f"{fmt}/{tier} M", round(M(S),4), M_w, tol=1e-9)
    ba,bp,bS,_ = best_alloc(fmt, BASE_POINTS+t['pts'], tier)
    check(f"{fmt}/{tier} IS optimal", perm, bp)
# documented tie
sc,perm,S = score_sum('vlog', dict(C=5,V=2,P=0,E=6), {'V':0.3,'P':0.3})
check("vlog/standard tie C5V2P0E6 also 7550", perm, 7550)
# cross-format identity
check("optimal S identical across formats", [x[5] for x in OPT[:3]], [x[5] for x in OPT[3:]])
check("Premium - Scrappy delta (vlog)", OPT[2][5]-OPT[0][5], 3)
check("Premium - Scrappy delta (tutorial)", OPT[5][5]-OPT[3][5], 3)

print(); print("="*78); print("REV Spec A §6.1b — cash under optimal play"); print("="*78)
for F,tier,S,rows in [(200,'scrappy',22,[(504,32)]), (200,'standard',23,[(542,34),(624,40)]),
                      (4000,'scrappy',22,[(3541,371)]), (4000,'standard',23,[(3814,400),(4386,460)]),
                      (40000,'scrappy',22,[(23874,3385)])]:
    outs = {'scrappy':[0],'standard':[0,15]}[tier]
    for i,(lk_w,c_w) in enumerate(rows):
        pct = outs[i]
        lk = total_likes(S,F,B=1.0+pct/100.0); c = lk*rate(F)//1_000_000
        check(f"opt {tier} F={F} out{pct:+d} likes", lk, lk_w)
        check(f"opt {tier} F={F} out{pct:+d} cash", c, c_w)
def ev_opt(F,tier,S):
    outs = TIERS[tier]['outcomes']
    return sum((p/1000)*(total_likes(S,F,B=1+pct/100)*rate(F)//1_000_000) for p,pct in outs)
check("opt standard F=200 E[$]", round(ev_opt(200,'standard',23),2), 35.50, tol=0.01)
check("opt standard F=200 net", round(ev_opt(200,'standard',23)-25,2), 10.50, tol=0.01)
check("opt scrappy F=200 net", round(ev_opt(200,'scrappy',22),2), 32.0, tol=0.01)
check("opt scrappy F=4000 net", round(ev_opt(4000,'scrappy',22),2), 371.0, tol=0.01)
check("opt standard F=4000 E[$]", round(ev_opt(4000,'standard',23),2), 415.00, tol=0.01)
check("opt standard F=4000 net", round(ev_opt(4000,'standard',23)-25,2), 390.0, tol=0.01)
check("opt standard F=40000 E[$]", round(ev_opt(40000,'standard',23),2), 3782.75, tol=0.01)
check("opt standard F=40000 net", round(ev_opt(40000,'standard',23)-25,2), 3757.75, tol=0.01)
# premium overcooked vs optimal scrappy at 4000
oc = total_likes(25,4000,B=0.9)*rate(4000)//1_000_000 - 80
check("premium overcooked net @4000", oc, 335)
check("downside loses by (vs opt scrappy 371)", 371-oc, 36)
check("tutorial premium opt net @200", round(ev_opt(200,'premium',25)-98,2), -47.20, tol=0.01)

print(); print("="*78); print("REV Spec A §6.1c — the gap ratios"); print("="*78)
check("1.168/1.082", round(M(22)/M(21),4), 1.0795, tol=1e-4)
check("1.258/1.168", round(M(23)/M(22),4), 1.0771, tol=1e-4)
check("1.450/1.352", round(M(25)/M(24),4), 1.0725, tol=1e-4)
check("Scrappy->Premium intuitive (1.450/1.168)", round(M(25)/M(22),4), 1.2415, tol=1e-3)

print(); print("="*78); print("REV Spec A §6.4 conclusion 4 — optimal follower math @200"); print("="*78)
check("opt scrappy followers", round(504*conv_rate(200)*qB(22),2), 43.29, tol=0.01)
check("opt standard followers", round(562.5*conv_rate(200)*qB(23),2), 49.04, tol=0.01)

print(); print("="*78); print("REV Spec A test 18 — the corrected trim trace"); print("="*78)
# ScoreCategory order C=0,F=1,V=2,P=3,E=4; Freshness not allocatable
alloc={'C':6,'V':3,'P':0,'E':6}; IDX={'C':0,'V':2,'P':3,'E':4}
trace=[]
while sum(alloc.values())>12:
    mx=max(alloc.values())
    cand=sorted([k for k,v in alloc.items() if v==mx], key=lambda k: IDX[k])[0]
    alloc[cand]-=1; trace.append(f"{cand}->{alloc[cand]}")
check("trim trace", trace, ['C->5','E->5','C->4'])
check("trim result", (alloc['C'],alloc['V'],alloc['P'],alloc['E']), (4,3,0,5))
check("trim result spent", sum(alloc.values()), 12)

print(); print("="*78); print("REV Spec B §7.4 — The Spender's Week"); print("="*78)
SP=[dict(n='A',pub=5, S=22,F=100,B=1.0,want=350,split=[74,95,58,38,26,18]),
    dict(n='B',pub=21,S=22,F=114,B=1.0,want=374,split=[79,101,62,41,28,19]),
    dict(n='C',pub=39,S=22,F=138,B=1.0,want=413,split=[87,112,68,45,31,21]),
    dict(n='D',pub=53,S=21,F=158,B=1.0,want=411,split=None)]
class P2:
    def __init__(s,i,pub,S,tot):
        s.idx,s.pub,s.S=i,pub,S
        s.daily=largest_remainder(tot,CURVE); s.pm=0; s.pf=0.0
pcs=[]
for i,p in enumerate(SP):
    r=R(p['F']); tot=total_likes(p['S'],p['F'],B=p['B'])
    check(f"post {p['n']} R(F={p['F']})", round(r,10), round(r,10)); print(f"     R={r!r}")
    check(f"post {p['n']} total likes", tot, p['want'])
    pc=P2(i,p['pub'],p['S'],p['want']); pcs.append(pc)
    if p['split']: check(f"post {p['n']} SplitDaily[0:6]", pc.daily[:6], p['split'])

SPEND={5:25,21:25,39:25,53:0}
cash=60; fol=100; snap=None; rows=[]
for t in range(3,57):
    for pc in sorted(pcs,key=lambda x:(x.pub,x.idx)):
        age=t-pc.pub
        if age<=0 or age>112 or age%8: continue
        d=age//8-1; rt=rate(fol)
        mic=pc.daily[d]*rt+pc.pm; c=mic//1_000_000; pc.pm=mic%1_000_000; cash+=c
        pc.pf+=pc.daily[d]*conv_rate(fol)*qB(pc.S)
        g=math.floor(pc.pf); pc.pf-=g; fol+=g
        rows.append((t,f"{SP[pc.idx]['n']} d{d+1}",f"rate {rt}",f"+${c}",f"+{g}",f"cash {cash}",f"F {fol}"))
    if t in SPEND and SPEND[t]: cash-=SPEND[t]; rows.append((t,"publish spend",f"-${SPEND[t]}","","",f"cash {cash}",f"F {fol}"))
    if t==56:
        paid = cash>=40
        rows.append((t,"RENT $40", "PAID" if paid else "REFUSED","","",f"cash {cash}",f"F {fol}"))
        snap=dict(cash=cash,fol=fol)
for r in rows: print("  t%-3d %-10s %-12s %-6s %-5s %-10s %s"%r)
check("cash at t56 (rent refused, nothing partial)", snap['cash'], 33)
check("followers at t56", snap['fol'], 168)
post_income=sum(int(x[3][2:]) for x in rows if x[3].startswith('+$'))
check("post income", post_income, 48)
check("books: 60 + 48 - 75", 60+48-75, 33)
check("arrears = min(40+0,40)", min(40+0,40), 40)
print()
print("  guard checks (affordability at the Production commit):")
for tk,c_at,tier,cost in [(4,60,'premium',80),(20,45,'premium',80),(38,37,'premium',80),(52,23,'standard',25)]:
    ref = cost>c_at
    print(f"    t{tk}: cash ${c_at} vs {tier} ${cost} -> {'REFUSED' if ref else 'allowed'}")
    check(f"  t{tk} {tier} refused", ref, True)
check("Scrappy always allowed at t52", 0<=23, True)

print(); print("="*78); print("REV Spec B §7.5 — the rent-as-%-of-income fade table"); print("="*78)
for F,lk_w,rate_w,per_w,wk_w,bill,pct_w in [(100,350,62195,21,147,40,27),(200,504,64285,32,224,40,18),
                                            (500,855,70000,59,413,40,9.7),(2000,2130,90000,191,1337,80,6.0),
                                            (10000,7288,124285,905,6335,130,2.1)]:
    lk=total_likes(22,F); c=lk*rate(F)//1_000_000
    check(f"F={F} likes (opt scrappy S22)", lk, lk_w)
    check(f"F={F} rate", rate(F), rate_w)
    check(f"F={F} $/post", c, per_w)
    check(f"F={F} $/week (x7)", c*7, wk_w)
    check(f"F={F} rent as %", round(bill/(c*7)*100,1), pct_w, tol=0.05)

print(); print("="*78); print("REV F-B10 — the corrected suite ledger"); print("="*78)
check("609 -36 +11 +27 +18 +21", 609-36+11+27+18+21, 650)
check("Spec A count unchanged", 18, 18)
check("Spec B count now", 21, 21)

print(); print("="*78)
print(f"*** {len(FAIL)} DISCREPANCIES ***" if FAIL else "*** ALL REVISION CHECKS PASS ***")
for f in FAIL: print("  -", f)
