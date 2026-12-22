"use strict";

// ================= STATE (nothing is saved — reload = Rock/Paper/Scissors again)
const DEFAULT_MOVES = ["Rock", "Paper", "Scissors"];
let moves = [...DEFAULT_MOVES];  // current moves
let round = null;                // open round: { id, hmac }
let lastResult = null;           // last round result from the server
let draft = [];                  // moves being edited in Settings: [{ key, name }]
let draftKey = 0;

const ICONS = { rock: "🪨", paper: "📄", scissors: "✂️", lizard: "🦎", spock: "🖖", fire: "🔥",
  water: "💧", earth: "🌍", air: "🌬️", lightning: "⚡", ice: "🧊", dragon: "🐉", wolf: "🐺",
  tiger: "🐯", eagle: "🦅", shark: "🦈", robot: "🤖", alien: "👽", wizard: "🧙", ninja: "🥷",
  sword: "🗡️", shield: "🛡️", hammer: "🔨", axe: "🪓", rocket: "🚀", magnet: "🧲", crown: "👑",
  comet: "☄️", bomb: "💣", phoenix: "🔥", viking: "🪓", "black hole": "🕳️", scorpion: "🦂" };

// ================= HELPERS
const $ = (id) => document.getElementById(id);

// Creates an HTML element. Text is added with textContent (safe: user-typed names can't inject HTML).
function el(tag, props = {}, ...children) {
  const node = document.createElement(tag);
  for (const [k, v] of Object.entries(props)) {
    if (k === "class") node.className = v;
    else if (k === "style") node.style.cssText = v;
    else if (k.startsWith("on")) node.addEventListener(k.slice(2), v);
    else node.setAttribute(k, v);
  }
  for (const c of children.flat()) {
    if (c == null) continue;
    node.append(c instanceof Node ? c : document.createTextNode(String(c)));
  }
  return node;
}

// Calls your C# API. GET if no body, POST with JSON if body is given.
async function api(url, body) {
  const options = body === undefined ? {} : {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body)
  };
  const res = await fetch(url, options);
  const data = await res.json().catch(() => ({}));
  if (!res.ok) throw new Error(data.error || `Request failed (${res.status})`);
  return data;
}

const hue = (i, n) => Math.round((i * 360) / n);   // a different color per move
const iconFor = (name) => ICONS[name.toLowerCase()] ?? name.trim().slice(0, 2).toUpperCase();

// Same rule as Rules.cs — only used to draw the rules table
function outcome(n, me, other) {
  const d = (((other - me) % n) + n) % n;
  if (d === 0) return "draw";
  return d <= Math.floor(n / 2) ? "lose" : "win";
}

function moveBadge(name, index, n, big = false) {
  return el("div", { class: "move-badge" + (big ? " big" : ""), style: `--h:${hue(index, n)}` }, iconFor(name));
}

// ================= GAME SCREEN
function renderGame() {
  const n = moves.length;
  $("gameTitle").textContent = n <= 3 ? moves.join(" · ") : `${n}-Move Showdown`;
  $("gameSubtitle").textContent = `${n} moves · each beats ${Math.floor(n / 2)} and loses to ${Math.floor(n / 2)}`;

  $("moveGrid").replaceChildren(...moves.map((name, i) =>
    el("div", { class: "col-6 col-sm-4 col-md-3 col-lg-2" },
      el("button", { class: "move-card w-100", style: `--h:${hue(i, n)}`, onclick: () => play(i) },
        moveBadge(name, i, n),
        el("div", { class: "move-name" }, name)))));

  renderRulesTable();
}

function renderRulesTable() {
  const n = moves.length;
  const head = el("tr", {}, el("th", {}, "You ↓ / PC →"), moves.map(m => el("th", {}, m)));
  const rows = moves.map((me, i) =>
    el("tr", {}, el("th", {}, me),
      moves.map((_, j) => {
        const r = outcome(n, i, j);
        return el("td", { class: `cell-${r}` }, r.toUpperCase());
      })));
  $("rulesTable").replaceChildren(
    el("table", { class: "table table-sm table-bordered rules-table mb-0" }, el("thead", {}, head), el("tbody", {}, rows)));
}

