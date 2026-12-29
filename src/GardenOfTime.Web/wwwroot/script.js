// Backend base URL comes from config.js (empty = same origin).
const API_BASE = (window.GARDEN_CONFIG?.apiBase ?? "").replace(/\/$/, "");

const menuToggle = document.querySelector(".menu-toggle");
const mainNav = document.querySelector("#main-nav");

menuToggle?.addEventListener("click", () => {
  const isOpen = menuToggle.getAttribute("aria-expanded") === "true";
  menuToggle.setAttribute("aria-expanded", String(!isOpen));
  mainNav.classList.toggle("is-open", !isOpen);
});

mainNav?.querySelectorAll("a").forEach((link) => {
  link.addEventListener("click", () => {
    menuToggle?.setAttribute("aria-expanded", "false");
    mainNav.classList.remove("is-open");
  });
});

(() => {
  const history = [];
  const root = document.createElement("div");
  root.className = "chat-widget";
  root.innerHTML = `
    <div class="chat-teaser" role="status" hidden>Salut! Sunt asistentul Grădinii Timpului. Cu ce te pot ajuta astăzi: ai nevoie de informații sau vrei să faci o rezervare?</div>
    <button class="chat-launcher" type="button" aria-expanded="false" aria-controls="chat-panel" aria-label="Deschide chatul Boldicu">
      <span class="chat-launcher-face" aria-hidden="true"><span class="chat-face-eyes"></span><span class="chat-face-smile"></span></span>
      <span class="chat-launcher-label">Boldicu</span>
    </button>
    <section class="chat-panel" id="chat-panel" aria-label="Chat Grădina Timpului" hidden>
      <header class="chat-head"><strong>Boldicu</strong><button class="chat-close" type="button" aria-label="Închide chatul Boldicu">×</button></header>
      <div class="chat-log" role="log" aria-live="polite">
        <p class="chat-msg chat-bot">Salut! Sunt asistentul Grădinii Timpului. Cu ce te pot ajuta astăzi: ai nevoie de informații sau vrei să faci o rezervare?</p>
      </div>
      <div class="chat-suggestions" aria-label="Subiecte sugerate">
        <button type="button" data-chat-topic="Despre grădină">Despre grădină</button>
        <button type="button" data-chat-topic="Tarife">Tarife</button>
        <button type="button" data-chat-topic="Aleea terapeutică">Aleea terapeutică</button>
        <button type="button" data-chat-topic="Experiențe">Experiențe</button>
        <button type="button" data-chat-topic="Direcții">Direcții</button>
        <button type="button" data-chat-topic="Rezervare">Rezervare</button>
      </div>
      <form class="chat-form">
        <input type="text" name="message" autocomplete="off" required aria-label="Mesajul tău" placeholder="Scrie un mesaj...">
        <button type="submit">Trimite</button>
      </form>
    </section>`;
  document.body.append(root);

  const launcher = root.querySelector(".chat-launcher");
  const panel = root.querySelector(".chat-panel");
  const log = root.querySelector(".chat-log");
  const form = root.querySelector(".chat-form");
  const input = form.elements.message;
  const teaser = root.querySelector(".chat-teaser");
  const suggestions = root.querySelector(".chat-suggestions");
  let hasSentMessage = false;

  const setOpen = (open) => {
    panel.hidden = !open;
    launcher.setAttribute("aria-expanded", String(open));
    teaser.hidden = true;
    if (open) input.focus();
  };
  const add = (who, text) => {
    const p = document.createElement("p");
    p.className = "chat-msg chat-" + who;
    p.textContent = text;
    log.append(p);
    log.scrollTop = log.scrollHeight;
  };

  const fallbackReply = (message) => {
    const text = message.toLocaleLowerCase("ro");
    if (/rezerv|booking|program|disponibil/.test(text))
      return "Sunt Boldicu. Pentru o rezervare avem nevoie de nume, email, data, tipul evenimentului și numărul de persoane.";
    if (/aleea|terapeut|kneipp|descul/.test(text))
      return "Sunt Boldicu. Aleea terapeutică este un traseu în formă de potcoavă, construit manual din pietre, pietriș, conuri de brad și buștean. Se parcurge desculț și este potrivită adulților și copiilor.";
    if (/tarif|preț|pret|cost|lei/.test(text))
      return "Sunt Boldicu. Accesul costă 30 lei pentru adulți, 15 lei pentru copiii de 5–14 ani, iar copiii sub 5 ani intră gratuit.";
    if (/experien|eveniment|cinema|campare|cine/.test(text))
      return "Sunt Boldicu. În grădină poți lua masa la grătar, face campare cu cortul și foc de tabără, vedea un film sub stele sau participa la ateliere și degustări.";
    if (/direcț|directi|cum ajung|drum|transport|bucurești|brasov|brașov/.test(text))
      return "Sunt Boldicu. Grădina se află în satul Buzaiel, Vama Buzăului. Din Brașov mergeți spre Vama Buzăului și urmați indicatorul către Buzaiel; drumul este asfaltat.";
    if (/despre|grădin|gradin|loc|natura|natură/.test(text))
      return "Sunt Boldicu. Grădina Timpului este o grădină de familie și un refugiu de liniște în natură, în satul Buzaiel, Vama Buzăului.";
    return "Sunt Boldicu. Te pot ajuta cu grădina, aleea terapeutică, tarifele, experiențele, direcțiile și rezervările.";
  };

  const sendMessage = async (message) => {
    const text = (message || "").trim();
    if (!text) return;
    hasSentMessage = true;
    suggestions.hidden = true;
    input.value = "";
    add("user", text);

    let reply;
    try {
      const r = await fetch(`${API_BASE}/api/chat`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ message: text, history }),
      });
      // 429 (usage limit) and 413 (message too long) carry a message meant for the visitor.
      const limited = r.status === 429 || r.status === 413;
      if (!r.ok && !limited) throw new Error(`Chat request failed: ${r.status}`);
      const d = await r.json();
      reply = d.reply ?? d.error ?? fallbackReply(text);
      if (d.error && !limited) reply = fallbackReply(text);
    } catch {
      reply = fallbackReply(text);
    }
    history.push({ role: "user", content: text }, { role: "assistant", content: reply });
    add("bot", reply);
  };

  launcher.addEventListener("click", () => setOpen(panel.hidden));
  root.querySelector(".chat-close").addEventListener("click", () => setOpen(false));
  document.querySelectorAll("[data-open-chat]").forEach((b) => b.addEventListener("click", () => setOpen(true)));
  suggestions.querySelectorAll("[data-chat-topic]").forEach((button) => {
    button.addEventListener("click", () => sendMessage(button.dataset.chatTopic));
  });

  window.setTimeout(() => {
    if (!panel.hidden || hasSentMessage) return;
    teaser.hidden = false;
  }, 4500);

  form.addEventListener("submit", async (e) => {
    e.preventDefault();
    await sendMessage(input.value);
  });
})();

