import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt

V = ["A\nbez keša", "B\nIMemoryCache", "C\nB + brisanje ključa", "D\nHybridCache"]
col = ["#8a8a8a", "#4c78a8", "#59a14f", "#e15759"]
p95_t1 = [(14.61, 14.17, 15.08), (0.90, 0.76, 1.06), (0.78, 0.71, 0.87), (2.50, 2.10, 2.84)]
p95_t2 = [(34.54, 28.18, 40.28), (2.41, 1.32, 4.20), (1.48, 1.24, 1.85), (2.82, 2.40, 3.28)]
hits_t2 = [1000, 10, 10, 1]
hits_t4 = [20, 20, 20, 1]
hits_t4[0] = 20

fig, ax = plt.subplots(1, 3, figsize=(15, 5.2))

def bars(a, data, title):
    for i, (m, lo, hi) in enumerate(data):
        a.bar(i, m, color=col[i], width=0.6)
        a.errorbar(i, m, yerr=[[m - lo], [hi - m]], color="black", capsize=4, lw=1)
        a.text(i, hi * 1.12, f"{m:.2f}".replace(".", ","), ha="center", fontsize=9)
    a.set_yscale("log")
    a.set_ylim(0.3, 120)
    a.set_xticks(range(4)); a.set_xticklabels(V, fontsize=8)
    a.set_ylabel("p95 (ms), log skala")
    a.set_title(title, fontsize=10)
    a.grid(axis="y", alpha=0.3, which="both")

bars(ax[0], p95_t1, "T1: p95, 1000 GET sekvencijalno\n(prosek, linija = min–max 3 ponavljanja)")
bars(ax[1], p95_t2, "T2: p95, 1000 GET, 10 paralelnih\n(prosek, linija = min–max 3 ponavljanja)")

w = 0.38
a = ax[2]
for i in range(4):
    a.bar(i - w / 2, hits_t2[i], w, color=col[i])
    a.bar(i + w / 2, hits_t4[i], w, color=col[i], hatch="//", edgecolor="white")
    a.text(i - w / 2, hits_t2[i] * 1.15, str(hits_t2[i]), ha="center", fontsize=9)
    a.text(i + w / 2, hits_t4[i] * 1.15, str(hits_t4[i]), ha="center", fontsize=9)
a.set_yscale("log"); a.set_ylim(0.6, 4000)
a.set_xticks(range(4)); a.set_xticklabels(V, fontsize=8)
a.set_ylabel("odlazaka u bazu, log skala")
a.set_title("Odlasci u bazu\nT2 (puno) i T4: 20 istovremenih na prazan keš (šrafirano)", fontsize=10)
a.grid(axis="y", alpha=0.3, which="both")
plt.tight_layout()
plt.savefig("docs/rezultati/grafikon-kesiranje.svg")
plt.savefig("docs/rezultati/grafikon-kesiranje.png", dpi=150)
