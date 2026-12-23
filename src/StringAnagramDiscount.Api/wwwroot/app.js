"use strict";

const $ = (id) => document.getElementById(id);
const money = (v) =>
  Number(v).toLocaleString("id-ID", { minimumFractionDigits: 2, maximumFractionDigits: 2 });

async function postJson(url, body) {
  const res = await fetch(url, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  const data = await res.json().catch(() => ({}));
  if (!res.ok) {
    const fieldMsg = data.fields ? Object.values(data.fields).join(" ") : "";
    throw new Error(data.message || fieldMsg || `HTTP ${res.status}`);
  }
  return data;
}

function setBusy(button, busy) { button.disabled = busy; }

// ---------- Badge database ----------
fetch("api/health")
  .then((r) => r.json())
  .then((h) => {
    const badge = $("dbBadge");
    if (h.database === "SqlServer") {
      badge.textContent = "Database: SQL Server";
      badge.classList.add("sql");
    } else {
      badge.textContent = "Mode demo: InMemory (tanpa SQL Server)";
      badge.classList.add("memory");
    }
  })
  .catch(() => { $("dbBadge").textContent = "API tidak terhubung"; });

// ---------- FR-01 ----------
$("btnStringExample").addEventListener("click", () => { $("strInput").value = "BA3&H-M"; $("strInput").focus(); });

$("btnString").addEventListener("click", async () => {
  const btn = $("btnString"), err = $("strError"), out = $("strOutput");
  err.textContent = "";
  const input = $("strInput").value;
  if (input.length === 0) { err.textContent = "String input tidak boleh kosong."; return; }
  setBusy(btn, true);
  try {
    const data = await postJson("api/string/transform", { input });
    out.textContent = data.output === "" ? "(kosong)" : data.output;
  } catch (e) {
    err.textContent = e.message;
    out.textContent = "—";
  } finally { setBusy(btn, false); }
});

// ---------- FR-02 ----------
const splitLines = (text) => text.split(/\r?\n/).map((s) => s.trim()).filter((s) => s.length > 0)
  .flatMap((s) => s.split(",").map((x) => x.trim()).filter((x) => x.length > 0));

$("btnAnagramExample").addEventListener("click", () => {
  $("firstWords").value = "cinema\nhost\naba\ntrain";
  $("secondWords").value = "iceman\nshot\nbab\nrain";
});

$("btnAnagram").addEventListener("click", async () => {
  const btn = $("btnAnagram"), err = $("anagramError");
  err.textContent = "";
  const firstWords = splitLines($("firstWords").value);
  const secondWords = splitLines($("secondWords").value);

  if (firstWords.length === 0 || secondWords.length === 0) {
    err.textContent = "Kedua kolom harus diisi (satu kata per baris)."; return;
  }
  if (firstWords.length !== secondWords.length) {
    err.textContent = `Jumlah kata tidak sama: firstWords ${firstWords.length} kata, secondWords ${secondWords.length} kata.`;
    return;
  }

  setBusy(btn, true);
  try {
    const data = await postJson("api/anagram/check", { firstWords, secondWords });
    $("anagramString").textContent = data.resultString === "" ? "(kosong)" : data.resultString;
    $("anagramTableBody").innerHTML = data.results.map((r, i) =>
      `<tr><td>${i + 1}</td><td>${escapeHtml(firstWords[i])}</td><td>${escapeHtml(secondWords[i])}</td><td><strong>${r}</strong></td></tr>`
    ).join("");
    $("anagramResult").hidden = false;
  } catch (e) {
    err.textContent = e.message;
    $("anagramResult").hidden = true;
  } finally { setBusy(btn, false); }
});

// ---------- FR-03 ----------
function fillDiscount(tipe, poin, total) {
  $("tipeCustomer").value = tipe;
  $("pointReward").value = poin;
  $("totalBelanja").value = total;
}
$("btnDiscountExampleA").addEventListener("click", () => fillDiscount("Platinum", 200, 500));
$("btnDiscountExampleB").addEventListener("click", () => fillDiscount("Gold", 396, 100));

$("btnDiscount").addEventListener("click", async () => {
  const btn = $("btnDiscount"), err = $("discountError");
  err.textContent = "";

  const pointReward = Number($("pointReward").value);
  const totalBelanja = Number($("totalBelanja").value);
  if (!Number.isInteger(pointReward) || pointReward < 0) { err.textContent = "Point Reward harus bilangan bulat >= 0."; return; }
  if (!Number.isFinite(totalBelanja) || totalBelanja < 0) { err.textContent = "Total Belanja tidak boleh negatif."; return; }

  setBusy(btn, true);
  try {
    const d = await postJson("api/discount/calculate", {
      tipeCustomer: $("tipeCustomer").value,
      pointReward,
      totalBelanja,
    });
    $("dTransaksiId").textContent = d.transaksiId;
    $("dPersen").textContent = `${money(d.persenDiskon)}%`;
    $("dTambahan").textContent = money(d.nominalTambahan);
    $("dDiskon").textContent = money(d.jumlahDiskon);
    $("dBayar").textContent = money(d.totalBayar);
    $("dTanggal").textContent = d.tanggalTransaksi;
    $("discountResult").hidden = false;
    loadHistory();
  } catch (e) {
    err.textContent = e.message;
    $("discountResult").hidden = true;
  } finally { setBusy(btn, false); }
});

// ---------- Riwayat ----------
async function loadHistory() {
  const body = $("historyBody");
  try {
    const res = await fetch("api/discount");
    const rows = await res.json();
    body.innerHTML = rows.length === 0
      ? `<tr><td colspan="6" class="empty">Belum ada transaksi hari ini.</td></tr>`
      : rows.map((r) =>
          `<tr><td>${escapeHtml(r.transaksiId)}</td><td>${r.tipeCustomer}</td><td>${r.pointReward}</td>` +
          `<td>${money(r.totalBelanja)}</td><td>${money(r.jumlahDiskon)}</td><td>${money(r.totalBayar)}</td></tr>`
        ).join("");
  } catch {
    body.innerHTML = `<tr><td colspan="6" class="empty">Gagal memuat riwayat.</td></tr>`;
  }
}
$("btnHistory").addEventListener("click", loadHistory);

function escapeHtml(s) {
  return String(s).replace(/[&<>"']/g, (c) =>
    ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
}
