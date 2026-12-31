(function () {
  "use strict";

  var API = "api/admin-dashboard/";
  var login = document.getElementById("admin-login");
  var workspace = document.getElementById("admin-workspace");
  var loginForm = document.getElementById("admin-signin");
  var loginError = document.getElementById("admin-login-error");
  var dataError = document.getElementById("admin-data-error");
  var selectedDays = 7;
  var timer = null;
  var number = new Intl.NumberFormat("en-US");

  function el(id) { return document.getElementById(id); }
  function fmt(value) { return number.format(Number(value) || 0); }
  function countryName(code) {
    if (!/^[A-Z]{2}$/.test(code || "")) return "Unknown";
    if (typeof Intl.DisplayNames === "function")
      return new Intl.DisplayNames(["en"], { type: "region" }).of(code) || code;
    return code;
  }
  function date(value) {
    if (!value) return "—";
    var d = new Date(value);
    return isNaN(d.getTime()) ? "—" : d.toLocaleString([], { dateStyle: "medium", timeStyle: "short" });
  }
  // The economy records' sources (AdminAnalytics.RecordCurrency) in words.
  var SOURCES = {
    "death": "Character deaths",
    "questreward": "Quest rewards",
    "earned.marketplace": "Marketplace sales",
    "spent.marketplace": "Marketplace purchases",
    "keypetstorage": "Key & Pet Storage",
    "petfood": "Pet food",
    "petpen": "Growing the pet pen",
    "earned.doomedeconomy": "Sold at the Divine Forge",
    "spent.doomedeconomy": "Forging at the Divine Forge",
    "realmforge": "Realmforging",
    "doomedworld": "Empowered bosses in the Arena",
    "doomedshop": "Admin command",
    "arena": "Arena",
    "zombies": "Zombies minigame",
    "sheepherding": "Sheep Herding minigame",
    "shop": "Shops",
    "realmpass": "Realm Pass",
    "itembreakdown": "Items broken down",
    "itemeffect": "Fame and gold items used",
    "namechange": "Name changes",
    "guildcreation": "Guilds founded",
    "potionstorage": "Potion storage upgrades",
    "vaultupgrade": "Vault chests",
    "characterslots": "Character slots",
    "skinpurchase": "Skins",
    "revival": "Taken back by a revival",
    "goldstore": "Gold Store",
    "goldstorerefund": "Gold Store refunds",
    "hardmodeweek": "Hard Mode week prizes",
    "other": "Other"
  };
  function sourceName(direction, source) {
    return SOURCES[direction + "." + source] || SOURCES[source] || source.charAt(0).toUpperCase() + source.slice(1);
  }
  function flowName(flow) {
    var parts = flow.split(".");
    return parts[0].charAt(0).toUpperCase() + parts[0].slice(1) + " " + parts[1];
  }
  function sourceLabel(key) {
    var parts = key.split(".");
    return flowName(key) + " · " + sourceName(parts[1], parts[2] || "other");
  }
  function setText(id, value) { el(id).textContent = value == null ? "—" : value; }
  function node(tag, cls, text) {
    var item = document.createElement(tag);
    if (cls) item.className = cls;
    if (text !== undefined) item.textContent = text;
    return item;
  }
  function clear(target) { target.textContent = ""; }
  function row(target, values) {
    var tr = document.createElement("tr");
    values.forEach(function (value) {
      var td = document.createElement("td");
      td.textContent = value == null || value === "" ? "—" : value;
      tr.appendChild(td);
    });
    target.appendChild(tr);
  }
  function errorMessage(response, data) {
    if (response.status === 401) return "Your admin session ended. Sign in again.";
    return data && data.error ? data.error : "The request failed (" + response.status + ").";
  }
  function request(path, options) {
    options = options || {};
    options.cache = "no-store";
    options.credentials = "same-origin";
    return fetch(API + path, options).then(function (response) {
      return response.json().catch(function () { return {}; }).then(function (data) {
        if (!response.ok) throw new Error(errorMessage(response, data));
        return data;
      });
    });
  }
  function formBody(form) {
    return new URLSearchParams(new FormData(form));
  }
  function showWorkspace(name) {
    login.hidden = true;
    workspace.hidden = false;
    setText("admin-who", name);
    // a server without the private part has no such list, and no tab for it
    request("watch").then(function () { el("watch-tab").hidden = false; }, function () { el("watch-tab").hidden = true; });
    showRoute();
    if (timer) clearInterval(timer);
    if (chatTimer) clearInterval(chatTimer);
    chatTimer = setInterval(pollChat, 2000);
    loadTalks();
    // a player's page stays as it is: somebody may be reviving a character on it
    timer = setInterval(function () {
      if (document.hidden) return;
      loadTalks();
      if (onChat() && chat.last === null) openChat();      // it couldn't be loaded before
      if (onChat() || route.view === "player") return;
      if (route.view === "online" || Date.now() - loadedAt > 55000) loadRoute();
    }, 15000);
  }
  function failSession(error) {
    workspace.hidden = true;
    ticket++;
    hideTip();
    login.hidden = false;
    if (error) {
      loginError.textContent = error;
      loginError.hidden = false;
    }
    if (timer) clearInterval(timer);
    if (chatTimer) clearInterval(chatTimer);
  }

  loginForm.addEventListener("submit", function (event) {
    event.preventDefault();
    loginError.hidden = true;
    var submit = loginForm.querySelector("button[type=submit]");
    submit.disabled = true;
    request("signin", { method: "POST", headers: { "Content-Type": "application/x-www-form-urlencoded" }, body: formBody(loginForm) })
      .then(function (data) { loginForm.reset(); showWorkspace(data.name); })
      .catch(function (error) { loginError.textContent = error.message; loginError.hidden = false; })
      .then(function () { submit.disabled = false; });
  });

  request("session").then(function (data) {
    showWorkspace(data.name);
  }).catch(function () {
    login.hidden = false;
    workspace.hidden = true;
  });

  el("admin-signout").addEventListener("click", function () {
    request("signout", { method: "POST" }).catch(function () {}).then(function () {
      failSession("You have signed out.");
    });
  });

  function setRangeLabels() {
    Array.prototype.forEach.call(document.querySelectorAll(".js-range"), function (item) {
      item.textContent = selectedDays;
    });
  }
  el("admin-days").addEventListener("change", function () {
    selectedDays = Number(el("admin-days").value) || 7;
    setRangeLabels();
    loadRoute();
  });
  el("admin-refresh").addEventListener("click", function () { loadRoute(); });

  // Each view has an address (#economy, #guild/12, #player/345, #found/youtube, #talk/12-345), so Back works and one can be sent on.
  var TABS = { overview: "overview", found: "overview", online: "online", chat: "chat", talk: "chat", economy: "economy", guilds: "guilds", guild: "guilds", players: "players", player: "players", watch: "watch", watched: "watch" };
  var route = { view: "overview", id: 0, other: 0 };
  var backTo = "#players";       // the list (everyone, or those online) or guild the last player was opened from
  var loadedAt = 0;              // when anything was last asked for
  var ticket = 0;                // answers to anything asked for before the latest are dropped
  var overviewAt = 0, overviewDays = 0;

  function readRoute() {
    var parts = /^#([a-z]+)(?:\/([a-z0-9-]+))?$/.exec(location.hash) || [];
    var view = Object.prototype.hasOwnProperty.call(TABS, parts[1] || "") ? parts[1] : "overview";
    var id = view === "found" ? parts[2] : Number(parts[2]) || 0;   // an answer goes by its name (FoundUsPoll.Options)
    if ((view === "found" || view === "guild" || view === "player" || view === "watched") && !id) view = TABS[view];
    var pair = view === "talk" && /^(\d+)-(\d+)$/.exec(parts[2] || "");      // two accounts' PMs
    if (pair) return { view: view, id: Number(pair[1]), other: Number(pair[2]) };
    return { view: view === "talk" ? "chat" : view, id: id, other: 0 };
  }
  function showRoute() {
    if (workspace.hidden) return;
    var before = route;
    route = readRoute();
    if (route.view === "player" && (before.view === "guild" || before.view === "found")) backTo = "#" + before.view + "/" + before.id;
    else if (route.view === "online") backTo = "#online";
    else if (route.view === "chat") backTo = "#chat";
    else if (route.view === "talk") backTo = "#talk/" + route.id + "-" + route.other;
    else if (route.view === "players" || route.view === "guilds") backTo = "#players";
    var tab = TABS[route.view];
    Array.prototype.forEach.call(document.querySelectorAll(".admin-tab"), function (button) {
      var active = button.dataset.view === tab;
      button.classList.toggle("active", active);
      button.setAttribute("aria-selected", String(active));
    });
    Array.prototype.forEach.call(document.querySelectorAll(".admin-view"), function (view) {
      view.hidden = view.id !== "view-" + (route.view === "found" ? "found" : tab);
    });
    el("found-page").hidden = route.view !== "found" || shownFound !== route.id;
    el("guilds-list").hidden = route.view !== "guilds";
    el("guild-page").hidden = route.view !== "guild";
    el("players-list").hidden = route.view !== "players";
    el("player-page").hidden = route.view !== "player";
    el("watch-list").hidden = route.view !== "watch";
    el("watched-page").hidden = route.view !== "watched" || shownWatched !== route.id;
    if (route.view === "guild" && shownGuild !== route.id) el("guild-result").hidden = true;
    if (route.view === "player") {
      el("player-result").hidden = true;
      el("player-back").href = backTo;
      el("player-back").textContent = backTo === "#players" ? "← All players" : backTo === "#online" ? "← Online" : /^#(chat|talk)/.test(backTo) ? "← Chat" :
        backTo.indexOf("#found/") === 0 ? "← How they found us" : "← Back to the guild";
    }
    hideTip();
    dataError.hidden = true;
    if (route.view !== before.view || route.id !== before.id || route.other !== before.other) window.scrollTo({ top: 0, behavior: "instant" });
    var overview = route.view === "overview" || route.view === "economy";
    if (overview && overviewDays === selectedDays && Date.now() - overviewAt < 60000) {
      ticket++;
      el("admin-refresh").disabled = false;
      loadEconomyPlayers();
    } else loadRoute();
  }
  window.addEventListener("hashchange", showRoute);
  Array.prototype.forEach.call(document.querySelectorAll(".admin-tab"), function (tab) {
    tab.addEventListener("click", function () { location.hash = tab.dataset.view; });
  });

  function loadRoute() {
    if (workspace.hidden) return;
    var days = selectedDays;
    if (route.view === "guilds") load("guilds", renderGuilds);
    else if (route.view === "found") load("found-us?answer=" + route.id, renderFound);
    else if (route.view === "online") load("online", renderOnline);
    else if (route.view === "chat" || route.view === "talk") openChat();
    else if (route.view === "guild") load("guild?id=" + route.id + "&days=" + days, renderGuild);
    else if (route.view === "players") load(playersPath(), renderPlayers);
    else if (route.view === "watch") load("watch", renderWatch);
    else if (route.view === "watched") load("watched?id=" + route.id, renderWatched);
    else if (route.view === "player") load("player?id=" + route.id, renderPlayer);
    else load("overview?days=" + days, function (data) {
      overviewAt = Date.now();
      overviewDays = days;
      renderOverview(data);
    });
  }
  function load(path, render) {
    var mine = ++ticket;
    loadedAt = Date.now();
    dataError.hidden = true;
    el("admin-refresh").disabled = true;
    request(path)
      .then(function (data) {
        if (mine !== ticket) return;
        setText("admin-updated", "Updated " + new Date().toLocaleTimeString());
        render(data);
      })
      .catch(function (error) {
        if (mine !== ticket) return;
        if (/session ended|sign-in required/i.test(error.message)) return failSession(error.message);
        dataError.textContent = error.message;
        dataError.hidden = false;
      })
      .then(function () { if (mine === ticket) el("admin-refresh").disabled = false; });
  }

  function renderOverview(data) {
    var weekly = data.weekly || {};
    var counts = weekly.counts || {};
    var status = data.status || {};
    var days = status.days || [];
    var servers = data.servers || [];
    var totalCapacity = servers.reduce(function (sum, server) { return sum + server.capacity; }, 0);

    setText("kpi-online", fmt(data.onlinePlayers));
    setText("kpi-peak", "24h peak " + fmt(status.peak24h));
    setText("kpi-worlds", fmt(servers.length));
    setText("kpi-capacity", fmt(totalCapacity) + " player capacity");
    setText("kpi-accounts", fmt(data.accountCount));
    setText("kpi-dungeons", fmt(counts.dungeons));
    setText("kpi-deaths", fmt(counts.deaths));
    setText("kpi-realms", fmt(counts.realmsClosed) + " realm closures");
    setText("kpi-week", "resets " + date(weekly.reset));
    setText("week-reset", "resets " + date(weekly.reset));
    setRangeLabels();

    var worldStatus = el("world-status");
    worldStatus.textContent = status.online ? "Operational" : "No public worlds";
    worldStatus.classList.toggle("down", !status.online);
    clear(el("server-list"));
    if (!servers.length) {
      el("server-list").appendChild(node("p", "admin-empty", "No public worlds are reporting in."));
    } else {
      servers.forEach(function (server) {
        var item = node("div", "admin-server");
        var left = node("span", "admin-server-name", server.name);
        var right = node("strong", "admin-server-load", fmt(server.players) + " / " + fmt(server.capacity));
        var meter = node("span", "admin-meter");
        var fill = node("i", "admin-meter-fill");
        fill.style.width = (server.capacity ? Math.min(100, server.players / server.capacity * 100) : 0) + "%";
        meter.appendChild(fill);
        item.appendChild(left);
        item.appendChild(right);
        item.appendChild(meter);
        el("server-list").appendChild(item);
      });
    }
    renderUptime(days);
    renderRanks("popular-dungeons", data.popularDungeons, "clears", " clears");
    el("dungeons-empty").hidden = !!(data.popularDungeons || []).length;
    renderWeekly(counts);
    renderRanks("dungeon-leaders", weekly.dungeonLeaders, "clears", " clears");
    renderRanks("top-monsters", weekly.topMonsters, "kills", " kills");
    renderWeeklyDays(weekly.days);
    renderCountries(data.countries || []);
    renderFoundUs(data.foundUs || {});
    renderGold(data.gold || {});
    renderEconomy(data.economy || {});
  }

  function renderUptime(days) {
    var target = el("uptime-bars");
    clear(target);
    days.forEach(function (entry) {
      var bar = node("span", "admin-uptime-day");
      var percent = entry.up == null ? null : Math.floor(entry.up * 1000) / 10;
      bar.classList.add(percent == null ? "unknown" : percent >= 99 ? "up" : percent > 0 ? "partial" : "down");
      bar.title = entry.date + ": " + (percent == null ? "no data" : percent + "% up");
      bar.setAttribute("aria-label", bar.title);
      target.appendChild(bar);
    });
  }

  function renderRanks(id, records, valueKey, suffix) {
    var target = el(id);
    clear(target);
    (records || []).forEach(function (record, index) {
      var item = node("div", "admin-rank");
      item.appendChild(node("span", "admin-rank-number", String(index + 1).padStart(2, "0")));
      item.appendChild(node("span", "admin-rank-name", record.name));
      item.appendChild(node("strong", "admin-rank-value", fmt(record[valueKey]) + suffix));
      target.appendChild(item);
    });
    if (!target.children.length)
      target.appendChild(node("p", "admin-empty", "No entries recorded."));
  }

  // The countries of those who played in the window: the first dozen, and the rest when asked for
  var countries = [], allCountries = false, FIRST_COUNTRIES = 12;
  function renderCountries(records) {
    countries = records;
    var listed = countries.filter(function (country) { return country.code; });
    var target = el("countries");
    clear(target);
    var known = listed.length;
    var players = countries.reduce(function (sum, country) { return sum + country.players; }, 0);
    var unknown = players - listed.reduce(function (sum, country) { return sum + country.players; }, 0);
    setText("countries-count", !players ? "" : (known === 1 ? "1 country" : fmt(known) + " countries") + " · " + (players === 1 ? "1 player" : fmt(players) + " players") +
      (unknown ? ", " + fmt(unknown) + " unknown" : ""));
    listed.slice(0, allCountries ? known : FIRST_COUNTRIES).forEach(function (country, index) {
      var item = node("div", "admin-rank");
      item.appendChild(node("span", "admin-rank-number", String(index + 1).padStart(2, "0")));
      var name = node("span", "admin-rank-name", countryName(country.code));
      if (country.online) name.appendChild(node("small", "admin-on", fmt(country.online) + " online"));
      item.appendChild(name);
      item.appendChild(node("strong", "admin-rank-value", country.players === 1 ? "1 player" : fmt(country.players) + " players"));
      target.appendChild(item);
    });
    el("countries-empty").hidden = known > 0;
    setText("countries-empty", players ? "No countries known yet: they need the country database on the game's server, and fill in as players sign in."
      : "Nobody has played in this window yet.");
    el("countries-more").hidden = known <= FIRST_COUNTRIES;
    el("countries-more").setAttribute("aria-expanded", String(allCountries));
    setText("countries-more", allCountries ? "Show fewer" : "Show all " + fmt(known) + " countries");
  }
  el("countries-more").addEventListener("click", function () {
    allCountries = !allCountries;
    renderCountries(countries);
  });

  // The Nexus poll: how each answer did, the most given first (FoundUsPoll). Each opens who gave it.
  function renderFoundUs(data) {
    var answers = (data.answers || []).slice().sort(function (a, b) { return b.players - a.players; });
    var total = answers.reduce(function (sum, answer) { return sum + answer.players; }, 0);
    var most = Math.max(1, answers.length ? answers[0].players : 0);
    var recent = answers.reduce(function (sum, answer) { return sum + answer.recent; }, 0);
    var skipped = Number(data.skipped) || 0;
    var target = el("found-us");
    clear(target);
    setText("found-count", (total === 1 ? "1 answer" : fmt(total) + " answers") + (recent ? " · +" + fmt(recent) + " in " + selectedDays + " days" : "") + (skipped ? " · " + fmt(skipped) + " closed it" : ""));
    el("found-empty").hidden = total > 0;
    target.hidden = !total;
    if (!total) return;
    answers.forEach(function (answer) {
      var item = node(answer.players ? "a" : "div", "admin-server");
      if (answer.players) item.href = "#found/" + answer.id;
      var name = node("span", "admin-server-name", answer.name);
      if (answer.recent) name.appendChild(node("small", "admin-on", "+" + fmt(answer.recent)));
      item.appendChild(name);
      item.appendChild(node("strong", "admin-server-load", fmt(answer.players) + " · " + Math.round(answer.players / total * 100) + "%"));
      var meter = node("span", "admin-meter");
      var fill = node("i", "admin-meter-fill");
      fill.style.width = (answer.players / most * 100).toFixed(1) + "%";
      meter.appendChild(fill);
      item.appendChild(meter);
      target.appendChild(item);
    });
  }

  function renderWeekly(counts) {
    var items = [
      ["Monster kills", counts.kills], ["Dungeon clears", counts.dungeons],
      ["Realm events", counts.events], ["Potions used", counts.potions],
      ["Items forged", counts.forged], ["Realm closures", counts.realmsClosed],
      ["Chains completed", counts.chainsCompleted], ["Chains failed", counts.chainsFailed],
      ["Unique players", counts.activePlayers], ["Fame earned", counts.fameEarned],
      ["Fame spent", counts.fameSpent], ["Pets grown", counts.petsGrown],
      ["Pet levels gained", counts.petLevels], ["Pet food XP fed", counts.petFoodXp],
      ["Fame spent on pet food", counts.petFoodFameSpent],
      ["Realm event credits", counts.eventCredits], ["Realmforged items", counts.realmforged],
      ["Temper ranks", counts.tempered]
    ];
    var target = el("weekly-stats");
    clear(target);
    items.forEach(function (item) {
      var block = node("div", "admin-week-stat");
      block.appendChild(node("span", "", item[0]));
      block.appendChild(node("strong", "", fmt(item[1])));
      target.appendChild(block);
    });
  }

  function renderWeeklyDays(days) {
    var target = el("weekly-days");
    clear(target);
    var metrics = [
      ["activePlayers", "Players"],
      ["dungeons", "Dungeons"],
      ["kills", "Kills"]
    ];
    var maxima = metrics.map(function (metric) {
      return Math.max(1, ...(days || []).map(function (day) { return Number(day[metric[0]]) || 0; }));
    });
    var header = node("div", "admin-weekly-day admin-weekly-head");
    header.appendChild(node("span", "", "UTC day"));
    metrics.forEach(function (metric) { header.appendChild(node("span", "", metric[1])); });
    target.appendChild(header);
    (days || []).forEach(function (day) {
      var line = node("div", "admin-weekly-day");
      var d = new Date(day.date);
      var label = isNaN(d.getTime()) ? "—" : d.toLocaleDateString([], { timeZone: "UTC", weekday: "short", month: "short", day: "numeric" });
      line.appendChild(node("span", "admin-weekly-date", label));
      metrics.forEach(function (metric, index) {
        var value = Math.max(0, Number(day[metric[0]]) || 0);
        var cell = node("div", "admin-weekly-metric");
        cell.appendChild(node("strong", "", fmt(value)));
        var bar = node("span", "admin-weekly-bar");
        bar.appendChild(node("i", ""));
        bar.firstChild.style.width = (value / maxima[index] * 100).toFixed(1) + "%";
        cell.appendChild(bar);
        line.appendChild(cell);
      });
      target.appendChild(line);
    });
  }

  function renderGold(gold) {
    var sales = gold.sales || {};
    var target = el("gold-stats");
    clear(target);
    [
      ["Gold credited", sales.gold], ["Paid orders", sales.orders], ["Refunds", sales.refunds]
    ].forEach(function (item) {
      var block = node("div", "admin-store-stat");
      block.appendChild(node("strong", "", fmt(item[1])));
      block.appendChild(node("span", "", item[0]));
      target.appendChild(block);
    });
    var body = el("gold-recent");
    clear(body);
    (gold.recent || []).forEach(function (entry) {
      row(body, [date(entry.at), entry.player, entry.kind, fmt(entry.gold), entry.price ? entry.price + " " + entry.currency : "—"]);
    });
    if (!body.children.length) row(body, ["—", "No recorded payments", "—", "—", "—"]);
  }

  function renderEconomy(economy) {
    var totals = economy.totals || {};
    hideTip();
    playersStale = true;
    loadEconomyPlayers();
    setText("economy-fame-earned", fmt(totals.fameEarned));
    setText("economy-fame-spent", fmt(totals.fameSpent));
    setText("economy-gold-earned", fmt(totals.goldEarned));
    setText("economy-gold-spent", fmt(totals.goldSpent));
    renderEconomyChart("economy-chart", economy.days || [], economyMovers);
    [["economy-fame-earned", "fame.earned", totals.fameEarned], ["economy-fame-spent", "fame.spent", totals.fameSpent],
      ["economy-gold-earned", "gold.earned", totals.goldEarned], ["economy-gold-spent", "gold.spent", totals.goldSpent]]
      .forEach(function (card) {
        explain(el(card[0]).parentNode, { flow: card[1], total: card[2] || 0, movers: economyMovers });
      });
    renderSources("economy-sources", economy.sources || [], "", economyMovers);
    el("economy-empty").hidden = !!(economy.sources || []).length;
    renderItemSpending("gold-item-spending", economy.itemSpending);
  }

  function renderItemSpending(id, records) {
    var target = el(id);
    clear(target);
    (records || []).forEach(function (entry) {
      row(target, [entry.kind, entry.name, entry.typeId, fmt(entry.purchases), fmt(entry.goldSpent)]);
    });
    if (!target.children.length)
      row(target, ["—", "No tracked item purchases", "—", "—", "—"]);
  }

  // movers: gives who is behind the numbers, for the hover ({ data, error })
  function renderEconomyChart(id, days, movers) {
    var target = el(id);
    clear(target);
    var max = days.reduce(function (m, d) {
      return Math.max(m, d.fameEarned, d.fameSpent, d.goldEarned, d.goldSpent);
    }, 1);
    days.forEach(function (day) {
      var column = node("div", "admin-flow-day");
      var bars = node("div", "admin-flow-bars");
      [["fame-earned", day.fameEarned], ["fame-spent", day.fameSpent], ["gold-earned", day.goldEarned], ["gold-spent", day.goldSpent]]
        .forEach(function (data) {
          // as tall as the chart, so a short bar is as easy to point at as a tall one
          var slot = node("span", "admin-flow-slot");
          var bar = node("i", "admin-flow-bar " + data[0]);
          bar.style.height = Math.max(data[1] ? 3 : 0, data[1] / max * 100) + "%";
          slot.appendChild(bar);
          if (data[1]) explain(slot, { flow: data[0].replace("-", "."), day: day.date, total: data[1], movers: movers });
          bars.appendChild(slot);
        });
      column.appendChild(bars);
      column.appendChild(node("span", "admin-flow-date", day.date.slice(5)));
      target.appendChild(column);
    });
  }

  // Who is behind the Economy tab's numbers (economy-players): asked for while the tab is open,
  // and shown over whatever is pointed at, focused or tapped.
  var tip = node("div", "admin-tip");
  tip.id = "admin-tip";
  tip.setAttribute("role", "tooltip");
  tip.hidden = true;
  document.body.appendChild(tip);
  var tipOn = null;
  var players = null;
  var playersError = "";
  var playersStale = true;
  var playersAsked = 0;

  function loadEconomyPlayers() {
    if (!playersStale || el("view-economy").hidden || workspace.hidden) return;
    var days = selectedDays;
    var asked = ++playersAsked;
    playersStale = false;
    playersError = "";
    if (players && players.historyDays !== days) players = null;
    request("economy-players?days=" + days)
      .then(function (data) { if (asked === playersAsked) players = data; })
      .catch(function (error) {
        if (asked !== playersAsked) return;
        players = null;
        playersError = "Couldn't load who: " + error.message;
      })
      .then(function () { if (tipOn && asked === playersAsked) showTip(tipOn); });
  }

  function economyMovers() { return { data: players, error: playersError }; }

  // about: a flow ("fame.earned") or a source of one ("fame.earned.arena"), its total, a day for one
  // day's, and movers, which gives who is behind it
  function explain(target, about) {
    target.bskAbout = about;
    target.tabIndex = 0;
    target.classList.add("admin-explains");
    target.setAttribute("aria-describedby", "admin-tip");
    if (about.day) {
      target.setAttribute("role", "img");
      target.setAttribute("aria-label", about.day + ", " + flowName(about.flow) + ": " + fmt(about.total));
    }
    if (target.bskExplained) return;
    target.bskExplained = true;
    target.addEventListener("mouseenter", function () { showTip(target); });
    target.addEventListener("focus", function () { showTip(target); });
    target.addEventListener("click", function () { showTip(target); });
    target.addEventListener("mouseleave", hideTip);
    target.addEventListener("blur", hideTip);
  }
  function hideTip() {
    tipOn = null;
    tip.hidden = true;
  }
  document.addEventListener("keydown", function (event) { if (event.key === "Escape") hideTip(); });
  // reaching something with Tab can scroll the page: what's focused keeps its tip while it's in sight
  window.addEventListener("scroll", function () {
    if (!tipOn) return;
    if (document.activeElement !== tipOn) return hideTip();
    var at = tipOn.getBoundingClientRect();
    if (at.bottom > 0 && at.top < window.innerHeight) showTip(tipOn);
    else tip.hidden = true;
  }, { passive: true });

  function tipLine(cls, label, amount) {
    var line = node("div", cls);
    line.appendChild(node("span", "", label));
    if (amount != null) line.appendChild(node("strong", "", fmt(amount)));
    return line;
  }
  function deathLine(death) {
    return death.class + (death.level ? ", level " + death.level : "") +
      (death.killer ? ", killed by " + death.killer : "") + (death.world ? " in " + death.world : "");
  }
  function showTip(target) {
    var about = target.bskAbout;
    tipOn = target;
    clear(tip);
    var when = about.day
      ? new Date(about.day + "T00:00:00Z").toLocaleDateString([], { timeZone: "UTC", weekday: "short", month: "short", day: "numeric" }) + " (UTC)"
      : "Last " + selectedDays + " days";
    tip.appendChild(node("p", "admin-tip-when", when));
    tip.appendChild(tipLine("admin-tip-head", about.source ? sourceLabel(about.source) : flowName(about.flow), about.total));

    var movers = about.movers();
    var who = movers.data;
    var flows = who && (about.day ? who.days[about.day] : who.window) || {};
    var share = who && (about.source ? who.sources[about.source] : flows[about.flow]);
    if (!who) {
      tip.appendChild(node("p", "admin-tip-note", movers.error || "Loading who…"));
    } else if (!share) {
      tip.appendChild(node("p", "admin-tip-note", about.total ? "No player records for this." : "Nothing recorded."));
    } else {
      var direction = (about.source || about.flow).split(".")[1];
      share.top.forEach(function (player) {
        var block = node("div", "admin-tip-player");
        block.appendChild(tipLine("admin-tip-name", player.name, player.amount));
        (player.sources || []).forEach(function (entry) {
          var died = entry.source === "death" && player.deathCount;
          block.appendChild(tipLine("admin-tip-source", sourceName(direction, entry.source) + (died > 1 ? " (" + died + ")" : ""), entry.amount));
          if (died)
            player.deaths.forEach(function (death) {
              block.appendChild(tipLine("admin-tip-death", deathLine(death), player.deathCount > 1 ? death.fame : null));
            });
        });
        if (player.moreSources) block.appendChild(node("div", "admin-tip-source", "and " + player.moreSources + " more"));
        tip.appendChild(block);
      });
      if (share.players > share.top.length) {
        var shown = share.top.reduce(function (sum, player) { return sum + player.amount; }, 0);
        var more = share.players - share.top.length;
        tip.appendChild(tipLine("admin-tip-rest", more + (more === 1 ? " other player" : " other players"), share.total - shown));
      }
    }

    // beside the target when there's room, else over or under it; always on the screen
    tip.hidden = false;
    var at = target.getBoundingClientRect();
    var width = tip.offsetWidth, height = tip.offsetHeight, gap = 10;
    var screenWidth = document.documentElement.clientWidth, screenHeight = window.innerHeight;
    var left, top;
    if (at.right + gap + width <= screenWidth - 8) {
      left = at.right + gap;
      top = at.top;
    } else if (at.left - gap - width >= 8) {
      left = at.left - gap - width;
      top = at.top;
    } else {
      left = at.left;
      top = at.bottom + gap + height <= screenHeight - 8 ? at.bottom + gap : at.top - gap - height;
    }
    tip.style.left = Math.max(8, Math.min(left, screenWidth - width - 8)) + "px";
    tip.style.top = Math.max(8, Math.min(top, screenHeight - height - 8)) + "px";
  }

  function link(href, text) {
    var a = node("a", "admin-link", text);
    a.href = href;
    return a;
  }
  function seen(entry) {
    return entry.online ? node("span", "admin-on", "Online") : date(entry.lastSeen);
  }
  function named(href, entry) {
    var cell = node("span", "admin-named");
    cell.appendChild(link(href, entry.name));
    if (entry.gilded) cell.appendChild(node("em", "", "Gilded"));
    if (entry.admin) cell.appendChild(node("em", "", "Admin"));
    if (entry.guest) cell.appendChild(node("em", "", "Guest"));
    if (entry.hidden) cell.appendChild(node("em", "", "Hidden"));
    if (entry.banned) cell.appendChild(node("em", "bad", "Banned"));
    return cell;
  }
  function passTier(entry) { return entry.passTier ? "Tier " + entry.passTier : "—"; }
  function fameOrNone(value) { return value == null ? "—" : fmt(value); }

  // A table sorted by its headings. columns: [heading, sort key or "", what a cell shows, what it's
  // sorted by when that isn't the row's own field of that name, whether it starts from A or the
  // smallest]. onSort: sorts elsewhere (the server); without it the rows are sorted here.
  function sortable(id, columns, sort, href, onSort) {
    var table = el(id), body = table.tBodies[0], rows = [], empty = "";
    var head = document.createElement("tr");
    columns.forEach(function (column) {
      var th = document.createElement("th");
      th.scope = "col";
      if (column[1]) {
        var button = node("button", "admin-sort", column[0]);
        button.type = "button";
        button.addEventListener("click", function () {
          if (sort.key === column[1]) sort.ascending = !sort.ascending;
          else { sort.key = column[1]; sort.ascending = !!column[4]; }
          draw();
          if (onSort) onSort();
        });
        th.appendChild(button);
        th.dataset.key = column[1];
      } else th.textContent = column[0];
      head.appendChild(th);
    });
    table.tHead.appendChild(head);

    function compare(a, b) {
      var column = columns.filter(function (c) { return c[1] === sort.key; })[0];
      var x = column[3] ? column[3](a) : a[column[1]], y = column[3] ? column[3](b) : b[column[1]];
      // what there's nothing for goes last either way
      if (x == null || y == null) return x == null ? (y == null ? 0 : 1) : -1;
      var by = typeof x === "string" ? x.localeCompare(y, undefined, { sensitivity: "base" }) : x - y;
      return sort.ascending ? by : -by;
    }
    function draw() {
      Array.prototype.forEach.call(head.children, function (th) {
        if (th.dataset.key) th.setAttribute("aria-sort", th.dataset.key !== sort.key ? "none" : sort.ascending ? "ascending" : "descending");
      });
      clear(body);
      (onSort ? rows : rows.slice().sort(compare)).forEach(function (entry) {
        var tr = document.createElement("tr");
        columns.forEach(function (column) {
          var td = document.createElement("td");
          var shown = column[2](entry);
          if (shown instanceof Node) td.appendChild(shown);
          else td.textContent = shown == null || shown === "" ? "—" : shown;
          tr.appendChild(td);
        });
        tr.addEventListener("click", function (event) {
          if (!event.target.closest("a") && !String(window.getSelection())) location.hash = href(entry);
        });
        body.appendChild(tr);
      });
      if (!rows.length) {
        var td = node("td", "admin-none", empty);
        td.colSpan = columns.length;
        body.appendChild(document.createElement("tr")).appendChild(td);
      }
    }
    return function (entries, emptyText) { rows = entries; empty = emptyText; draw(); };
  }

  function place(entry) { return entry ? "#" + entry.rank + " · " + fmt(entry.fame) : "—"; }
  function lastSeenOrder(entry) { return entry.online ? Infinity : entry.lastSeen ? new Date(entry.lastSeen).getTime() : null; }

  // The Guilds tab's list, searched and sorted here
  var guilds = null;
  var drawGuilds = sortable("guilds-table", [
    ["Guild", "name", function (g) { return link("#guild/" + g.id, g.name || "Guild " + g.id); }, null, true],
    ["Founder", "founder", function (g) { return g.founder; }, null, true],
    ["Hall", "hall", function (g) { return g.hall; }],
    ["Members", "members", function (g) { return fmt(g.members); }],
    ["Online", "online", function (g) { return fmt(g.online); }],
    ["Played in 14 days", "active", function (g) { return fmt(g.active); }],
    ["Guild fame", "fame", function (g) { return fmt(g.fame); }],
    ["All-time", "totalFame", function (g) { return fmt(g.totalFame); }],
    ["Guild Living", "living", function (g) { return place(g.living); }, function (g) { return g.living ? g.living.fame : null; }],
    ["Guild Dead", "dead", function (g) { return place(g.dead); }, function (g) { return g.dead ? g.dead.fame : null; }]
  ], { key: "active", ascending: false }, function (g) { return "#guild/" + g.id; });

  // Who gave one of the poll's answers, from the Overview
  var shownFound = "";
  var drawFound = sortable("found-table", [
    ["Player", "name", function (p) { return named("#player/" + p.id, p); }, null, true],
    ["Answered", "answered", function (p) { return date(p.answered); }],
    ["Joined", "joined", function (p) { return date(p.joined); }],
    ["Last seen", "lastSeen", seen, lastSeenOrder],
    ["Living fame", "living", function (p) { return fameOrNone(p.living); }]
  ], { key: "answered", ascending: false }, function (p) { return "#player/" + p.id; });

  function renderFound(data) {
    shownFound = data.id;
    el("found-page").hidden = false;
    setText("found-name", data.name);
    setText("found-players", data.players.length === 1 ? "1 player" : fmt(data.players.length) + " players");
    drawFound(data.players, "Nobody has given this answer yet.");
  }

  function renderGuilds(data) {
    guilds = data;
    showGuilds();
  }
  function showGuilds() {
    if (!guilds) return;
    var query = el("guild-query").value.trim().toLowerCase();
    var found = guilds.guilds.filter(function (g) { return (g.name || "").toLowerCase().indexOf(query) >= 0; });
    drawGuilds(found, query ? "No guild has that in its name." : "There are no guilds yet.");
    setText("guilds-count", found.length === 1 ? "1 guild" : fmt(found.length) + " guilds");
    el("guilds-unranked").hidden = guilds.ranked;
  }
  el("guild-query").addEventListener("input", showGuilds);

  // One guild
  var shownGuild = 0;
  var guildMoves = null, guildMembers = {}, vaultLog = [];
  function guildMovers() { return { data: guildMoves, error: "" }; }
  var drawMembers = sortable("guild-members", [
    ["Player", "name", function (m) { return named("#player/" + m.id, m); }, null, true],
    ["Rank", "rankOrder", function (m) { return m.rank; }],
    ["Last seen", "lastSeen", seen, lastSeenOrder],
    ["Living fame", "living", function (m) { return fameOrNone(m.living); }],
    ["Realm Pass", "passXp", passTier],
    ["Given to guild", "guildFame", function (m) { return fmt(m.guildFame); }],
    ["Earned", "earned", function (m) { return m.admin ? "—" : fmt(m.earned); }],
    ["Spent", "spent", function (m) { return m.admin ? "—" : fmt(m.spent); }],
    ["Dungeons", "dungeons", function (m) { return m.admin ? "—" : fmt(m.dungeons); }]
  ], { key: "rankOrder", ascending: false }, function (m) { return "#player/" + m.id; });

  function renderGuild(data) {
    if (shownGuild !== data.id) el("vault-query").value = "";
    shownGuild = data.id;
    guildMoves = data.movers;
    hideTip();
    setRangeLabels();
    el("guild-result").hidden = false;
    setText("guild-id", "#" + data.id);
    setText("guild-title", data.name || "Guild " + data.id);
    setText("guild-meta", "Guild Hall " + data.hall + " of " + data.halls + " · every member gets " + data.buffs + " · founder: " + (data.founder || "none now"));
    setText("guild-places", !data.ranked ? "Hall of Champions: not ranked yet, the server has just started"
      : "Hall of Champions: Guild Living " + place(data.living) + " · Guild Dead " + place(data.dead));
    var online = data.members.filter(function (m) { return m.online; }).length;
    var badge = el("guild-online");
    badge.textContent = online ? fmt(online) + " online" : "Nobody online";
    badge.classList.toggle("down", !online);
    el("guild-board").textContent = data.board || "Nothing on the board.";

    var cards = el("guild-kpis");
    clear(cards);
    var totals = data.economy.totals;
    var days = "last " + selectedDays + " days";
    [
      ["Members", fmt(data.members.length), fmt(online) + " online"],
      ["Guild fame", fmt(data.fame), fmt(data.totalFame) + " all-time"],
      ["Vault", fmt(data.vault.used) + " / " + fmt(data.vault.slots), "slots used"],
      ["Fame earned by members", fmt(totals.fameEarned), days, "fame.earned", totals.fameEarned],
      ["Fame spent by members", fmt(totals.fameSpent), days, "fame.spent", totals.fameSpent]
    ].forEach(function (item) {
      var card = node("article", "admin-kpi");
      card.appendChild(node("span", "", item[0]));
      card.appendChild(node("strong", "", item[1]));
      card.appendChild(node("small", "", item[2]));
      if (item[3]) explain(card, { flow: item[3], total: item[4], movers: guildMovers });
      cards.appendChild(card);
    });

    drawMembers(data.members, "");
    renderEconomyChart("guild-chart", data.economy.days, guildMovers);
    renderSources("guild-sources", data.economy.sources, "Its members earned and spent nothing in this window.", guildMovers);
    renderRanks("guild-dungeons", data.popularDungeons, "clears", " clears");

    guildMembers = {};
    data.members.forEach(function (m) { guildMembers[m.name.toLowerCase()] = m.id; });
    vaultLog = data.vault.log;
    renderVaultLog();
    var items = el("vault-items");
    clear(items);
    data.vault.items.forEach(function (entry) {
      var item = node("div", "admin-source");
      var label = node("span", "admin-source-label", entry.name);
      if (entry.shiny) label.appendChild(node("em", "admin-shiny", "Shiny"));
      item.appendChild(label);
      item.appendChild(node("strong", "", "× " + fmt(entry.count)));
      items.appendChild(item);
    });
    if (!items.children.length) items.appendChild(node("p", "admin-empty", "The vault is empty."));
  }

  function renderVaultLog() {
    var query = el("vault-query").value.trim().toLowerCase();
    var body = el("vault-log");
    clear(body);
    vaultLog.forEach(function (move) {
      if (query && (move.name + "\n" + move.item).toLowerCase().indexOf(query) < 0) return;
      var tr = document.createElement("tr");
      // the log keeps names: a member's is a link, a name from before a change or of somebody gone isn't
      var id = guildMembers[move.name.toLowerCase()];
      [date(move.at), id ? link("#player/" + id, move.name) : move.name, node("span", move.put ? "admin-put" : "admin-took", move.put ? "Put in" : "Took out"), move.item]
        .forEach(function (value) {
          var td = document.createElement("td");
          if (value instanceof Node) td.appendChild(value);
          else td.textContent = value;
          tr.appendChild(td);
        });
      body.appendChild(tr);
    });
    if (!body.children.length) {
      var none = node("td", "admin-none", vaultLog.length ? "No move matches that." : "Nothing has gone in or out yet.");
      none.colSpan = 4;
      body.appendChild(document.createElement("tr")).appendChild(none);
    }
  }
  el("vault-query").addEventListener("input", renderVaultLog);

  // The Online tab's list, searched and sorted here
  var online = null;
  function guildLink(p) { return p.guildId ? link("#guild/" + p.guildId, p.guild || "Guild " + p.guildId) : "—"; }
  function duration(seconds) {
    if (seconds == null) return "—";
    var minutes = Math.floor(seconds / 60), hours = Math.floor(minutes / 60);
    return minutes < 1 ? "Just now" : hours ? hours + " h " + minutes % 60 + " min" : minutes + " min";
  }
  var drawOnline = sortable("online-table", [
    ["Player", "name", function (p) { return named("#player/" + p.id, p); }, null, true],
    ["Playing", "class", function (p) { return p.class ? p.class + ", level " + p.level : "—"; }, null, true],
    ["On for", "seconds", function (p) { return duration(p.seconds); }],
    ["World", "world", function (p) { return p.world || "Coming in"; }, null, true],
    ["Server", "server", function (p) { return p.server; }, null, true],
    ["Guild", "guild", guildLink, null, true],
    ["Living fame", "living", function (p) { return fameOrNone(p.living); }],
    ["Realm Pass", "passXp", passTier],
    ["Fame", "fame", function (p) { return fmt(p.fame); }],
    ["Gold", "gold", function (p) { return fmt(p.gold); }]
  ], { key: "name", ascending: true }, function (p) { return "#player/" + p.id; });

  function renderOnline(data) {
    online = data;
    showOnline();
  }
  function showOnline() {
    if (!online) return;
    var query = el("online-query").value.trim().toLowerCase();
    drawOnline(online.players.filter(function (p) {
      return [p.name, p.class, p.guild, p.server, p.world].some(function (text) { return (text || "").toLowerCase().indexOf(query) >= 0; });
    }), query && online.players.length ? "Nobody online matches that." : "Nobody is online.");
    setText("online-count", (online.count === 1 ? "1 player" : fmt(online.count) + " players") +
      (online.admins ? " and " + (online.admins === 1 ? "1 admin" : fmt(online.admins) + " admins") : ""));
  }
  el("online-query").addEventListener("input", showOnline);

  // The Chat tab: the game's chat as it's said, the PMs by who wrote to whom, and writing in the game.
  var CHANNELS = [["local", "Local"], ["all", "All"], ["guild", "Guild"], ["party", "Party"], ["pm", "PMs"], ["glass", "Scrying Glass"], ["help", "Help calls"]];
  var MOST_LINES = 1500;         // on the page at once
  var chatTimer = null;
  var chat = { me: 0, last: null, oldest: 0, turn: 0, busy: false, follow: true };   // turn: answers for an earlier filter are dropped; follow: at the newest line
  var chatOff = stored("chat.off", {});                         // the channels unticked
  var chatSeen = stored("chat.seen", {});                       // the last line read of each talk of ours
  var talks = null, talksBusy = false;

  function stored(key, fallback) {
    try { return JSON.parse(localStorage.getItem("bsk." + key)) || fallback; } catch (error) { return fallback; }
  }
  function store(key, value) {
    try { localStorage.setItem("bsk." + key, JSON.stringify(value)); } catch (error) { /* private window */ }
  }
  function onChat() { return !workspace.hidden && TABS[route.view] === "chat"; }
  function channelName(id) {
    var found = CHANNELS.filter(function (c) { return c[0] === id; })[0];
    return id === "pm" ? "PM" : id === "help" ? "Help" : id === "glass" ? "Glass" : found ? found[1] : id;
  }
  function chatPath() {
    if (route.view === "talk") return "chat?a=" + route.id + "&b=" + route.other;
    var shown = CHANNELS.map(function (c) { return c[0]; }).filter(function (id) { return !chatOff[id]; });
    return "chat?channels=" + shown.join(",") + "&q=" + encodeURIComponent(el("chat-query").value.trim());
  }
  function atBottom() {
    var box = el("chat-lines");
    return box.scrollHeight - box.scrollTop - box.clientHeight < 40;
  }
  function toBottom() {
    chat.follow = true;
    el("chat-lines").scrollTop = el("chat-lines").scrollHeight;
    el("chat-newer").hidden = true;
  }

  function openChat() {
    var talk = route.view === "talk", turn = ++chat.turn;
    // a line half written to one player never goes to another
    if (chat.address !== location.hash) {
      el("chat-text").value = "";
      closeMute();
    }
    chat.address = location.hash;
    chatError("");
    chat.last = null;
    chat.busy = false;
    clear(el("chat-rows"));
    el("chat-older").hidden = el("chat-newer").hidden = el("chat-empty").hidden = true;
    el("chat-channels").hidden = el("chat-query").parentNode.hidden = talk;
    el("chat-back").hidden = !talk;
    setText("chat-eyebrow", talk ? "Private messages" : "Live from the game");
    showTalkHead();
    load(chatPath(), function (data) {
      if (turn !== chat.turn) return;
      chat.last = data.last;
      chat.me = data.me;
      chat.oldest = data.lines.length ? data.lines[0].id : 0;
      data.lines.forEach(function (line) { el("chat-rows").appendChild(chatRow(line)); });
      el("chat-older").hidden = !data.more;
      chatEmpty();
      toBottom();
      readTalk(data.lines);
    });
    loadTalks();
    loadWhere();
  }
  function chatEmpty() {
    el("chat-empty").hidden = el("chat-rows").childNodes.length > 0;
    setText("chat-empty", route.view === "talk" ? "No messages between them in the last 30 days."
      : el("chat-query").value.trim() || Object.keys(chatOff).length ? "Nothing said matches that yet." : "Nobody has said anything yet.");
  }
  function pollChat() {
    if (!onChat() || document.hidden || chat.busy || chat.last === null) return;
    var turn = chat.turn;
    chat.busy = true;
    request(chatPath() + "&after=" + chat.last).then(function (data) {
      if (turn !== chat.turn) return;
      chat.busy = false;
      var follow = chat.follow, more = data.last !== chat.last && data.lines.length > 0;
      chat.last = data.last;
      setText("admin-updated", "Updated " + new Date().toLocaleTimeString());
      if (!more) return;
      var rows = el("chat-rows");
      if (!chat.oldest) chat.oldest = data.lines[0].id;
      data.lines.forEach(function (line) { rows.appendChild(chatRow(line)); });
      // not while somebody reads further up: the lines would move under them
      while (follow && rows.childNodes.length > MOST_LINES) {
        rows.removeChild(rows.firstChild);
        chat.oldest = Number(rows.firstChild.dataset.id);
        el("chat-older").hidden = false;
      }
      chatEmpty();
      if (follow) toBottom(); else el("chat-newer").hidden = false;
      readTalk(data.lines);
      if (data.lines.some(function (line) { return line.channel === "pm"; })) loadTalks();
    }).catch(function (error) {
      if (turn !== chat.turn) return;
      chat.busy = false;
      if (/session ended|sign-in required/i.test(error.message)) return failSession(error.message);
      setText("admin-updated", "Can't reach the server, trying again");
    });
  }

  function chatRow(line) {
    var item = node("div", "admin-chat-line " + line.channel);
    item.dataset.id = line.id;
    var when = new Date(line.at), today = when.toDateString() === new Date().toDateString();
    var time = node("time", "", (today ? "" : when.toLocaleDateString([], { day: "numeric", month: "short" }) + " ") + when.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" }));
    time.title = when.toLocaleString();
    item.appendChild(time);
    item.appendChild(node("span", "admin-chat-tag", channelName(line.channel)));
    var body = node("div", "admin-chat-body");
    body.appendChild(link("#player/" + line.from, line.name || "Account " + line.from));
    if (line.to) {
      body.appendChild(node("span", "admin-chat-where", line.channel === "glass" ? " watching " : " to "));
      body.appendChild(link("#player/" + line.to, line.toName || "Account " + line.to));
    }
    var where = [line.groupName || (line.channel === "party" ? "Party " + line.group : ""), line.world, line.dashboard ? "from the dashboard" : ""].filter(Boolean).join(" · ");
    if (where && line.channel !== "help") body.appendChild(node("span", "admin-chat-where", " " + where));
    body.appendChild(node("p", "", line.channel === "help" ? "calls for help in " + line.text : line.text));
    item.appendChild(body);
    if (chat.me !== line.from) {
      var acts = node("span", "admin-chat-acts");
      if (route.view !== "talk") acts.appendChild(chatAct("PM", "Write to " + line.name, function () {
        el("chat-to").value = "pm";
        el("chat-player").hidden = false;
        el("chat-player").value = line.name;
        el("chat-text").focus();
      }));
      acts.appendChild(chatAct("Mute", "Mute or unmute " + line.name, function () { openMute(line.from, line.name); }));
      item.appendChild(acts);
    }
    return item;
  }
  function chatAct(text, title, act) {
    var button = node("button", "admin-chat-act", text);
    button.type = "button";
    button.title = title;
    button.addEventListener("click", act);
    return button;
  }

  // Muting the player a line is from: how they stand now, then for how long or not any more
  var muting = 0;                // their account; an answer about another one is dropped
  function openMute(id, name) {
    muting = id;
    setText("mute-who", name);
    setText("mute-state", "");
    el("chat-mute").hidden = false;
    el("mute-set").disabled = el("mute-lift").disabled = true;
    el("mute-for").focus();
    askMute(id, request("chat/mute?accountId=" + id));
  }
  function closeMute() {
    muting = 0;
    el("chat-mute").hidden = true;
  }
  function askMute(id, asked) {
    asked.then(function (data) {
      if (muting !== id) return;
      setText("mute-state", data.refusal || (data.forever ? "is muted until it's lifted." : data.muted ? "is muted until " + date(data.until) + "." : "can chat."));
      setText("mute-set", data.muted ? "Change" : "Mute");
      el("mute-set").disabled = !!data.refusal;
      el("mute-lift").disabled = !data.muted;
    }).catch(function (error) {
      if (/session ended|sign-in required/i.test(error.message)) return failSession(error.message);
      if (muting !== id) return;
      setText("mute-state", error.message);
      el("mute-set").disabled = el("mute-lift").disabled = false;
    });
  }
  function sendMute(path, form) {
    el("mute-set").disabled = el("mute-lift").disabled = true;
    askMute(muting, request(path, { method: "POST", body: new URLSearchParams(form) }));
  }
  el("chat-mute").addEventListener("submit", function (event) {
    event.preventDefault();
    if (muting) sendMute("chat/mute", { accountId: muting, minutes: el("mute-for").value });
  });
  el("mute-lift").addEventListener("click", function () { if (muting) sendMute("chat/unmute", { accountId: muting }); });
  el("mute-close").addEventListener("click", closeMute);

  el("chat-older").addEventListener("click", function () {
    var button = el("chat-older"), turn = chat.turn;
    button.disabled = true;
    request(chatPath() + "&before=" + chat.oldest).then(function (data) {
      if (turn !== chat.turn) return;
      var box = el("chat-lines"), rows = el("chat-rows"), before = box.scrollHeight - box.scrollTop, first = rows.firstChild;
      data.lines.forEach(function (line) { rows.insertBefore(chatRow(line), first); });
      if (data.lines.length) chat.oldest = data.lines[0].id;
      button.hidden = !data.more;
      box.scrollTop = box.scrollHeight - before;
    }).catch(function (error) {
      chatError(error.message);
    }).then(function () { button.disabled = false; });
  });
  el("chat-newer").addEventListener("click", toBottom);
  el("chat-lines").addEventListener("scroll", function () {
    chat.follow = atBottom();
    if (chat.follow) el("chat-newer").hidden = true;
  });
  // the window's size, or a phone's keyboard, moves the lines
  if (window.ResizeObserver) new ResizeObserver(function () { if (onChat() && chat.follow) toBottom(); }).observe(el("chat-lines"));
  CHANNELS.forEach(function (channel) {
    var label = node("label", "admin-chat-pick " + channel[0]), box = node("input");
    box.type = "checkbox";
    box.checked = !chatOff[channel[0]];
    box.addEventListener("change", function () {
      if (box.checked) delete chatOff[channel[0]]; else chatOff[channel[0]] = 1;
      store("chat.off", chatOff);
      openChat();
    });
    label.appendChild(box);
    label.appendChild(document.createTextNode(channel[1]));
    el("chat-channels").appendChild(label);
  });
  var chatTyping = null;
  el("chat-query").addEventListener("input", function () {
    clearTimeout(chatTyping);
    chatTyping = setTimeout(function () { if (route.view === "chat") openChat(); }, 300);
  });

  // The conversations: two players each, ours marked while there's a line in them we haven't seen here
  function talkKey(line) { return Math.min(line.from, line.to) + "-" + Math.max(line.from, line.to); }
  function unread(talk) {
    return talks.me === talk.last.to && talk.last.id > (chatSeen[talkKey(talk.last)] || 0);
  }
  function readTalk(lines) {
    if (route.view !== "talk" || !lines.length || document.hidden) return;
    var last = lines[lines.length - 1];
    chatSeen[talkKey(last)] = Math.max(chatSeen[talkKey(last)] || 0, last.id);
    store("chat.seen", chatSeen);
    showTalks();
  }
  function loadTalks() {
    if (talksBusy || workspace.hidden) return;
    talksBusy = true;
    request("chat/conversations").then(function (data) {
      talks = data;
      showTalks();
      showTalkHead();
    }, function () { /* the page's own request says what's wrong */ }).then(function () { talksBusy = false; });
  }
  function talkNames(last) { return last.from === talks.me ? [last.toName] : last.to === talks.me ? [last.name] : [last.name, last.toName].sort(); }
  function showTalks() {
    if (!talks) return;
    var news = talks.conversations.filter(unread).length;
    el("chat-unread").hidden = !news;
    setText("chat-unread", news);
    el("chat-unread").title = news === 1 ? "1 conversation with a new message to you" : news + " conversations with new messages to you";
    var query = el("talks-query").value.trim().toLowerCase(), list = el("talks");
    var found = talks.conversations.filter(function (talk) {
      return [talk.last.name, talk.last.toName].some(function (name) { return (name || "").toLowerCase().indexOf(query) >= 0; });
    });
    clear(list);
    found.slice(0, 100).forEach(function (talk) {
      var last = talk.last, mine = last.from === talks.me || last.to === talks.me, key = talkKey(last);
      var item = link("#talk/" + key, "");
      item.className = "admin-talk" + (mine ? " mine" : "") + (unread(talk) ? " new" : "") + (route.view === "talk" && key === Math.min(route.id, route.other) + "-" + Math.max(route.id, route.other) ? " open" : "");
      item.appendChild(node("strong", "", talkNames(last).join(" and ")));
      item.appendChild(node("small", "", date(last.at)));
      item.appendChild(node("span", "", (last.from === talks.me ? "You" : last.name) + ": " + last.text));
      list.appendChild(item);
    });
    setText("talks-count", fmt(talks.conversations.length));
    el("talks-empty").hidden = found.length > 0;
    setText("talks-empty", query ? "No conversation with a player like that." : "Nobody has sent a private message yet.");
  }
  el("talks-query").addEventListener("input", showTalks);

  // the player we're in a conversation with, when it's one of ours
  function talkingTo() {
    if (route.view !== "talk" || !talks || (route.id !== talks.me && route.other !== talks.me)) return null;
    var talk = talks.conversations.filter(function (t) { return talkKey(t.last) === Math.min(route.id, route.other) + "-" + Math.max(route.id, route.other); })[0];
    return talk ? talkNames(talk.last)[0] : null;
  }
  function showTalkHead() {
    if (!onChat()) return;
    var talk = route.view === "talk", to = talkingTo();
    var here = talk && talks && talks.conversations.filter(function (t) { return talkKey(t.last) === Math.min(route.id, route.other) + "-" + Math.max(route.id, route.other); })[0];
    setText("chat-title", !talk ? "Chat" : here ? talkNames(here.last).join(" and ") : "Conversation");
    // two other players' conversation is only for reading
    el("chat-write").hidden = el("chat-note").hidden = talk && !to;
    el("chat-to").hidden = talk;
    el("chat-player").hidden = talk || el("chat-to").value !== "pm";
    el("chat-text").placeholder = to ? "Write to " + to : "Write in the game";
  }

  function loadWhere() {
    request("chat/worlds").then(function (data) {
      var select = el("chat-to"), before = select.value || "all";
      clear(select);
      function add(to, value, text) {
        var option = node("option", "", text);
        option.value = value;
        to.appendChild(option);
      }
      add(select, "all", "Everyone (/all)");
      if (data.guild) add(select, "guild", "Your guild, " + data.guild);
      add(select, "pm", "A player (PM)");
      if (data.worlds.length) {
        var group = node("optgroup");
        group.label = "In one world";
        var servers = data.worlds.map(function (w) { return w.serverName; }).filter(function (name, i, all) { return all.indexOf(name) === i; });
        data.worlds.forEach(function (w) {
          add(group, w.server + "|" + w.world, w.name + (servers.length > 1 ? ", " + w.serverName : "") + " (" + w.players + ")");
        });
        select.appendChild(group);
      }
      select.value = before;
      // the world written to is empty now: never send its line to everyone instead
      if (select.selectedIndex < 0) {
        add(select, before, "That world is empty now");
        select.value = before;
      }
      showTalkHead();
    }, function () { /* the page's own request says what's wrong */ });
  }
  el("chat-to").addEventListener("focus", loadWhere);
  el("chat-to").addEventListener("change", function () {
    showTalkHead();
    if (el("chat-to").value === "pm") el("chat-player").focus();
  });
  function chatError(text) {
    setText("chat-error", text || "");
    el("chat-error").hidden = !text;
  }
  el("chat-write").addEventListener("submit", function (event) {
    event.preventDefault();
    var text = el("chat-text").value.trim(), to = talkingTo(), where = to ? "pm" : el("chat-to").value;
    if (!text) return;
    var form = { text: text, channel: where };
    if (where === "pm") {
      form.to = to || el("chat-player").value.trim();
      if (!form.to) { chatError("Whom to? Write the player's name."); el("chat-player").focus(); return; }
    } else if (where.indexOf("|") > 0) {
      form.channel = "local";
      form.server = where.split("|")[0];
      form.world = where.split("|")[1];
    }
    chatError("");
    el("chat-send").disabled = true;
    request("chat/send", { method: "POST", body: new URLSearchParams(form) }).then(function () {
      if (el("chat-text").value.trim() === text) el("chat-text").value = "";
      toBottom();
    }).catch(function (error) {
      if (/session ended|sign-in required/i.test(error.message)) return failSession(error.message);
      chatError(error.message);
    }).then(function () {
      // the server takes a line a second
      setTimeout(function () { el("chat-send").disabled = false; pollChat(); }, 1100);
    });
  });

  // The Watch tab: what the server's private part has to show, all its words from there
  var shownWatched = 0, watchedMark = null, watchedLog = [];
  var watched = { data: null, part: 0, filter: "", open: {} };
  var drawWatch = sortable("watch-table", [
    ["Player", "name", function (p) {
      var cell = node("span", "admin-tags");
      cell.appendChild(link("#watched/" + p.id, p.name));
      if (p.online) cell.appendChild(node("span", "admin-on", "Online"));
      tags(cell, p.tags);
      return cell;
    }, null, true],
    ["Happening to them", "", function (p) { return p.now.length ? tags(node("span", "admin-tags"), p.now.map(function (t) { return { text: t, tone: "bad" }; })) : "Nothing"; }],
    ["Noticed", "", function (p) { return tags(node("span", "admin-tags"), p.noticed.map(function (n) { return { text: n.title + " ×" + fmt(n.times) }; })); }],
    ["Times", "total", function (p) { return fmt(p.total); }],
    ["Last", "last", function (p) { return date(p.last); }]
  ], { key: "last", ascending: false }, function (p) { return "#watched/" + p.id; });

  function tags(target, list) {
    list.forEach(function (tag) { target.appendChild(node("em", "admin-tag" + (tag.tone ? " " + tag.tone : ""), tag.text)); });
    return target;
  }
  // buttons of which one is chosen; pick(value) says whether to go ahead
  function choice(options, value, label, pick, cls) {
    var group = node("div", "admin-choice" + (cls ? " " + cls : ""));
    group.setAttribute("role", "group");
    group.setAttribute("aria-label", label);
    options.forEach(function (option) {
      var button = node("button", "", option.title);
      button.type = "button";
      button.setAttribute("aria-pressed", String(String(option.value) === String(value)));
      button.addEventListener("click", function () {
        if (button.getAttribute("aria-pressed") !== "true") pick(option.value, group);
      });
      group.appendChild(button);
    });
    return group;
  }
  // sends a change and shows the page as it is then; what's wrong goes in the line of that id
  function sendWatch(path, body, box, errorId, again) {
    el(errorId).hidden = true;
    Array.prototype.forEach.call(box.querySelectorAll("button, input"), function (b) { b.disabled = true; });
    return request(path, { method: "POST", headers: { "Content-Type": "application/x-www-form-urlencoded" }, body: new URLSearchParams(body) }).then(function () {
      again(function () { setText("admin-updated", watched.saved); });
    }, function (error) {
      if (/session ended|sign-in required/i.test(error.message)) return failSession(error.message);
      again(function () {
        el(errorId).textContent = error.message;
        el(errorId).hidden = false;
      });
    });
  }
  function setWatch(control, value, box) {
    if (control.ask && Number(value) > Number(control.value) && !window.confirm(control.ask + "\n\nThis changes what happens to people playing now. It can be switched off here again.")) {
      if (control.kind === "switch") box.querySelector("input").checked = false;
      return;
    }
    sendWatch("watchSet", { name: control.name, value: String(value) }, box, "watch-error", function (then) {
      load("watch", function (data) { renderWatch(data, true); then(); });
    });
  }
  function watchControl(control) {
    var box = node("div", "admin-control " + control.kind), input, changed = Number(control.value) !== Number(control.usual);
    if (control.kind === "choice") {
      box.appendChild(choice(control.options, control.value, control.label, function (value) { setWatch(control, value, box); }));
      return box;
    }
    var label = node("label");
    input = document.createElement("input");
    if (control.kind === "switch") {
      input.type = "checkbox";
      input.setAttribute("role", "switch");
      input.checked = control.value > 0;
      input.addEventListener("change", function () { setWatch(control, input.checked ? 1 : 0, box); });
    } else {
      input.type = "number";
      input.step = "any";
      input.min = control.min;
      input.max = control.max;
      input.value = control.value;
      input.addEventListener("change", function () {
        if (input.value === "" || !input.checkValidity()) {
          el("watch-error").textContent = control.label + ": from " + control.min + " to " + control.max + ".";
          el("watch-error").hidden = false;
          input.value = control.value;
        } else setWatch(control, input.value, box);
      });
    }
    label.appendChild(input);
    label.appendChild(node("span", "", control.label));
    box.appendChild(label);
    if (control.kind === "number" && changed) {
      var back = node("button", "admin-usual", "Back to " + control.usual);
      back.type = "button";
      back.addEventListener("click", function () { setWatch(control, control.usual, box); });
      box.appendChild(back);
    }
    return box;
  }
  function watchCard(card) {
    var box = node("article", "admin-watch-card" + (card.on ? " on" : "")), head = node("div", "admin-watch-head");
    head.appendChild(node("h3", "", card.title));
    head.appendChild(node("em", "admin-tag" + (card.on ? " bad" : ""), card.state));
    box.appendChild(head);
    box.appendChild(node("p", "", card.words));
    card.controls.forEach(function (control) { box.appendChild(watchControl(control)); });
    if (card.nearest.length) {
      var near = node("p", "admin-watch-near", "Nearest the limit: ");
      card.nearest.forEach(function (p, i) {
        if (i) near.appendChild(document.createTextNode(", "));
        near.appendChild(link("#watched/" + p.id, p.name));
        near.appendChild(document.createTextNode(" " + p.percent + "%"));
      });
      box.appendChild(near);
    }
    if (card.more.length) {
      var more = document.createElement("details");
      more.open = !!watched.open[card.key];
      more.addEventListener("toggle", function () { watched.open[card.key] = more.open; });
      more.appendChild(node("summary", "", "Limits and notices"));
      card.more.forEach(function (control) { more.appendChild(watchControl(control)); });
      box.appendChild(more);
    }
    return box;
  }
  function showWatchPart() {
    var data = watched.data, last = data.sections.length + 1;
    var parts = [{ value: 0, title: "Players" }].concat(data.sections.map(function (s, i) { return { value: i + 1, title: s.title }; }), { value: last, title: "Recent changes" });
    clear(el("watch-parts"));
    el("watch-parts").appendChild(choice(parts, watched.part, "Parts of the Watch tab", function (value) { watched.part = value; el("watch-error").hidden = true; showWatchPart(); }, "tabs"));
    el("watch-players").hidden = watched.part !== 0;
    el("watch-changes").hidden = watched.part !== last;
    Array.prototype.forEach.call(el("watch-sections").children, function (section, i) { section.hidden = watched.part !== i + 1; });
  }
  function showWatchPlayers() {
    var data = watched.data, query = el("watch-query").value.trim().toLowerCase();
    function within(key) { return data.players.filter(function (p) { return !key || p.groups.indexOf(key) >= 0; }); }
    clear(el("watch-filters"));
    el("watch-filters").appendChild(choice(data.filters.map(function (f) { return { value: f.key, title: f.title + " " + fmt(within(f.key).length) }; }), watched.filter, "Which players",
      function (value) { watched.filter = value; showWatchPlayers(); }));
    var shown = within(watched.filter).filter(function (p) { return p.name.toLowerCase().indexOf(query) >= 0; });
    setText("watch-count", shown.length === 1 ? "1 player" : fmt(shown.length) + " players");
    drawWatch(shown, data.players.length ? "Nobody here." : "Nobody has been flagged.");
  }
  el("watch-query").addEventListener("input", function () { if (watched.data) showWatchPlayers(); });
  function renderWatch(data, now) {
    watched.data = data;
    watched.saved = data.saved;
    el("watch-error").hidden = true;
    setText("watch-intro", data.intro);
    showWatchPlayers();
    clear(el("watch-changed"));
    data.changes.forEach(function (c) { row(el("watch-changed"), [date(c.time), c.by, c.words]); });
    if (!data.changes.length) row(el("watch-changed"), ["Nothing yet"]);
    // somebody may be typing in one of these: they stay as they are
    var sections = el("watch-sections");
    if (now || !sections.contains(document.activeElement) || document.activeElement.type !== "number") {
      clear(sections);
      data.sections.forEach(function (s) {
        var panel = node("section", "admin-panel"), head = node("div", "admin-panel-head"), cards = node("div", "admin-watch-cards");
        head.appendChild(node("h2", "", s.title));
        panel.appendChild(head);
        if (s.words) panel.appendChild(node("p", "admin-empty", s.words));
        s.controls.forEach(function (control) { panel.appendChild(watchControl(control)); });
        s.cards.forEach(function (card) { cards.appendChild(watchCard(card)); });
        if (s.cards.length) panel.appendChild(cards);
        sections.appendChild(panel);
      });
    }
    showWatchPart();
  }

  function setWatched(body, box) {
    var id = shownWatched;
    sendWatch("watchOwn", { id: String(id), key: body.key, value: body.value }, box, "watched-error", function (then) {
      load("watched?id=" + id, function (data) { renderWatched(data); then(); });
    });
  }
  function drawWatchedLog() {
    var kind = el("watched-kind").value;
    clear(el("watched-log"));
    watchedLog.forEach(function (n) { if (!kind || n.title === kind) row(el("watched-log"), [date(n.time), n.title, n.words, n.world, n.acted ? "Yes" : "No"]); });
    if (!watchedLog.length) row(el("watched-log"), ["Nothing yet"]);
  }
  el("watched-kind").addEventListener("change", drawWatchedLog);
  function renderWatched(data) {
    shownWatched = data.id;
    watched.saved = data.saved;
    el("watched-page").hidden = false;
    el("watched-error").hidden = true;
    setText("watched-name", data.name);
    el("watched-player").href = "#player/" + data.id;
    clear(el("watched-tags"));
    if (data.online) el("watched-tags").appendChild(node("span", "admin-on", "Online"));
    tags(el("watched-tags"), data.tags);
    watchedMark = data.mark;
    el("watched-mark").hidden = false;
    setText("watched-mark-words", watchedMark.words);
    setText("watched-mark-set", watchedMark.button);
    clear(el("watched-all"));
    data.all.forEach(function (all) {
      var button = node("button", "btn btn-ghost admin-more", all.title);
      button.type = "button";
      button.addEventListener("click", function () {
        if (all.value !== "1" || window.confirm(all.title + ": " + data.name + "?")) setWatched({ key: "tricks", value: all.value }, el("watched-all"));
      });
      el("watched-all").appendChild(button);
    });
    clear(el("watched-treatment"));
    data.treatment.forEach(function (part) {
      el("watched-treatment").appendChild(node("h3", "admin-watch-part", part.title));
      part.rows.forEach(function (r) {
        var line = node("div", "admin-watch-row" + (r.now ? " on" : "")), words = node("div"), name = node("strong", "", r.title);
        words.appendChild(name);
        words.appendChild(node("em", "admin-tag" + (r.now ? " bad" : ""), r.now ? "On now" : "Not now"));
        words.appendChild(node("p", "", r.words + "."));
        words.appendChild(node("small", "", "Set for all: " + r.general));
        line.appendChild(words);
        line.appendChild(choice(data.choices, r.own, r.title, function (value) { setWatched({ key: r.key, value: value }, line); }));
        el("watched-treatment").appendChild(line);
      });
    });
    clear(el("watched-found"));
    data.found.forEach(function (f) { row(el("watched-found"), [f.title, fmt(f.times), date(f.last), f.worst + "% of the limit", f.words]); });
    if (!data.found.length) row(el("watched-found"), ["Nothing noticed"]);
    watchedLog = data.log;
    var kind = el("watched-kind"), chosen = kind.value;
    clear(kind);
    kind.appendChild(new Option("Everything", ""));
    data.log.map(function (n) { return n.title; }).filter(function (t, i, all) { return all.indexOf(t) === i; }).forEach(function (t) { kind.appendChild(new Option(t, t)); });
    kind.value = chosen;
    if (kind.selectedIndex < 0) kind.value = "";
    drawWatchedLog();
  }
  el("watched-mark-set").addEventListener("click", function () {
    var id = shownWatched;
    if (!watchedMark || !window.confirm(watchedMark.button + ": " + el("watched-name").textContent + "?\n\n" + watchedMark.ask)) return;
    sendWatch("watchMark", { id: String(id), on: String(!watchedMark.on) }, el("watched-mark"), "watched-error", function (then) {
      el("watched-mark-set").disabled = false;
      load("watched?id=" + id, function (data) { renderWatched(data); then(); });
    });
  });
  el("watched-clear").addEventListener("click", function () {
    var id = shownWatched;
    if (!window.confirm("Clear everything noticed about " + el("watched-name").textContent + ", their mark and what's set for them? It can't be brought back.")) return;
    request("watchClear", { method: "POST", headers: { "Content-Type": "application/x-www-form-urlencoded" }, body: new URLSearchParams({ id: String(id) }) })
      .then(function () { location.hash = "#watch"; }, function (error) {
        el("watched-error").textContent = error.message;
        el("watched-error").hidden = false;
      });
  });

  // The Players tab's list, searched and sorted by the server, a page at a time
  var playerSort = { key: "seen", ascending: false };
  var playerPage = 1;
  var typing = null;
  function playersPath() {
    return "players?q=" + encodeURIComponent(el("player-query").value.trim()) + "&show=" + el("player-show").value +
      "&sort=" + playerSort.key + "&dir=" + (playerSort.ascending ? "asc" : "desc") + "&page=" + playerPage;
  }
  function findPlayers() {
    if (typing) clearTimeout(typing);
    typing = null;
    playerPage = 1;
    if (route.view === "players") loadRoute();
  }
  var drawPlayers = sortable("players-table", [
    ["Player", "name", function (p) { return named("#player/" + p.id, p); }, null, true],
    ["Guild", "", guildLink],
    ["Last seen", "seen", seen],
    ["Living fame", "living", function (p) { return fameOrNone(p.living); }],
    ["Realm Pass", "pass", passTier],
    ["Fame", "fame", function (p) { return fmt(p.fame); }],
    ["Gold", "gold", function (p) { return fmt(p.gold); }],
    ["Joined", "joined", function (p) { return date(p.joined); }]
  ], playerSort, function (p) { return "#player/" + p.id; }, findPlayers);

  function renderPlayers(data) {
    playerPage = data.page;
    drawPlayers(data.players, "Nobody matches that.");
    var first = (data.page - 1) * data.pageSize;
    setText("players-count", data.total ? fmt(first + 1) + "–" + fmt(first + data.players.length) + " of " + fmt(data.total) : "0 players");
    el("players-before").disabled = data.page <= 1;
    el("players-after").disabled = first + data.players.length >= data.total;
  }
  el("player-query").addEventListener("input", function () {
    if (typing) clearTimeout(typing);
    typing = setTimeout(findPlayers, 250);
  });
  el("player-search").addEventListener("submit", function (event) {
    event.preventDefault();
    findPlayers();
  });
  el("player-show").addEventListener("change", findPlayers);
  [["players-before", -1], ["players-after", 1]].forEach(function (turn) {
    el(turn[0]).addEventListener("click", function () {
      playerPage += turn[1];
      loadRoute();
    });
  });

  el("player-dead-characters").addEventListener("click", function (event) {
    var button = event.target.closest("button[data-revive-char]");
    if (!button || button.disabled) return;
    var accountId = button.dataset.accountId;
    var charId = button.dataset.reviveChar;
    var owed = Number(button.dataset.fameOwed);
    var itemsOwed = JSON.parse(button.dataset.itemsOwed);
    var takes = [];
    if (owed > 0) takes.push("The " + fmt(owed) + " fame its last death paid comes off the account.");
    if (itemsOwed.length) takes.push("The items that death gave back are taken: " + itemsOwed.join(", ") +
      ". One that's no longer in the Gift Chest or the Marketplace box comes off the character.");
    if (button.dataset.prizeOwed) takes.push("Its death spin's prize, " + button.dataset.prizeOwed + ", is taken if it's still in the Gift Chest.");
    if (!window.confirm(button.getAttribute("aria-label") + "? Its saved progress and equipment will be kept." +
      (takes.length ? "\n\nIt has been revived before. " + takes.join(" ") : ""))) return;

    el("player-revive-error").hidden = true;
    el("player-revive-success").hidden = true;
    button.disabled = true;
    var revived = false;
    var taken = [];
    request("revive", {
      method: "POST",
      headers: { "Content-Type": "application/x-www-form-urlencoded" },
      body: new URLSearchParams({ accountId: accountId, charId: charId })
    }).then(function (result) {
      revived = true;
      if (result.fameTaken > 0) taken.push(fmt(result.fameTaken) + " fame");
      taken = taken.concat(result.itemsTaken || []);
      return request("player?id=" + encodeURIComponent(accountId));
    }).then(function (data) {
      if (route.view !== "player" || String(route.id) !== accountId) return;
      renderPlayer(data);
      el("player-revive-success").textContent = "Character revived." + (taken.length ? " Taken back: " + taken.join(", ") + "." : "");
      el("player-revive-success").hidden = false;
    }).catch(function (error) {
      if (/session ended|sign-in required/i.test(error.message)) return failSession(error.message);
      el("player-revive-error").textContent = revived
        ? "Character revived, but the player record could not be refreshed: " + error.message
        : error.message;
      el("player-revive-error").hidden = false;
    }).then(function () {
      button.disabled = false;
    });
  });

  // The player's Realm Pass, and giving them tiers or XP
  var passOf = null;
  function amount(tiers, xp) {
    var parts = [];
    if (tiers) parts.push(fmt(tiers) + (tiers === 1 ? " tier" : " tiers"));
    if (xp) parts.push(fmt(xp) + " XP");
    return parts.join(" and ");
  }
  function renderPass(account, pass) {
    if (!passOf || passOf.id !== account.id) el("pass-amount").value = "";
    passOf = { id: account.id, name: account.name };
    el("pass-error").hidden = true;
    el("pass-success").hidden = true;
    el("pass-body").hidden = !pass;
    el("pass-none").hidden = !!pass;
    el("pass-gilded").hidden = !pass;
    setText("pass-season", pass ? pass.season + ", until " + date(pass.endsAt) : "This season");
    if (!pass) {
      setText("pass-none", account.guest ? "A guest has no Realm Pass." : "There's no season running.");
      return;
    }
    var badge = el("pass-gilded");
    badge.textContent = pass.gilded ? "Gilded" : "Not Gilded";
    badge.className = "admin-status " + (pass.gilded ? "gilded" : "plain");
    var last = pass.tier >= pass.tiers;
    setText("pass-tier", "Tier " + pass.tier + " of " + pass.tiers);
    setText("pass-xp", fmt(pass.xpIntoTier) + " of " + fmt(pass.xpForTier) + " XP to " + (last ? "the next Wayfarer's Cache" : "tier " + (pass.tier + 1)) +
      " · " + fmt(pass.xp) + " in all · " + fmt(pass.xpPerTier) + " a tier");
    el("pass-bar").style.width = Math.min(100, pass.tiers ? 100 * pass.xp / (pass.tiers * pass.xpPerTier) : 0) + "%";
    var ready = [];
    if (pass.tiersReady) ready.push(fmt(pass.tiersReady) + (pass.tiersReady === 1 ? " tier" : " tiers"));
    if (pass.cachesReady) ready.push(fmt(pass.cachesReady) + (pass.cachesReady === 1 ? " cache" : " caches"));
    setText("pass-ready", ready.length ? "Not claimed yet: " + ready.join(" and ") : "Nothing waits to be claimed");
    setText("pass-past", pass.gildedSeasons.length ? "Seasons Gilded: " + pass.gildedSeasons.join(", ") : "Never had a Gilded pass");
    el("pass-waiting").hidden = !pass.waiting;
    if (pass.waiting) setText("pass-waiting", amount(pass.waiting.tiers, pass.waiting.xp) + " given and waiting until they next play: they'll be on tier " + pass.waiting.tier + ".");
  }
  el("pass-give").addEventListener("submit", function (event) {
    event.preventDefault();
    var button = el("pass-send");
    if (!passOf || button.disabled) return;
    var to = passOf, kind = el("pass-kind").value, n = Number(el("pass-amount").value);
    var what = kind === "tiers" ? amount(n, 0) : amount(0, n);
    el("pass-error").hidden = true;
    el("pass-success").hidden = true;
    if (!(n > 0 && n % 1 === 0)) {
      el("pass-error").textContent = "Enter a whole number, 1 or more.";
      el("pass-error").hidden = false;
      return;
    }
    if (!window.confirm("Give " + to.name + " " + what + " on the Realm Pass? It can't be taken back.")) return;
    button.disabled = true;
    var given = false;
    var body = new URLSearchParams({ accountId: String(to.id) });
    body.set(kind, String(n));
    request("pass", { method: "POST", headers: { "Content-Type": "application/x-www-form-urlencoded" }, body: body })
      .then(function () {
        given = true;
        // the world server puts it on the pass of somebody in the game: give it a moment
        return new Promise(function (done) { setTimeout(done, 700); });
      })
      .then(function () { return request("player?id=" + to.id); })
      .then(function (data) {
        if (route.view !== "player" || route.id !== to.id) return;
        renderPlayer(data);
        el("pass-amount").value = "";
        el("pass-success").textContent = what + (data.pass && data.pass.waiting ? " given: it waits until they next play." : " given.");
        el("pass-success").hidden = false;
      })
      .catch(function (error) {
        if (/session ended|sign-in required/i.test(error.message)) return failSession(error.message);
        if (route.view !== "player" || route.id !== to.id) return;
        el("pass-error").textContent = given ? what + " given, but the player's page couldn't be refreshed: " + error.message : error.message;
        el("pass-error").hidden = false;
      })
      .then(function () { button.disabled = false; });
  });

  function renderPlayer(data) {
    var account = data.account;
    el("player-result").hidden = false;
    el("player-revive-error").hidden = true;
    el("player-revive-success").hidden = true;
    setText("player-id", "#" + account.id);
    el("player-watch").hidden = el("watch-tab").hidden;
    el("player-watch").href = "#watched/" + account.id;
    setText("player-title", account.name);
    setText("player-meta", (account.guest ? "Guest" : "Registered") + " · Rank " + account.rank + " · Joined " + date(account.created) + " · Last seen " + date(account.lastSeen));
    var inGuild = el("player-guild");
    clear(inGuild);
    if (account.guildId) {
      inGuild.appendChild(document.createTextNode(account.guildRank + " of "));
      inGuild.appendChild(link("#guild/" + account.guildId, account.guild || "Guild " + account.guildId));
    } else inGuild.textContent = "In no guild";
    setText("player-countries", "Registered in " + countryName(account.registrationCountry) + " · Last game sign-in from " + countryName(account.lastSignInCountry));
    var online = el("player-online");
    online.textContent = account.online ? "Online / account locked" : "Offline";
    online.classList.toggle("down", !account.online);
    var values = [
      ["Fame balance", account.fame], ["Lifetime fame earned", account.lifetimeFameEarned],
      ["Gold balance", account.gold], ["Lifetime gold credited", account.lifetimeGoldEarned],
      ["Living characters", account.livingCharacters], ["Dead characters", account.deadCharacters]
    ];
    var cards = el("player-kpis");
    clear(cards);
    values.forEach(function (item) {
      var card = node("article", "admin-kpi");
      card.appendChild(node("span", "", item[0]));
      card.appendChild(node("strong", "", fmt(item[1])));
      cards.appendChild(card);
    });

    renderPass(account, data.pass);
    renderSources("player-economy", data.economy.sources || [], "No tracked currency activity for this player in the last 30 days.");
    renderItemSpending("player-item-spending", data.economy.itemSpending);
    renderRanks("player-dungeons", data.popularDungeons, "clears", " clears");
    setText("player-dead", fmt(account.deadCharacters) + " dead characters");
    var characters = el("player-characters");
    clear(characters);
    (data.characters || []).forEach(function (character) {
      row(characters, [character.class, fmt(character.level), fmt(character.fame), date(character.created), date(character.lastSeen)]);
    });
    if (!characters.children.length) row(characters, ["No living characters", "—", "—", "—", "—"]);
    var deadCharacters = el("player-dead-characters");
    clear(deadCharacters);
    (data.deadCharacters || []).forEach(function (character) {
      var tr = document.createElement("tr");
      [character.class, fmt(character.level), fmt(character.fame)].forEach(function (value) {
        var td = document.createElement("td");
        td.textContent = value == null || value === "" ? "—" : value;
        tr.appendChild(td);
      });
      var action = document.createElement("td");
      var revive = node("button", "btn btn-ghost admin-revive", "Revive");
      revive.type = "button";
      revive.dataset.accountId = String(account.id);
      revive.dataset.reviveChar = String(character.charId);
      revive.dataset.fameOwed = String(character.fameOwed || 0);
      revive.dataset.itemsOwed = JSON.stringify(character.itemsOwed || []);
      revive.dataset.prizeOwed = character.prizeOwed || "";
      revive.setAttribute("aria-label", "Revive " + character.class + " for " + account.name);
      action.appendChild(revive);
      tr.appendChild(action);
      deadCharacters.appendChild(tr);
    });
    if (!deadCharacters.children.length) row(deadCharacters, ["No dead characters", "—", "—", "—"]);
    var purchases = el("player-purchases");
    clear(purchases);
    (data.goldPurchases || []).forEach(function (purchase) {
      row(purchases, [date(purchase.at), fmt(purchase.gold), purchase.price + " " + purchase.currency, purchase.status, fmt(purchase.takenBack)]);
    });
    if (!purchases.children.length) row(purchases, ["No gold purchases", "—", "—", "—", "—"]);
  }

  function renderSources(id, sources, emptyText, movers) {
    var target = el(id);
    clear(target);
    sources.forEach(function (entry) {
      var item = node("div", "admin-source");
      item.appendChild(node("span", "admin-source-label", sourceLabel(entry.source)));
      item.appendChild(node("strong", "", fmt(entry.amount)));
      if (movers) explain(item, { source: entry.source, total: entry.amount, movers: movers });
      target.appendChild(item);
    });
    if (!target.children.length && emptyText) target.appendChild(node("p", "admin-empty", emptyText));
  }
})();