function setMovesEnabled(enabled) {
  document.querySelectorAll(".move-card").forEach(b => b.disabled = !enabled);
}

// STEP 1 of a round: ask the server to pick a move. We only get the HMAC back.
async function startRound() {
  round = null;
  setMovesEnabled(false);
  $("hmacValue").textContent = "computer is choosing…";
  $("pickView").classList.remove("d-none");
  $("resultView").classList.add("d-none");
  try {
    const data = await api("/api/rounds", { moves });
    round = { id: data.roundId, hmac: data.hmac };
    $("hmacValue").textContent = data.hmac;
    setMovesEnabled(true);
  } catch (e) {
    $("hmacValue").textContent = "⚠ " + e.message + " (server may be waking up — reload in a moment)";
  }
}

// STEP 2: the player clicks a move. The server reveals its move, the key and the result.
async function play(index) {
  if (!round) return;
  setMovesEnabled(false);
  const committed = round;   // remember the HMAC we saw BEFORE choosing
  round = null;
  try {
    const data = await api(`/api/rounds/${committed.id}/play`, { move: index });
    lastResult = { ...data, committedHmac: committed.hmac, playerIndex: index };
    showResult();
  } catch (e) {
    alert(e.message);
    startRound();
  }
}

function showResult() {
  const r = lastResult, n = moves.length;
  $("pickView").classList.add("d-none");
  $("resultView").classList.remove("d-none");

  $("playerFighter").replaceChildren(moveBadge(r.playerMove, r.playerIndex, n, true), el("div", { class: "move-name" }, r.playerMove));
  $("computerFighter").replaceChildren(moveBadge(r.computerMove, r.computerMoveIndex, n, true), el("div", { class: "move-name" }, r.computerMove));

  const banner = $("resultBanner");
  banner.textContent = { win: "🏆 YOU WIN!", lose: "💀 YOU LOSE", draw: "🤝 DRAW" }[r.result];
  banner.className = `result-banner my-3 result-${r.result}`;
  void banner.offsetWidth; banner.classList.add("pop");   // replay the animation

  $("revealMove").textContent = r.computerMove;
  $("revealKey").textContent = r.key;
  $("revealHmac").textContent = r.committedHmac;
  $("verifyResult").textContent = "";
}

// STEP 3 (optional): recompute the HMAC IN THE BROWSER and compare to the one shown before.
async function hmacSha256Hex(keyHex, message) {
  const keyBytes = new Uint8Array(keyHex.match(/../g).map(h => parseInt(h, 16)));
  const key = await crypto.subtle.importKey("raw", keyBytes, { name: "HMAC", hash: "SHA-256" }, false, ["sign"]);
  const sig = await crypto.subtle.sign("HMAC", key, new TextEncoder().encode(message));
  return [...new Uint8Array(sig)].map(b => b.toString(16).padStart(2, "0")).join("");
}

async function verify() {
  const out = $("verifyResult");
  const recomputed = await hmacSha256Hex(lastResult.key, lastResult.computerMove);
  const ok = recomputed === lastResult.committedHmac;
  out.className = "small fw-bold " + (ok ? "text-success" : "text-danger");
  out.textContent = ok
    ? `✔ Fair! HMAC-SHA256(key, "${lastResult.computerMove}") matches the commitment.`
    : "✘ Mismatch — the computer changed its move!";
}

// ================= SETTINGS
let settingsModal;

function openSettings() {
  draft = moves.map(name => ({ key: ++draftKey, name }));
  renderDraft();
  settingsModal.show();
}

function renderDraft() {
  const n = draft.length;
  $("movesList").replaceChildren(...draft.map((m, i) =>
    el("li", { class: "list-group-item move-row d-flex align-items-center gap-2" },
      el("span", { class: "drag-handle", title: "Drag to reorder" }, "⠿"),
      el("span", { class: "move-dot", style: `--h:${hue(i, n)}` }, i + 1),
      el("input", { class: "form-control form-control-sm", value: m.name, maxlength: "24",
                    oninput: (e) => { m.name = e.target.value; validateDraft(); } }),
      el("button", { class: "btn btn-sm btn-outline-danger", title: "Remove",
                     onclick: () => { draft = draft.filter(x => x !== m); renderDraft(); } }, "✕"))));
  validateDraft();
}

