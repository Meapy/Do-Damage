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
    loadOverview();
    timer = setInterval(function () { if (!document.hidden) loadOverview(); }, 60000);
  }
  function failSession(error) {
    workspace.hidden = true;
    login.hidden = false;
    if (error) {
      loginError.textContent = error;
      loginError.hidden = false;
    }
    if (timer) clearInterval(timer);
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
    loadOverview();
  });
  el("admin-refresh").addEventListener("click", loadOverview);

  Array.prototype.forEach.call(document.querySelectorAll(".admin-tab"), function (tab) {
    tab.addEventListener("click", function () {
      Array.prototype.forEach.call(document.querySelectorAll(".admin-tab"), function (button) {
        var active = button === tab;
        button.classList.toggle("active", active);
        button.setAttribute("aria-selected", String(active));
      });
      Array.prototype.forEach.call(document.querySelectorAll(".admin-view"), function (view) {
        view.hidden = view.id !== "view-" + tab.dataset.view;
      });
      hideTip();
      loadEconomyPlayers();
    });
  });

  function loadOverview() {
    if (workspace.hidden) return;
    dataError.hidden = true;
    el("admin-refresh").disabled = true;
    request("overview?days=" + selectedDays)
      .then(renderOverview)
      .catch(function (error) {
        if (/session ended|sign-in required/i.test(error.message)) return failSession(error.message);
        dataError.textContent = error.message;
        dataError.hidden = false;
      })
      .then(function () { el("admin-refresh").disabled = false; });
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
    setText("admin-updated", "Updated " + new Date(data.generatedAt).toLocaleTimeString());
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
    renderEconomyChart(economy.days || []);
    var target = el("economy-sources");
    clear(target);
    [["economy-fame-earned", "fame.earned", totals.fameEarned], ["economy-fame-spent", "fame.spent", totals.fameSpent],
      ["economy-gold-earned", "gold.earned", totals.goldEarned], ["economy-gold-spent", "gold.spent", totals.goldSpent]]
      .forEach(function (card) {
        explain(el(card[0]).parentNode, { flow: card[1], total: card[2] || 0 });
      });
    (economy.sources || []).forEach(function (entry) {
      var item = node("div", "admin-source");
      item.appendChild(node("span", "admin-source-label", sourceLabel(entry.source)));
      item.appendChild(node("strong", "", fmt(entry.amount)));
      explain(item, { source: entry.source, total: entry.amount });
      target.appendChild(item);
    });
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

  function renderEconomyChart(days) {
    var target = el("economy-chart");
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
          if (data[1]) explain(slot, { flow: data[0].replace("-", "."), day: day.date, total: data[1] });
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

    var flows = players && (about.day ? players.days[about.day] : players.window) || {};
    var share = players && (about.source ? players.sources[about.source] : flows[about.flow]);
    if (!players) {
      tip.appendChild(node("p", "admin-tip-note", playersError || "Loading who…"));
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

  el("player-search").addEventListener("submit", function (event) {
    event.preventDefault();
    var searchError = el("player-error");
    searchError.hidden = true;
    el("player-result").hidden = true;
    request("player?name=" + encodeURIComponent(el("player-name").value.trim()))
      .then(renderPlayer)
      .catch(function (error) {
        if (/session ended|sign-in required/i.test(error.message)) return failSession(error.message);
        searchError.textContent = error.message;
        searchError.hidden = false;
      });
  });

  el("player-dead-characters").addEventListener("click", function (event) {
    var button = event.target.closest("button[data-revive-char]");
    if (!button || button.disabled) return;
    var accountId = button.dataset.accountId;
    var charId = button.dataset.reviveChar;
    if (!window.confirm(button.getAttribute("aria-label") + "? Its saved progress and equipment will be kept.")) return;

    el("player-revive-error").hidden = true;
    el("player-revive-success").hidden = true;
    button.disabled = true;
    var accountName = el("player-title").textContent;
    var revived = false;
    request("revive", {
      method: "POST",
      headers: { "Content-Type": "application/x-www-form-urlencoded" },
      body: new URLSearchParams({ accountId: accountId, charId: charId })
    }).then(function () {
      revived = true;
      return request("player?name=" + encodeURIComponent(accountName));
    }).then(function (data) {
      renderPlayer(data);
      el("player-revive-success").textContent = "Character revived.";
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

  function renderPlayer(data) {
    var account = data.account;
    el("player-result").hidden = false;
    el("player-revive-error").hidden = true;
    el("player-revive-success").hidden = true;
    setText("player-id", "#" + account.id);
    setText("player-title", account.name);
    setText("player-meta", (account.guest ? "Guest" : "Registered") + " · Rank " + account.rank + (account.guildId ? " · Guild " + account.guildId : "") + " · Joined " + date(account.created) + " · Last seen " + date(account.lastSeen));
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

  function renderSources(id, sources, emptyText) {
    var target = el(id);
    clear(target);
    sources.forEach(function (entry) {
      var item = node("div", "admin-source");
      item.appendChild(node("span", "admin-source-label", sourceLabel(entry.source)));
      item.appendChild(node("strong", "", fmt(entry.amount)));
      target.appendChild(item);
    });
    if (!target.children.length) target.appendChild(node("p", "admin-empty", emptyText));
  }

  window.bskAdmin = { renderEconomyChart: renderEconomyChart };
})();