(() => {
  const root = document.querySelector("[data-calendar]");
  if (!root) return;
  const API = `${API_BASE}/api/availability/`;
  const grid = root.querySelector(".cal-grid");
  const title = root.querySelector(".cal-title");
  const status = root.querySelector(".cal-status");
  const today = new Date(); today.setHours(0, 0, 0, 0);
  let view = new Date(today.getFullYear(), today.getMonth(), 1);
  let selected = null;
  let availabilityMonth = "";
  let unavailableDates = new Set();
  const iso = (d) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;

  const describe = (d) => {
    if (typeof d === "boolean") return d ? "Zi disponibilă." : "Zi indisponibilă.";
    if (d && typeof d === "object") {
      const flag = d.available ?? d.isAvailable;
      const n = d.remaining ?? d.spotsLeft ?? d.availableSpots ?? d.slots;
      if (typeof flag === "boolean") return (flag ? "Zi disponibilă" : "Zi indisponibilă") + (typeof n === "number" ? ` (${n} locuri)` : ".");
      return Object.entries(d).map(([k, v]) => `${k}: ${typeof v === "object" ? JSON.stringify(v) : v}`).join(" · ");
    }
    return String(d);
  };

  const select = async (date) => {
    selected = iso(date);
    render();
    status.textContent = "Se încarcă…";
    try {
      const r = await fetch(API + selected);
      if (!r.ok) throw new Error(r.status);
      const ct = r.headers.get("content-type") || "";
      const d = ct.includes("json") ? await r.json() : await r.text();
      if (selected === iso(date)) status.textContent = `${date.toLocaleDateString("ro-RO", { day: "numeric", month: "long", year: "numeric" })}: ${describe(d)}`;
    } catch {
      status.textContent = "Nu am putut verifica disponibilitatea. Încearcă din nou.";
    }
  };

  const loadUnavailableDates = async () => {
    const year = view.getFullYear();
    const month = view.getMonth() + 1;
    const key = `${year}-${month}`;
    if (availabilityMonth === key) return;
    availabilityMonth = key;
    unavailableDates = new Set();
    try {
      const r = await fetch(`${API}${year}/${month}`);
      if (!r.ok) throw new Error(r.status);
      const d = await r.json();
      if (availabilityMonth !== key) return;
      unavailableDates = new Set(Array.isArray(d.unavailableDates) ? d.unavailableDates : []);
      render();
    } catch {
      if (availabilityMonth === key) status.textContent = "Nu am putut încărca zilele ocupate.";
    }
  };

  const render = () => {
    grid.textContent = "";
    title.textContent = view.toLocaleDateString("ro-RO", { month: "long", year: "numeric" });
    ["L", "M", "M", "J", "V", "S", "D"].forEach((n) => {
      const s = document.createElement("span"); s.className = "dow"; s.textContent = n; grid.append(s);
    });
    const offset = (view.getDay() + 6) % 7;
    for (let i = 0; i < offset; i++) grid.append(document.createElement("span"));
    const days = new Date(view.getFullYear(), view.getMonth() + 1, 0).getDate();
    for (let n = 1; n <= days; n++) {
      const date = new Date(view.getFullYear(), view.getMonth(), n);
      const b = document.createElement("button");
      const unavailable = unavailableDates.has(iso(date));
      b.type = "button"; b.textContent = n; b.disabled = date < today || unavailable;
      if (unavailable) b.classList.add("is-unavailable");
      b.setAttribute("aria-label", `${date.toLocaleDateString("ro-RO", { day: "numeric", month: "long" })}${unavailable ? ", zi ocupată" : ""}`);
      b.setAttribute("aria-pressed", String(iso(date) === selected));
      b.addEventListener("click", () => select(date));
      grid.append(b);
    }
    loadUnavailableDates();
  };

  root.querySelector(".cal-prev").addEventListener("click", () => { view = new Date(view.getFullYear(), view.getMonth() - 1, 1); render(); });
  root.querySelector(".cal-next").addEventListener("click", () => { view = new Date(view.getFullYear(), view.getMonth() + 1, 1); render(); });
  render();
})();
