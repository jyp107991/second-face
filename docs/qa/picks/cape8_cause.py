import csv
R=[r for r in csv.DictReader(open('/tmp/claude-0/s/249632833858/scratchpad/dl/runs/EASE2/unity/test-results/ease_record.csv')) if r['person'].endswith('Female_Adult_07') and r['state']=='idle1']
A={r['frame']:r for r in R if r['arm']=='A'}; G=[r for r in R if r['arm']=='G']; a=[r for r in R if r['arm']=='A']
print('pushed rows G',sum(float(r['push_l'])>0 for r in G))
for k in range(0,360,12):
    x,y=a[k],G[k]; print(k,*(f"{r['arm']} own {float(r['own_there']):.3f} drawn {float(r['drawn'] or 0):.3f} push {r['push_l']} up {r['up_l']} hang {float(r['hang_l']):.2f} bend {float(r['bend_l']):.2f} e8 {r['ease8']} e9 {r['ease9']}" for r in(x,y)))