function validateDraft() {
  const names = draft.map(m => m.name.trim());
  const n = names.length;
  let error = "";
  if (n < 3) error = "You need at least 3 moves.";
  else if (n % 2 === 0) error = `You have ${n} moves — the number must be odd. Add or remove one.`;
  else if (names.some(x => !x)) error = "Every move needs a name.";
  else if (new Set(names.map(x => x.toLowerCase())).size !== n) error = "Move names must be unique.";

  $("moveCount").textContent = `${n} moves`;
  $("settingsError").textContent = error;
  $("settingsError").classList.toggle("d-none", !error);
  $("saveSettings").disabled = !!error;
  return !error;
}

// Gets random "nice" names from your C# /api/names endpoint
async function addMoves(count) {
  try {
    const params = new URLSearchParams({ count });
    draft.forEach(m => params.append("exclude", m.name.trim()));
    const names = await api(`/api/names?${params}`);
    names.forEach(name => draft.push({ key: ++draftKey, name }));
    renderDraft();
  } catch (e) { alert(e.message); }
}

function saveSettings() {
  if (!validateDraft()) return;
  moves = draft.map(m => m.name.trim());
  settingsModal.hide();
  renderGame();
  renderSuggestions();
  startRound();
}

// ================= HELP BOT
function addChat(who, text, source) {
  const bubble = el("div", { class: `bubble ${who}` }, text);
  if (source) bubble.append(el("div", { class: "bubble-meta" }, source === "ai" ? "AI answer" : "rule engine"));
  $("chat").append(bubble);
  $("chat").scrollTop = $("chat").scrollHeight;
  return bubble;
}

// Example questions that use the CURRENT move names
function renderSuggestions() {
  const ideas = [`What beats ${moves[0]}?`, `Does ${moves[1]} beat ${moves[0]}?`,
                 `What does ${moves[moves.length - 1]} beat?`, "What is the best strategy?", "Is the computer fair?"];
  $("suggestions").replaceChildren(...ideas.map(q =>
    el("button", { class: "btn btn-sm btn-outline-secondary chip", type: "button", onclick: () => ask(q) }, q)));
}

async function ask(question) {
  question = question.trim();
  if (!question) return;
  addChat("me", question);
  const thinking = addChat("bot", "…");
  try {
    const data = await api("/api/help", { question, moves });   // send the moves too: the server stores nothing
    thinking.remove();
    addChat("bot", data.answer, data.source);
  } catch (e) {
    thinking.textContent = "⚠ " + e.message;
  }
}

// ================= START
document.addEventListener("DOMContentLoaded", () => {
  settingsModal = new bootstrap.Modal($("settingsModal"));

  // Drag-and-drop: when a row is dropped, move it in the draft array too
  Sortable.create($("movesList"), {
    handle: ".drag-handle",
    animation: 150,
    onEnd: (e) => {
      if (e.oldIndex === e.newIndex) return;
      const [moved] = draft.splice(e.oldIndex, 1);
      draft.splice(e.newIndex, 0, moved);
      renderDraft();
    }
  });

  $("openSettings").addEventListener("click", openSettings);
  $("addOne").addEventListener("click", () => addMoves(1));
  $("addTwo").addEventListener("click", () => addMoves(2));
  $("resetMoves").addEventListener("click", () => { draft = DEFAULT_MOVES.map(name => ({ key: ++draftKey, name })); renderDraft(); });
  $("saveSettings").addEventListener("click", saveSettings);
  $("playAgain").addEventListener("click", startRound);
  $("verifyBtn").addEventListener("click", verify);

    $("chatForm").addEventListener("submit", (e) => {
    e.preventDefault();
    ask($("chatInput").value);
    $("chatInput").value = "";
  });

  addChat("bot", "Hi! I'm the Oracle. Ask me which move beats which, or about strategy and fairness.");
  renderGame();
  renderSuggestions();
  startRound();
});