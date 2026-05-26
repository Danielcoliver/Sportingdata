const ROLE = {
  ANALYST: 1,
  COACH: 2,
  DIRECTOR: 3,
  ADMINISTRATOR: 4
};

const ENTITY_CONFIG = {
  teams: {
    label: "Equipes",
    singular: "equipe",
    route: "manage-teams",
    path: "/api/teams",
    fields: [
      { name: "name", label: "Nome da equipe", type: "text", placeholder: "Lions FC", required: true },
      { name: "shortCode", label: "Sigla", type: "text", placeholder: "LIO", required: true, maxLength: 10 },
      { name: "country", label: "Pais", type: "text", placeholder: "Brazil", required: true },
      { name: "coachName", label: "Tecnico", type: "text", placeholder: "Marcos Silva", required: true }
    ]
  },
  players: {
    label: "Jogadores",
    singular: "jogador",
    route: "manage-players",
    path: "/api/players",
    fields: [
      { name: "fullName", label: "Nome completo", type: "text", placeholder: "Joao Silva", required: true },
      { name: "position", label: "Posicao", type: "text", placeholder: "Atacante", required: true },
      { name: "shirtNumber", label: "Numero da camisa", type: "number", min: 1, max: 99, required: true },
      { name: "birthDate", label: "Data de nascimento", type: "date", required: true },
      { name: "teamId", label: "Equipe", type: "select", source: "teams", required: true }
    ]
  },
  matches: {
    label: "Partidas",
    singular: "partida",
    route: "manage-matches",
    path: "/api/matches",
    fields: [
      { name: "homeTeamId", label: "Time mandante", type: "select", source: "teams", required: true },
      { name: "awayTeamId", label: "Time visitante", type: "select", source: "teams", required: true },
      { name: "matchDateUtc", label: "Data e hora UTC", type: "datetime-local", required: true },
      { name: "competition", label: "Competicao", type: "text", placeholder: "Premier League", required: true },
      { name: "venue", label: "Estadio", type: "text", placeholder: "Central Arena", required: true },
      { name: "homeScore", label: "Gols mandante", type: "number", min: 0, max: 99, required: true },
      { name: "awayScore", label: "Gols visitante", type: "number", min: 0, max: 99, required: true }
    ]
  },
  metrics: {
    label: "Metricas",
    singular: "metrica",
    route: "manage-metrics",
    path: "/api/metrics",
    fields: [
      { name: "name", label: "Nome da metrica", type: "text", placeholder: "Possession", required: true },
      { name: "value", label: "Valor", type: "decimal", min: 0, max: 100000, required: true },
      { name: "unit", label: "Unidade", type: "text", placeholder: "percent", required: true },
      {
        name: "scope",
        label: "Escopo",
        type: "select",
        required: true,
        options: [
          { value: "1", label: "Jogador" },
          { value: "2", label: "Equipe" },
          { value: "3", label: "Partida" }
        ]
      },
      { name: "playerId", label: "Jogador", type: "select", source: "players", scopeVisibility: [1] },
      { name: "teamId", label: "Equipe", type: "select", source: "teams", scopeVisibility: [2] },
      { name: "matchId", label: "Partida", type: "select", source: "matches", scopeVisibility: [3] },
      { name: "recordedAtUtc", label: "Registrado em UTC", type: "datetime-local", required: true }
    ]
  }
};

const EXPLORER_FILTERS = {
  teams: [],
  players: [
    { name: "teamId", queryName: "teamId", label: "Equipe", type: "select", source: "teams" }
  ],
  matches: [
    { name: "teamId", queryName: "teamId", label: "Equipe", type: "select", source: "teams" },
    { name: "fromUtc", queryName: "fromUtc", label: "De", type: "date" },
    { name: "toUtc", queryName: "toUtc", label: "Ate", type: "date" }
  ],
  metrics: [
    { name: "playerId", queryName: "playerId", label: "Jogador", type: "select", source: "players" },
    { name: "teamId", queryName: "teamId", label: "Equipe", type: "select", source: "teams" },
    { name: "matchId", queryName: "matchId", label: "Partida", type: "select", source: "matches" },
    { name: "name", queryName: "name", label: "Nome da metrica", type: "text", placeholder: "Possession" }
  ]
};

const ROUTES = {
  dashboard: {
    title: "Analytics Dashboard",
    description: "Platform overview, live data volume and operational shortcuts.",
    screenId: "dashboard-screen"
  },
  explorer: {
    title: "Data Explorer",
    description: "Readonly query surface for teams, players, matches and metrics.",
    screenId: "explorer-screen"
  },
  "manage-teams": {
    title: "Teams Management",
    description: "Register, edit and archive teams with the Stitch admin shell.",
    screenId: "teams-screen",
    adminOnly: true,
    entity: "teams"
  },
  "manage-players": {
    title: "Players",
    description: "Operate players, club assignments and core sporting attributes.",
    screenId: "players-screen",
    adminOnly: true,
    entity: "players"
  },
  "manage-matches": {
    title: "Matches",
    description: "Operate fixtures, calendar and scores with duplicate protection.",
    screenId: "matches-screen",
    adminOnly: true,
    entity: "matches"
  },
  "manage-metrics": {
    title: "Metrics",
    description: "Operate player, team and match metrics in an admin matrix.",
    screenId: "metrics-screen",
    adminOnly: true,
    entity: "metrics"
  },
  imports: {
    title: "Data Import Hub",
    description: "Run sample or real imports. Available only to administrators.",
    screenId: "imports-screen",
    adminOnly: true
  }
};

const state = {
  token: localStorage.getItem("sportingdata-token") ?? "",
  user: parseStoredUser(),
  route: "dashboard",
  dashboard: {
    teams: 0,
    players: 0,
    matches: 0,
    metrics: 0
  },
  lookups: {
    teams: [],
    players: [],
    matches: [],
    metrics: []
  },
  explorer: {
    entity: "teams",
    items: []
  },
  management: {
    entity: "teams",
    editingId: null,
    items: []
  }
};

const refs = {
  authView: document.getElementById("auth-view"),
  workspaceView: document.getElementById("workspace-view"),
  status: document.getElementById("status"),
  output: document.getElementById("response-output"),
  sessionUser: document.getElementById("session-user"),
  sessionEmail: document.getElementById("session-email"),
  sessionRole: document.getElementById("session-role"),
  sessionAccess: document.getElementById("session-access"),
  sessionMode: document.getElementById("session-mode"),
  permissionSummary: document.getElementById("permission-summary"),
  tokenPreview: document.getElementById("token-preview"),
  globalSearch: document.getElementById("global-search"),
  screenTitle: document.getElementById("screen-title"),
  screenDescription: document.getElementById("screen-description"),
  statTeams: document.getElementById("stat-teams"),
  statPlayers: document.getElementById("stat-players"),
  statMatches: document.getElementById("stat-matches"),
  statMetrics: document.getElementById("stat-metrics"),
  dashboardPreview: document.getElementById("dashboard-preview"),
  dashboardActivity: document.getElementById("dashboard-activity"),
  teamsSearch: document.getElementById("teams-search"),
  teamsSort: document.getElementById("teams-sort"),
  playersSearch: document.getElementById("players-search"),
  playersTeamFilter: document.getElementById("players-team-filter"),
  matchesFrom: document.getElementById("matches-from"),
  matchesTo: document.getElementById("matches-to"),
  matchesTeamFilter: document.getElementById("matches-team-filter"),
  metricsTeamFilter: document.getElementById("metrics-team-filter"),
  metricsPlayerFilter: document.getElementById("metrics-player-filter"),
  metricsMatchFilter: document.getElementById("metrics-match-filter"),
  metricsNameFilter: document.getElementById("metrics-name-filter"),
  explorerEntity: document.getElementById("explorer-entity"),
  explorerFilters: document.getElementById("explorer-filters"),
  explorerTitle: document.getElementById("explorer-title"),
  explorerCount: document.getElementById("explorer-count"),
  explorerResults: document.getElementById("explorer-results"),
  managementModal: document.getElementById("management-modal"),
  managementFormTitle: document.getElementById("management-form-title"),
  managementFormMode: document.getElementById("management-form-mode"),
  managementFields: document.getElementById("management-fields"),
  managementForm: document.getElementById("management-form")
};

const interactiveControls = {
  openSelectShell: null
};

setupAuthTabs();
setupNavigation();
setupAuthForms();
setupExplorer();
setupManagement();
setupManagementFilters();
setupGlobalSearch();
setupActions();
setupInteractiveControls();
window.addEventListener("hashchange", syncRoute);

syncUi();
syncRoute();

if (isAuthenticated()) {
  initializePrivateWorkspace();
}

function parseStoredUser() {
  try {
    return JSON.parse(localStorage.getItem("sportingdata-user") ?? "null");
  } catch {
    return null;
  }
}

function setupInteractiveControls() {
  document.addEventListener("click", handleInteractiveDocumentClick);
  document.addEventListener("keydown", handleInteractiveDocumentKeydown);
  enhanceInteractiveControls(document);
}

function enhanceInteractiveControls(root = document) {
  enhanceCustomSelects(root);
  enhanceDateInputs(root);
}

function enhanceCustomSelects(root = document) {
  root.querySelectorAll("select.stitch-select").forEach((select) => {
    const shell = select.closest(".stitch-control-shell");
    if (!shell) {
      return;
    }

    if (!select.dataset.selectEnhanced) {
      select.dataset.selectEnhanced = "true";
      select.classList.add("stitch-select-native");

      const trigger = document.createElement("button");
      trigger.type = "button";
      trigger.className = "stitch-select-trigger stitch-control-shell__value";
      trigger.setAttribute("aria-haspopup", "listbox");
      trigger.addEventListener("click", (event) => {
        event.preventDefault();
        toggleCustomSelect(shell);
      });
      trigger.addEventListener("keydown", (event) => handleCustomSelectTriggerKeydown(event, shell));

      shell.insertBefore(trigger, shell.querySelector(".stitch-control-shell__icon--end") ?? null);

      const menu = document.createElement("div");
      menu.className = "stitch-select-menu custom-scrollbar is-hidden";
      menu.setAttribute("role", "listbox");
      shell.appendChild(menu);

      select.addEventListener("change", () => syncEnhancedSelect(select));
    }

    syncEnhancedSelect(select);
  });
}

function syncEnhancedSelect(select) {
  const shell = select.closest(".stitch-control-shell");
  const trigger = shell?.querySelector(".stitch-select-trigger");
  const menu = shell?.querySelector(".stitch-select-menu");
  if (!shell || !trigger || !menu) {
    return;
  }

  const selectedOption = select.options[select.selectedIndex] ?? null;
  const fallbackLabel = select.options[0]?.textContent?.trim() || "Selecione";
  const currentLabel = selectedOption?.textContent?.trim() || fallbackLabel;

  trigger.textContent = currentLabel;
  trigger.classList.toggle("is-placeholder", !select.value);
  trigger.disabled = select.disabled;
  trigger.setAttribute("aria-expanded", interactiveControls.openSelectShell === shell ? "true" : "false");

  menu.innerHTML = "";

  Array.from(select.options).forEach((option) => {
    const optionButton = document.createElement("button");
    optionButton.type = "button";
    optionButton.className = "stitch-select-option";
    optionButton.dataset.value = option.value;
    optionButton.setAttribute("role", "option");
    optionButton.setAttribute("aria-selected", String(option.selected));

    if (option.selected) {
      optionButton.classList.add("is-selected");
    }

    if (option.disabled) {
      optionButton.classList.add("is-disabled");
      optionButton.disabled = true;
    }

    const label = document.createElement("span");
    label.className = "stitch-select-option__label";
    label.textContent = option.textContent?.trim() || fallbackLabel;

    const check = document.createElement("span");
    check.className = "material-symbols-outlined stitch-select-option__check";
    check.textContent = "check";

    optionButton.append(label, check);
    optionButton.addEventListener("click", () => {
      if (option.disabled) {
        return;
      }

      if (select.value !== option.value) {
        select.value = option.value;
        select.dispatchEvent(new Event("change", { bubbles: true }));
      }

      closeCustomSelect(shell);
      trigger.focus();
    });

    menu.appendChild(optionButton);
  });
}

function toggleCustomSelect(shell) {
  if (interactiveControls.openSelectShell === shell) {
    closeCustomSelect(shell);
    return;
  }

  openCustomSelect(shell);
}

function openCustomSelect(shell) {
  if (interactiveControls.openSelectShell && interactiveControls.openSelectShell !== shell) {
    closeCustomSelect(interactiveControls.openSelectShell);
  }

  const trigger = shell.querySelector(".stitch-select-trigger");
  const menu = shell.querySelector(".stitch-select-menu");
  if (!trigger || !menu || trigger.disabled) {
    return;
  }

  interactiveControls.openSelectShell = shell;
  shell.classList.add("is-open");
  menu.classList.remove("is-hidden");
  trigger.setAttribute("aria-expanded", "true");

  focusActiveCustomSelectOption(shell);
}

function closeCustomSelect(shell = interactiveControls.openSelectShell) {
  if (!shell) {
    return;
  }

  const trigger = shell.querySelector(".stitch-select-trigger");
  const menu = shell.querySelector(".stitch-select-menu");
  if (menu) {
    menu.classList.add("is-hidden");
  }

  if (trigger) {
    trigger.setAttribute("aria-expanded", "false");
  }

  shell.classList.remove("is-open");

  if (interactiveControls.openSelectShell === shell) {
    interactiveControls.openSelectShell = null;
  }
}

function focusActiveCustomSelectOption(shell) {
  const activeOption = shell.querySelector(".stitch-select-option.is-selected:not(.is-disabled)")
    ?? shell.querySelector(".stitch-select-option:not(.is-disabled)");
  activeOption?.focus();
}

function handleCustomSelectTriggerKeydown(event, shell) {
  if (event.key === "Enter" || event.key === " " || event.key === "ArrowDown") {
    event.preventDefault();
    openCustomSelect(shell);
  }

  if (event.key === "Escape") {
    closeCustomSelect(shell);
  }
}

function handleInteractiveDocumentClick(event) {
  if (!event.target.closest(".stitch-control-shell")) {
    closeCustomSelect();
  }
}

function handleInteractiveDocumentKeydown(event) {
  if (event.key === "Escape") {
    closeCustomSelect();
  }
}

function enhanceDateInputs(root = document) {
  if (typeof flatpickr !== "function") {
    return;
  }

  root.querySelectorAll("input.stitch-date-input").forEach((input) => {
    if (input._flatpickr) {
      return;
    }

    const isDateTime = input.type === "datetime-local";
    flatpickr(input, {
      altInput: true,
      altInputClass: "stitch-date-display stitch-control-shell__value",
      allowInput: false,
      clickOpens: !input.disabled,
      disableMobile: true,
      enableTime: isDateTime,
      time_24hr: true,
      locale: flatpickr.l10ns.pt,
      dateFormat: isDateTime ? "Y-m-d\\TH:i" : "Y-m-d",
      altFormat: isDateTime ? "d/m/Y H:i" : "d/m/Y",
      position: "auto left",
      onReady: (_, __, instance) => {
        if (!instance.altInput) {
          return;
        }

        instance.altInput.placeholder = input.placeholder || (isDateTime ? "Selecione data e hora" : "Selecione data");
        instance.altInput.setAttribute("autocomplete", "off");
      },
      onOpen: (_, __, instance) => {
        instance.altInput?.closest(".stitch-control-shell")?.classList.add("is-open");
      },
      onClose: (_, __, instance) => {
        instance.altInput?.closest(".stitch-control-shell")?.classList.remove("is-open");
      }
    });
  });
}

function setupAuthTabs() {
  document.querySelectorAll("[data-auth-panel]").forEach((button) => {
    button.addEventListener("click", () => {
      document.querySelectorAll("[data-auth-panel]").forEach((item) => item.classList.remove("is-active"));
      document.querySelectorAll(".auth-panel-content").forEach((item) => item.classList.remove("is-active"));

      button.classList.add("is-active");
      document.getElementById(button.dataset.authPanel).classList.add("is-active");
    });
  });
}

function setupNavigation() {
  document.querySelectorAll("[data-route]").forEach((button) => {
    button.addEventListener("click", () => navigate(button.dataset.route));
  });

  document.querySelectorAll("[data-management-route]").forEach((button) => {
    button.addEventListener("click", () => navigate(button.dataset.managementRoute));
  });
}

function setupAuthForms() {
  document.getElementById("login-form").addEventListener("submit", async (event) => {
    event.preventDefault();

    try {
      setStatus("Realizando login...");
      const response = await apiRequest("/api/auth/login", {
        method: "POST",
        body: JSON.stringify({
          email: document.getElementById("login-email").value.trim(),
          password: document.getElementById("login-password").value
        })
      }, false);

      persistSession(response);
      setOutput(response);
      setStatus("Login realizado com sucesso.");
      await initializePrivateWorkspace();
      navigate("dashboard");
    } catch (error) {
      handleError(error);
    }
  });

  document.getElementById("register-form").addEventListener("submit", async (event) => {
    event.preventDefault();

    try {
      setStatus("Criando usuario...");
      const response = await apiRequest("/api/auth/register", {
        method: "POST",
        body: JSON.stringify({
          fullName: document.getElementById("register-name").value.trim(),
          email: document.getElementById("register-email").value.trim(),
          password: document.getElementById("register-password").value,
          role: Number(document.getElementById("register-role").value)
        })
      }, false);

      persistSession(response);
      setOutput(response);
      setStatus("Usuario criado e autenticado.");
      await initializePrivateWorkspace();
      navigate("dashboard");
    } catch (error) {
      handleError(error);
    }
  });
}

function setupExplorer() {
  refs.explorerEntity.addEventListener("change", () => {
    state.explorer.entity = refs.explorerEntity.value;
    state.explorer.items = [];
    renderExplorerFilters();
    renderExplorerResults();
  });

  document.getElementById("explorer-form").addEventListener("submit", async (event) => {
    event.preventDefault();
    await runExplorer();
  });
}

function setupManagement() {
  refs.managementForm.addEventListener("submit", async (event) => {
    event.preventDefault();

    try {
      ensureAdmin();

      const entity = state.management.entity;
      const config = ENTITY_CONFIG[entity];
      const payload = normalizeManagementPayload(entity, collectFormData(refs.managementForm, config.fields));
      const isEditing = Boolean(state.management.editingId);
      const endpoint = isEditing
        ? `${config.path}/${state.management.editingId}`
        : config.path;

      setStatus(`${isEditing ? "Atualizando" : "Criando"} ${config.singular}...`);

      const data = await apiRequest(endpoint, {
        method: isEditing ? "PUT" : "POST",
        body: JSON.stringify(payload)
      });

      setOutput(data);
      setStatus(`Registro de ${config.singular} salvo com sucesso.`);
      resetManagementForm();
      closeManagementModal();
      await refreshLookups();
      await refreshDashboard();
      await loadManagementItems(entity);
    } catch (error) {
      handleError(error);
    }
  });

  document.getElementById("btn-cancel-management").addEventListener("click", () => {
    resetManagementForm();
    closeManagementModal();
    setStatus("Edicao cancelada.");
  });

  document.getElementById("btn-close-management-modal").addEventListener("click", () => {
    closeManagementModal();
  });

  refs.managementModal.addEventListener("click", (event) => {
    if (event.target === refs.managementModal) {
      closeManagementModal();
    }
  });

  document.querySelectorAll("[data-open-management-create]").forEach((button) => {
    button.addEventListener("click", () => {
      const entity = button.dataset.openManagementCreate;
      state.management.entity = entity;
      resetManagementForm();
      openManagementModal();
      setStatus(`Criando nova ${ENTITY_CONFIG[entity].singular}.`);
    });
  });

  document.querySelectorAll("[data-refresh-management]").forEach((button) => {
    button.addEventListener("click", async () => {
      const entity = button.dataset.refreshManagement;
      await guardedAction(async () => {
        await refreshLookups();
        await loadManagementItems(entity);
        setStatus(`Lista de ${ENTITY_CONFIG[entity].label.toLowerCase()} atualizada.`);
      }, false);
    });
  });

  document.querySelectorAll("[data-management-results]").forEach((container) => {
    container.addEventListener("click", async (event) => {
      const target = event.target.closest("button");
      if (!target) {
        return;
      }

      const entity = container.dataset.managementResults;
      state.management.entity = entity;

      if (target.dataset.editId) {
        const item = state.management.items.find((entry) => String(entry.id) === target.dataset.editId);
        if (item) {
          fillManagementForm(entity, item);
        }
        return;
      }

      if (target.dataset.archiveId) {
        const itemId = target.dataset.archiveId;
        const config = ENTITY_CONFIG[entity];
        const confirmed = window.confirm(`Deseja arquivar esta ${config.singular}?`);

        if (!confirmed) {
          return;
        }

        await guardedAction(async () => {
          setStatus(`Arquivando ${config.singular}...`);
          const data = await apiRequest(`${config.path}/${itemId}`, { method: "DELETE" });
          setOutput(data ?? { status: 204, detail: "Registro arquivado." });
          resetManagementForm();
          closeManagementModal();
          await refreshLookups();
          await refreshDashboard();
          await loadManagementItems(entity);
          setStatus(`${capitalize(config.singular)} arquivada com sucesso.`);
        }, false);
      }
    });
  });
}

function setupManagementFilters() {
  const bindings = [
    [refs.teamsSearch, "input", () => renderManagementResults("teams")],
    [refs.teamsSort, "change", () => renderManagementResults("teams")],
    [refs.playersSearch, "input", () => renderManagementResults("players")],
    [refs.playersTeamFilter, "change", () => renderManagementResults("players")],
    [refs.matchesFrom, "change", () => renderManagementResults("matches")],
    [refs.matchesTo, "change", () => renderManagementResults("matches")],
    [refs.matchesTeamFilter, "change", () => renderManagementResults("matches")],
    [refs.metricsTeamFilter, "change", () => renderManagementResults("metrics")],
    [refs.metricsPlayerFilter, "change", () => renderManagementResults("metrics")],
    [refs.metricsMatchFilter, "change", () => renderManagementResults("metrics")],
    [refs.metricsNameFilter, "input", () => renderManagementResults("metrics")]
  ];

  bindings.forEach(([element, eventName, handler]) => {
    if (element) {
      element.addEventListener(eventName, handler);
    }
  });
}

function setupGlobalSearch() {
  refs.globalSearch.addEventListener("input", () => {
    if (state.route === "dashboard") {
      renderDashboardPreview();
      return;
    }

    if (state.route === "explorer") {
      renderExplorerResults();
      return;
    }

    if (ROUTES[state.route]?.entity) {
      renderManagementResults(ROUTES[state.route].entity);
    }
  });
}

function setupActions() {
  document.getElementById("btn-refresh-dashboard").addEventListener("click", () => {
    guardedAction(() => refreshDashboard(), false);
  });

  document.getElementById("btn-go-explorer").addEventListener("click", () => navigate("explorer"));
  document.getElementById("btn-go-imports").addEventListener("click", () => navigate("imports"));

  document.getElementById("btn-run-explorer").addEventListener("click", async () => {
    await runExplorer();
  });

  document.getElementById("btn-import-sample").addEventListener("click", async () => {
    await guardedAction(async () => {
      ensureAdmin();
      setStatus("Importando dados amostrais...");
      const data = await apiRequest("/api/imports/sample", { method: "POST" });
      setOutput(data);
      await refreshLookups();
      await refreshDashboard();
      if (state.management.entity) {
        await loadManagementItems(state.management.entity);
      }
      setStatus("Importacao amostral concluida.");
    }, false);
  });

  document.getElementById("btn-import-real").addEventListener("click", async () => {
    await guardedAction(async () => {
      ensureAdmin();
      setStatus("Importando dados reais...");
      const data = await apiRequest("/api/imports/real", { method: "POST" });
      setOutput(data);
      await refreshLookups();
      await refreshDashboard();
      if (state.management.entity) {
        await loadManagementItems(state.management.entity);
      }
      setStatus("Importacao real concluida.");
    }, false);
  });

  document.getElementById("btn-logout").addEventListener("click", () => {
    clearSession();
    navigate("dashboard");
  });
}

function syncUi() {
  const authenticated = isAuthenticated();

  refs.authView.classList.toggle("is-hidden", authenticated);
  refs.workspaceView.classList.toggle("is-hidden", !authenticated);

  if (!authenticated) {
    refs.sessionUser.textContent = "Nao autenticado";
    refs.sessionEmail.textContent = "Sem usuario";
    refs.sessionRole.textContent = "Sem perfil";
    refs.sessionAccess.textContent = "Sem acesso definido";
    refs.sessionMode.textContent = "Sem modo";
    refs.permissionSummary.textContent = "Faça login para consultar dados ou acessar a administração.";
    refs.tokenPreview.textContent = "Token indisponivel";
    refs.globalSearch.value = "";
    document.querySelectorAll("[data-admin-only]").forEach((element) => element.classList.add("is-hidden"));
    return;
  }

  const admin = isAdmin();
  refs.sessionUser.textContent = state.user.fullName;
  refs.sessionEmail.textContent = state.user.email;
  refs.sessionRole.textContent = toRoleLabel(state.user.role);
  refs.sessionMode.textContent = admin ? "Administrador" : "Somente leitura";
  refs.sessionAccess.textContent = admin
    ? "Pode consultar, importar e administrar registros."
    : "Pode consultar dados, mas nao pode alterar registros.";
  refs.permissionSummary.textContent = admin
    ? "Seu perfil pode acessar exploracao, importacao e rotas administrativas protegidas."
    : "Seu perfil navega apenas pelas rotas de leitura. Acoes administrativas ficam ocultas e protegidas na API.";
  refs.tokenPreview.textContent = state.token ? `${state.token.slice(0, 56)}...` : "Token indisponivel";

  document.querySelectorAll("[data-admin-only]").forEach((element) => {
    element.classList.toggle("is-hidden", !admin);
  });
}

function syncRoute() {
  const desiredRoute = getRouteFromHash();
  const nextRoute = getAllowedRoute(desiredRoute);
  const routeConfig = ROUTES[nextRoute];

  state.route = nextRoute;
  refs.screenTitle.textContent = routeConfig.title;
  refs.screenDescription.textContent = routeConfig.description;

  document.querySelectorAll(".nav-button").forEach((button) => {
    button.classList.toggle("is-active", button.dataset.route === nextRoute);
  });

  document.querySelectorAll("[data-management-route]").forEach((button) => {
    button.classList.toggle("is-active", button.dataset.managementRoute === nextRoute);
  });

  document.querySelectorAll(".screen").forEach((screen) => {
    screen.classList.toggle("is-active", screen.id === routeConfig.screenId);
  });

  if (routeConfig.entity) {
    if (state.management.entity !== routeConfig.entity) {
      state.management.items = [];
      state.management.editingId = null;
      closeManagementModal();
    }

    state.management.entity = routeConfig.entity;
    renderManagementScreen(routeConfig.entity);

    if (isAuthenticated() && isAdmin()) {
      loadManagementItems(routeConfig.entity).catch(handleError);
    }
  } else {
    closeManagementModal();
  }

  if (routeConfig.screenId === "explorer-screen") {
    renderExplorerFilters();
  }

  if (desiredRoute !== nextRoute && location.hash !== `#${nextRoute}`) {
    location.hash = `#${nextRoute}`;
    return;
  }
}

function getRouteFromHash() {
  const route = (location.hash || "#dashboard").replace(/^#/, "");
  return ROUTES[route] ? route : "dashboard";
}

function getAllowedRoute(route) {
  const routeConfig = ROUTES[route];
  if (!routeConfig) {
    return "dashboard";
  }

  if (!isAuthenticated()) {
    return "dashboard";
  }

  if (routeConfig.adminOnly && !isAdmin()) {
    setStatus("Seu perfil nao pode acessar esta area administrativa.", true);
    return "dashboard";
  }

  return route;
}

function navigate(route) {
  location.hash = `#${route}`;
}

async function initializePrivateWorkspace() {
  syncUi();
  await Promise.all([refreshDashboard(), refreshLookups()]);
  renderExplorerFilters();
  syncRoute();
}

function persistSession(authResponse) {
  state.token = authResponse.token;
  state.user = {
    fullName: authResponse.fullName,
    email: authResponse.email,
    role: authResponse.role
  };

  localStorage.setItem("sportingdata-token", state.token);
  localStorage.setItem("sportingdata-user", JSON.stringify(state.user));
  syncUi();
}

function clearSession() {
  state.token = "";
  state.user = null;
  state.dashboard = { teams: 0, players: 0, matches: 0, metrics: 0 };
  state.lookups = { teams: [], players: [], matches: [], metrics: [] };
  state.explorer = { entity: "teams", items: [] };
  state.management = { entity: "teams", editingId: null, items: [] };

  localStorage.removeItem("sportingdata-token");
  localStorage.removeItem("sportingdata-user");

  refs.statTeams.textContent = "0";
  refs.statPlayers.textContent = "0";
  refs.statMatches.textContent = "0";
  refs.statMetrics.textContent = "0";
  refs.globalSearch.value = "";
  refs.dashboardPreview.className = "table-host empty-state";
  refs.dashboardPreview.textContent = "Latest matches will appear here after authentication.";
  refs.dashboardActivity.innerHTML = `
    <div class="activity-item">
      <div class="activity-icon">
        <span class="material-symbols-outlined text-primary text-sm">monitoring</span>
      </div>
      <div class="activity-copy">
        <strong>Recent activity will appear here</strong>
        <span>awaiting authentication</span>
      </div>
    </div>
  `;
  refs.explorerResults.className = "table-host empty-state";
  refs.explorerResults.textContent = "Choose an entity and apply filters to query the API.";
  refs.explorerCount.textContent = "0 itens";
  ["teams", "players", "matches", "metrics"].forEach((entity) => {
    const viewRefs = getManagementViewRefs(entity);
    viewRefs.summary.innerHTML = "";
    viewRefs.results.className = "table-host empty-state";
    viewRefs.results.textContent = "A lista administrativa aparecera aqui.";
    viewRefs.count.textContent = "0 itens";
  });
  refs.managementFields.innerHTML = "";
  resetManagementForm();
  closeManagementModal();
  setStatus("Sessao encerrada.");
  setOutput("Sessao limpa.");
  syncUi();
}

async function apiRequest(path, options = {}, requiresAuth = true) {
  const headers = {
    ...(options.body ? { "Content-Type": "application/json" } : {}),
    ...(options.headers ?? {})
  };

  if (requiresAuth && state.token) {
    headers.Authorization = `Bearer ${state.token}`;
  }

  const response = await fetch(path, {
    ...options,
    headers
  });

  const text = await response.text();
  let data = null;

  if (text) {
    try {
      data = JSON.parse(text);
    } catch {
      data = { detail: text };
    }
  }

  if (!response.ok) {
    const fallbackMessage = response.status === 403
      ? "Seu perfil nao tem permissao para executar esta acao."
      : response.status === 401
        ? "Sua sessao expirou ou as credenciais sao invalidas."
        : `Falha na requisicao (${response.status})`;
    const error = new Error(data?.detail ?? fallbackMessage);
    error.status = response.status;
    error.payload = data;
    throw error;
  }

  return data;
}

async function refreshDashboard() {
  ensureAuthenticated();

  setStatus("Atualizando painel...");
  const [teams, players, matches, metrics] = await Promise.all([
    apiRequest("/api/teams"),
    apiRequest("/api/players"),
    apiRequest("/api/matches"),
    apiRequest("/api/metrics")
  ]);

  state.dashboard = {
    teams: Array.isArray(teams) ? teams.length : 0,
    players: Array.isArray(players) ? players.length : 0,
    matches: Array.isArray(matches) ? matches.length : 0,
    metrics: Array.isArray(metrics) ? metrics.length : 0
  };
  state.lookups.teams = Array.isArray(teams) ? teams : state.lookups.teams;
  state.lookups.players = Array.isArray(players) ? players : state.lookups.players;
  state.lookups.matches = Array.isArray(matches) ? matches : state.lookups.matches;
  state.lookups.metrics = Array.isArray(metrics) ? metrics : state.lookups.metrics;

  refs.statTeams.textContent = String(state.dashboard.teams);
  refs.statPlayers.textContent = String(state.dashboard.players);
  refs.statMatches.textContent = String(state.dashboard.matches);
  refs.statMetrics.textContent = String(state.dashboard.metrics);
  renderDashboardPreview();
  renderDashboardActivity();
  setStatus("Painel atualizado.");
}

async function refreshLookups() {
  ensureAuthenticated();

  const [teams, players, matches, metrics] = await Promise.all([
    apiRequest("/api/teams"),
    apiRequest("/api/players"),
    apiRequest("/api/matches"),
    apiRequest("/api/metrics")
  ]);

  state.lookups.teams = Array.isArray(teams) ? teams : [];
  state.lookups.players = Array.isArray(players) ? players : [];
  state.lookups.matches = Array.isArray(matches) ? matches : [];
  state.lookups.metrics = Array.isArray(metrics) ? metrics : [];

  populateManagementFilterOptions();
  renderDashboardPreview();
  renderDashboardActivity();
  renderExplorerFilters();

  if (ROUTES[state.route]?.entity) {
    renderManagementScreen(ROUTES[state.route].entity);
  }
}

async function runExplorer() {
  await guardedAction(async () => {
    const entity = refs.explorerEntity.value;
    const params = buildQueryParams(EXPLORER_FILTERS[entity], refs.explorerFilters);
    const path = buildCollectionPath(entity, params);

    state.explorer.entity = entity;
    setStatus(`Consultando ${ENTITY_CONFIG[entity]?.label?.toLowerCase() ?? entity}...`);
    const data = await apiRequest(path);
    state.explorer.items = Array.isArray(data) ? data : [];

    renderExplorerResults();
    setOutput(data);
    setStatus("Consulta concluida.");
  }, false);
}

function renderExplorerFilters() {
  const entity = refs.explorerEntity.value || state.explorer.entity;
  state.explorer.entity = entity;
  refs.explorerEntity.value = entity;
  refs.explorerFilters.innerHTML = renderFieldGroup(EXPLORER_FILTERS[entity], {});
  syncEnhancedSelect(refs.explorerEntity);
  enhanceInteractiveControls(refs.explorerFilters);
}

function renderManagementScreen(entity) {
  const config = ENTITY_CONFIG[entity];
  const ui = getManagementUiMeta(entity);

  refs.managementFormTitle.textContent = ui.formTitle;
  refs.managementFields.innerHTML = renderFieldGroup(config.fields, {});
  refs.managementFormMode.textContent = state.management.editingId ? "Edit" : "Create";
  enhanceInteractiveControls(refs.managementFields);
  renderManagementSummary(entity);
  renderManagementResults(entity);
  bindManagementFieldBehavior(entity);
}

function bindManagementFieldBehavior(entity) {
  if (entity !== "metrics") {
    return;
  }

  const scopeSelect = refs.managementForm.querySelector('[name="scope"]');
  if (!scopeSelect) {
    return;
  }

  const syncScopeFields = () => {
    const selectedScope = Number(scopeSelect.value);
    refs.managementForm.querySelectorAll("[data-scope-visibility]").forEach((wrapper) => {
      const visibility = wrapper.dataset.scopeVisibility
        .split(",")
        .map((value) => Number(value));
      wrapper.classList.toggle("is-hidden", !visibility.includes(selectedScope));
    });
  };

  scopeSelect.addEventListener("change", syncScopeFields);
  syncScopeFields();
}

async function loadManagementItems(entity) {
  ensureAdmin();
  const config = ENTITY_CONFIG[entity];
  setStatus(`Carregando ${config.label.toLowerCase()}...`);

  const data = await apiRequest(config.path);
  state.management.items = Array.isArray(data) ? data : [];
  renderManagementSummary(entity);
  renderManagementResults(entity);
  setOutput(data);
  setStatus(`${config.label} carregadas com sucesso.`);
}

function fillManagementForm(entity, item) {
  const config = ENTITY_CONFIG[entity];
  const ui = getManagementUiMeta(entity);
  state.management.editingId = item.id;
  refs.managementFormMode.textContent = "Edit";
  refs.managementFields.innerHTML = renderFieldGroup(ENTITY_CONFIG[entity].fields, item);
  refs.managementFormTitle.textContent = ui.editTitle;
  enhanceInteractiveControls(refs.managementFields);
  bindManagementFieldBehavior(entity);
  openManagementModal();
  setStatus(`Editando ${config.singular}.`);
}

function resetManagementForm() {
  const entity = state.management.entity;
  const config = ENTITY_CONFIG[entity];
  const ui = getManagementUiMeta(entity);

  state.management.editingId = null;
  refs.managementForm.reset();
  refs.managementFormTitle.textContent = ui.formTitle;
  refs.managementFormMode.textContent = "Create";
  refs.managementFields.innerHTML = renderFieldGroup(config.fields, {});
  enhanceInteractiveControls(refs.managementFields);
  bindManagementFieldBehavior(entity);
}

function renderFieldGroup(fields, values) {
  return fields.map((field) => renderField(field, values[field.name])).join("");
}

function renderField(field, value) {
  const currentValue = value ?? getDefaultValue(field);
  const scopeVisibility = field.scopeVisibility ? field.scopeVisibility.join(",") : "";
  const visibilityAttribute = scopeVisibility ? ` data-scope-visibility="${scopeVisibility}"` : "";
  const requiredAttribute = field.required ? " required" : "";
  const placeholder = field.placeholder ? ` placeholder="${escapeHtml(field.placeholder)}"` : "";
  const min = field.min !== undefined ? ` min="${field.min}"` : "";
  const max = field.max !== undefined ? ` max="${field.max}"` : "";
  const maxLength = field.maxLength !== undefined ? ` maxlength="${field.maxLength}"` : "";

  if (field.type === "select") {
    const options = getSelectOptions(field);
    return `
      <label class="field-wrapper"${visibilityAttribute}>
        ${field.label}
        <span class="stitch-control-shell">
          <span class="material-symbols-outlined stitch-control-shell__icon">unfold_more</span>
          <select class="stitch-select stitch-control-shell__value" name="${field.name}"${requiredAttribute}>
            <option value="">Selecione</option>
            ${options.map((option) => `
              <option value="${escapeHtml(String(option.value))}"${String(option.value) === String(currentValue ?? "") ? " selected" : ""}>
                ${escapeHtml(option.label)}
              </option>
            `).join("")}
          </select>
          <span class="material-symbols-outlined stitch-control-shell__icon stitch-control-shell__icon--end">expand_more</span>
        </span>
      </label>
    `;
  }

  if (field.type === "date" || field.type === "datetime-local") {
    return `
      <label class="field-wrapper"${visibilityAttribute}>
        ${field.label}
        <span class="stitch-control-shell">
          <span class="material-symbols-outlined stitch-control-shell__icon">${field.type === "date" ? "calendar_today" : "event"}</span>
          <input
            class="stitch-date-input stitch-control-shell__value"
            type="${field.type}"
            name="${field.name}"
            value="${escapeHtml(String(formatInputValue(field, currentValue) ?? ""))}"
            ${requiredAttribute}
            ${min}
            ${max}
            ${placeholder}
          >
        </span>
      </label>
    `;
  }

  return `
    <label class="field-wrapper"${visibilityAttribute}>
      ${field.label}
      <input
        class="stitch-input"
        type="${field.type === "decimal" ? "number" : field.type}"
        name="${field.name}"
        value="${escapeHtml(String(formatInputValue(field, currentValue) ?? ""))}"
        ${field.type === "decimal" ? 'step="0.01"' : ""}
        ${requiredAttribute}
        ${min}
        ${max}
        ${maxLength}
        ${placeholder}
      >
    </label>
  `;
}

function getSelectOptions(field) {
  if (field.options) {
    return field.options;
  }

  if (field.source === "teams") {
    return state.lookups.teams.map((team) => ({
      value: team.id,
      label: `${team.name} (${team.shortCode})`
    }));
  }

  if (field.source === "players") {
    return state.lookups.players.map((player) => ({
      value: player.id,
      label: `${player.fullName} - ${player.teamName}`
    }));
  }

  if (field.source === "matches") {
    return state.lookups.matches.map((match) => ({
      value: match.id,
      label: `${match.homeTeamName} x ${match.awayTeamName} - ${formatDate(match.matchDateUtc)}`
    }));
  }

  return [];
}

function collectFormData(form, fields) {
  const payload = {};

  fields.forEach((field) => {
    const input = form.elements.namedItem(field.name);
    if (!input) {
      return;
    }

    const rawValue = input.value?.trim?.() ?? input.value ?? "";
    if (rawValue === "") {
      payload[field.name] = null;
      return;
    }

    switch (field.type) {
      case "number":
        payload[field.name] = Number(rawValue);
        break;
      case "decimal":
        payload[field.name] = Number(rawValue);
        break;
      case "select":
        payload[field.name] = shouldParseSelectAsNumber(field, rawValue) ? Number(rawValue) : rawValue;
        break;
      case "datetime-local":
        payload[field.name] = new Date(rawValue).toISOString();
        break;
      default:
        payload[field.name] = rawValue;
        break;
    }
  });

  return payload;
}

function normalizeManagementPayload(entity, payload) {
  if (entity === "teams") {
    return {
      ...payload,
      name: payload.name?.trim(),
      shortCode: payload.shortCode?.trim()?.toUpperCase(),
      country: payload.country?.trim(),
      coachName: payload.coachName?.trim()
    };
  }

  if (entity === "players") {
    return {
      ...payload,
      fullName: payload.fullName?.trim(),
      position: payload.position?.trim()
    };
  }

  if (entity === "matches") {
    if (payload.homeTeamId === payload.awayTeamId) {
      throw new Error("Mandante e visitante nao podem ser o mesmo time.");
    }

    return {
      ...payload,
      competition: payload.competition?.trim(),
      venue: payload.venue?.trim()
    };
  }

  if (entity === "metrics") {
    const normalized = {
      ...payload,
      scope: Number(payload.scope),
      name: payload.name?.trim(),
      unit: payload.unit?.trim(),
      playerId: null,
      teamId: null,
      matchId: null
    };

    if (normalized.scope === 1) {
      if (!payload.playerId) {
        throw new Error("Selecione um jogador para metricas de jogador.");
      }
      normalized.playerId = payload.playerId;
    }

    if (normalized.scope === 2) {
      if (!payload.teamId) {
        throw new Error("Selecione uma equipe para metricas de equipe.");
      }
      normalized.teamId = payload.teamId;
    }

    if (normalized.scope === 3) {
      if (!payload.matchId) {
        throw new Error("Selecione uma partida para metricas de partida.");
      }
      normalized.matchId = payload.matchId;
    }

    return normalized;
  }

  return payload;
}

function shouldParseSelectAsNumber(field, rawValue) {
  if (field.source) {
    return true;
  }

  if (field.options?.length) {
    return field.options.every((option) => /^-?\d+(\.\d+)?$/.test(String(option.value)));
  }

  return /^-?\d+(\.\d+)?$/.test(String(rawValue));
}

function buildQueryParams(filters, container) {
  const params = new URLSearchParams();

  filters.forEach((filter) => {
    const input = container.querySelector(`[name="${filter.name}"]`);
    if (!input || !input.value) {
      return;
    }

    if (filter.type === "date") {
      params.set(filter.queryName, new Date(input.value).toISOString());
      return;
    }

    params.set(filter.queryName, input.value);
  });

  return params;
}

function buildCollectionPath(entity, params) {
  const path = ENTITY_CONFIG[entity].path;
  const queryString = params.toString();
  return queryString ? `${path}?${queryString}` : path;
}

function renderDashboardPreview() {
  if (!refs.dashboardPreview) {
    return;
  }

  const matches = [...state.lookups.matches]
    .filter((match) => matchesEntityQuery("matches", match, refs.globalSearch.value))
    .sort((left, right) => toTimestamp(right.matchDateUtc) - toTimestamp(left.matchDateUtc))
    .slice(0, 5);

  if (!matches.length) {
    refs.dashboardPreview.className = "table-host empty-state";
    refs.dashboardPreview.textContent = "As ultimas partidas aparecerao aqui depois da autenticacao.";
    return;
  }

  refs.dashboardPreview.className = "";
  refs.dashboardPreview.innerHTML = `
    <div class="dashboard-feed-shell">
      <div class="dashboard-feed-scroll">
        <table class="dashboard-feed-table">
          <thead>
            <tr>
              <th>Match ID</th>
              <th>Home vs Away</th>
              <th class="align-right">Placar</th>
              <th>Status</th>
            </tr>
          </thead>
          <tbody>
            ${matches.map((match) => {
              const status = getMatchStatusMeta(match);
              return `
                <tr>
                  <td class="mono-cell">#MT-${escapeHtml(String(match.id ?? "").padStart(4, "0"))}</td>
                  <td>
                    <span class="entity-title">${escapeHtml(`${match.homeTeamName ?? "-"} vs ${match.awayTeamName ?? "-"}`)}</span>
                    <span class="entity-subtitle">${escapeHtml(match.competition ?? formatDateTime(match.matchDateUtc))}</span>
                  </td>
                  <td class="align-right mono-cell">${escapeHtml(getMatchScore(match))}</td>
                  <td>${renderTablePill(status.label, status.tone)}</td>
                </tr>
              `;
            }).join("")}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

function renderDashboardActivity() {
  if (!refs.dashboardActivity) {
    return;
  }

  const latestMatch = [...state.lookups.matches]
    .sort((left, right) => toTimestamp(right.matchDateUtc) - toTimestamp(left.matchDateUtc))[0];

  const activityItems = [
    {
      icon: "groups",
      tone: "text-secondary",
      title: `${state.dashboard.teams} teams loaded into the platform`,
      subtitle: "registry sync"
    },
    {
      icon: "person",
      tone: "text-primary",
      title: `${state.dashboard.players} players available for scouting`,
      subtitle: "roster index"
    },
    latestMatch
      ? {
          icon: "sports_soccer",
          tone: "text-secondary",
          title: `${latestMatch.homeTeamName ?? "-"} x ${latestMatch.awayTeamName ?? "-"}`,
          subtitle: formatDateTime(latestMatch.matchDateUtc)
        }
      : {
          icon: "monitoring",
          tone: "text-on-surface-variant",
          title: "No recent matches synced",
          subtitle: "match feed"
        }
  ];

  refs.dashboardActivity.className = "activity-list";
  refs.dashboardActivity.innerHTML = activityItems.map((item) => `
    <div class="activity-item">
      <div class="activity-icon">
        <span class="material-symbols-outlined text-sm" style="color:${item.tone === "text-secondary" ? "#4ae176" : item.tone === "text-primary" ? "#bec6e0" : "#c6c6cd"}">${item.icon}</span>
      </div>
      <div class="activity-copy">
        <strong>${escapeHtml(item.title)}</strong>
        <span>${escapeHtml(item.subtitle)}</span>
      </div>
    </div>
  `).join("");
}

function renderExplorerResults() {
  const entity = state.explorer.entity;
  const filteredItems = state.explorer.items.filter((item) => matchesEntityQuery(entity, item, refs.globalSearch.value));
  refs.explorerTitle.textContent = ENTITY_CONFIG[entity]?.label ?? "Resultados";
  refs.explorerCount.textContent = `${filteredItems.length} itens`;

  if (!filteredItems.length) {
    refs.explorerResults.className = "table-host empty-state";
    refs.explorerResults.textContent = "No records found with the applied filters.";
    return;
  }

  refs.explorerResults.className = "table-host";
  refs.explorerResults.innerHTML = renderEntityTable(entity, filteredItems, false);
}

function renderManagementResults(entity = state.management.entity) {
  const config = ENTITY_CONFIG[entity];
  const viewRefs = getManagementViewRefs(entity);
  const filteredItems = getFilteredManagementItems(entity);

  viewRefs.count.textContent = `${filteredItems.length} itens`;

  if (!filteredItems.length) {
    viewRefs.results.className = "table-host empty-state";
    viewRefs.results.textContent = `No records found in ${config.label.toLowerCase()}.`;
    return;
  }

  viewRefs.results.className = "table-host";
  viewRefs.results.innerHTML = renderEntityTable(entity, filteredItems, true);
}

function renderManagementSummary(entity) {
  const viewRefs = getManagementViewRefs(entity);
  const cards = getManagementSummaryCards(entity);
  viewRefs.summary.innerHTML = cards.map((card) => renderSummaryCard(card)).join("");
}

function renderEntityTable(entity, items, showActions) {
  if (entity === "teams") {
    return renderTeamsTable(items, showActions);
  }

  if (entity === "players") {
    return renderPlayersTable(items, showActions);
  }

  if (entity === "matches") {
    return renderMatchesTable(items, showActions);
  }

  if (entity === "metrics") {
    return renderMetricsTable(items, showActions);
  }

  const columns = getTableColumns(entity, showActions);

  return `
    <div class="data-table-shell">
      <div class="data-table-scroll">
        <table class="data-table">
          <thead>
            <tr>
              ${columns.map((column) => `<th class="${escapeHtml(column.className ?? "")}">${escapeHtml(column.label)}</th>`).join("")}
            </tr>
          </thead>
          <tbody>
            ${items.map((item) => `
              <tr>
                ${columns.map((column) => `<td class="${escapeHtml(column.className ?? "")}">${column.render(item)}</td>`).join("")}
              </tr>
            `).join("")}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

function renderSummaryCard(card) {
  const helperStyle = card.className?.includes("secondary")
    ? "color:#4ae176;"
    : "color:#c6c6cd;";
  const progress = typeof card.value === "number"
    ? Math.max(12, Math.min(100, Math.round(Math.abs(card.value))))
    : String(card.value).toLowerCase() === "live"
      ? 100
      : 68;

  return `
    <article class="summary-card">
      <span class="summary-label">${escapeHtml(card.label)}</span>
      <div class="summary-value-row">
        <span class="summary-value">${escapeHtml(String(card.value))}</span>
        <span class="summary-helper" style="${helperStyle}">${escapeHtml(card.helper)}</span>
      </div>
      <div class="summary-progress">
        <span style="width:${progress}%"></span>
      </div>
    </article>
  `;
}

function renderTeamsTable(items, showActions) {
  return `
    <div class="management-table-shell">
      <div class="management-table-scroll">
        <table class="management-table">
          <thead>
            <tr>
              <th>Team</th>
              <th>Status</th>
              <th class="align-right">Players</th>
              <th class="align-right">Win Rate</th>
              <th class="align-right">XP Index</th>
              ${showActions ? "<th class=\"align-center\">Actions</th>" : ""}
            </tr>
          </thead>
          <tbody>
            ${items.map((item) => {
              const playerCount = getTeamPlayerCount(item.id);
              const status = getTeamStatusMeta(item);
              const fallbackInitials = getInitials(item.shortCode || item.name || "SD");
              return `
                <tr>
                  <td>
                    <div class="team-cell">
                      <div class="team-avatar">
                        <span class="team-avatar__fallback">${escapeHtml(fallbackInitials)}</span>
                        ${item.crestUrl ? `
                          <img
                            class="team-crest"
                            src="${escapeHtml(item.crestUrl)}"
                            alt="${escapeHtml(`Escudo do ${item.name ?? "time"}`)}"
                            loading="lazy"
                            referrerpolicy="no-referrer"
                            onerror="this.remove()"
                          >
                        ` : ""}
                      </div>
                      <div>
                        <span class="entity-title">${escapeHtml(item.name ?? "-")}</span>
                        <span class="entity-subtitle">${escapeHtml(`Country: ${item.country ?? "-"} | Coach: ${item.coachName ?? "-"}`)}</span>
                      </div>
                    </div>
                  </td>
                  <td>${renderTablePill(status.label, status.tone)}</td>
                  <td class="align-right mono-cell">${escapeHtml(String(playerCount))}</td>
                  <td class="align-right mono-cell">${escapeHtml(`${getTeamWinRate(item.id)}%`)}</td>
                  <td class="align-right mono-cell">${escapeHtml(String(getTeamPerformanceIndex(item.id)))}</td>
                  ${showActions ? `<td class="align-center">${renderTableActions(item)}</td>` : ""}
                </tr>
              `;
            }).join("")}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

function renderPlayersTable(items, showActions) {
  return `
    <div class="management-table-shell">
      <div class="management-table-scroll">
        <table class="management-table">
          <thead>
            <tr>
              <th>Player Name</th>
              <th>Team</th>
              <th>Position</th>
              <th class="align-right">Age</th>
              <th>Status</th>
              ${showActions ? "<th class=\"align-right\">Actions</th>" : ""}
            </tr>
          </thead>
          <tbody>
            ${items.map((item) => {
              const status = getPlayerStatusMeta(item);
              return `
                <tr>
                  <td>
                    <div class="player-cell">
                      <div class="player-avatar">
                        <span class="material-symbols-outlined" style="font-size:16px;">person</span>
                      </div>
                      <span class="entity-title">${escapeHtml(item.fullName ?? "-")}</span>
                    </div>
                  </td>
                  <td><span class="entity-subtitle" style="margin-top:0;">${escapeHtml(item.teamName ?? (resolveTeamName(item.teamId) || "Sem equipe"))}</span></td>
                  <td>${renderTablePill(item.position ?? "-", "default")}</td>
                  <td class="align-right mono-cell">${escapeHtml(String(calculateAge(item.birthDate) ?? "-"))}</td>
                  <td>${renderTablePill(status.label, status.tone)}</td>
                  ${showActions ? `<td class="align-right">${renderTableActions(item)}</td>` : ""}
                </tr>
              `;
            }).join("")}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

function renderMatchesTable(items, showActions) {
  return `
    <div class="management-table-shell">
      <div class="management-table-scroll">
        <table class="management-table">
          <thead>
            <tr>
              <th>Date/Time</th>
              <th>Home Team</th>
              <th>Away Team</th>
              <th class="align-right">Score</th>
              <th>Status</th>
              ${showActions ? "<th class=\"align-right\">Actions</th>" : ""}
            </tr>
          </thead>
          <tbody>
            ${items.map((item) => {
              const status = getMatchStatusMeta(item);
              return `
                <tr>
                  <td class="mono-cell">${escapeHtml(formatDateTime(item.matchDateUtc))}</td>
                  <td><span class="entity-title">${escapeHtml(item.homeTeamName ?? (resolveTeamName(item.homeTeamId) || "-"))}</span></td>
                  <td><span class="entity-title">${escapeHtml(item.awayTeamName ?? (resolveTeamName(item.awayTeamId) || "-"))}</span></td>
                  <td class="align-right mono-cell">${escapeHtml(getMatchScore(item))}</td>
                  <td>${renderTablePill(status.label, status.tone)}</td>
                  ${showActions ? `<td class="align-right">${renderTableActions(item)}</td>` : ""}
                </tr>
              `;
            }).join("")}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

function renderMetricsTable(items, showActions) {
  const rankedItems = [...items].sort((left, right) => Number(right.value ?? 0) - Number(left.value ?? 0));

  return `
    <div class="management-table-shell">
      <div class="management-table-scroll">
        <table class="management-table">
          <thead>
            <tr>
              <th class="align-center">Rk</th>
              <th>Metric</th>
              <th>Reference</th>
              <th>Scope</th>
              <th class="align-right">Value</th>
              <th class="mono-cell">Recorded</th>
              ${showActions ? "<th class=\"align-right\">Actions</th>" : ""}
            </tr>
          </thead>
          <tbody>
            ${rankedItems.map((item, index) => `
              <tr>
                <td class="align-center">
                  <span class="metric-rank">${escapeHtml(String(index + 1))}</span>
                </td>
                <td>
                  <div class="metric-cell">
                    <div>
                      <span class="entity-title">${escapeHtml(item.name ?? "-")}</span>
                      <span class="entity-subtitle">${escapeHtml(`Top performer metric ${index + 1}`)}</span>
                    </div>
                  </div>
                </td>
                <td><span class="entity-subtitle" style="margin-top:0;">${escapeHtml(resolveMetricReference(item))}</span></td>
                <td>${renderTablePill(toMetricScopeLabel(item.scope), "default")}</td>
                <td class="align-right mono-cell">${escapeHtml(formatMetricValue(item))}</td>
                <td class="mono-cell">${escapeHtml(formatDateTime(item.recordedAtUtc))}</td>
                ${showActions ? `<td class="align-right">${renderTableActions(item)}</td>` : ""}
              </tr>
            `).join("")}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

function renderTableActions(item) {
  return `
    <div class="table-actions">
      <button type="button" class="table-action-button" title="Editar" data-edit-id="${escapeHtml(String(item.id))}">
        <span class="material-symbols-outlined">edit</span>
      </button>
      <button type="button" class="table-action-button danger" title="Arquivar" data-archive-id="${escapeHtml(String(item.id))}">
        <span class="material-symbols-outlined">archive</span>
      </button>
    </div>
  `;
}

function getInitials(value) {
  return String(value ?? "")
    .trim()
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase() ?? "")
    .join("") || "SD";
}

function getTeamPlayerCount(teamId) {
  return state.lookups.players.filter((player) => String(player.teamId) === String(teamId)).length;
}

function getTeamMatches(teamId) {
  return state.lookups.matches.filter(
    (match) => String(match.homeTeamId) === String(teamId) || String(match.awayTeamId) === String(teamId)
  );
}

function getTeamCompletedMatches(teamId) {
  return getTeamMatches(teamId)
    .filter((match) => toTimestamp(match.matchDateUtc) <= Date.now())
    .sort((left, right) => toTimestamp(right.matchDateUtc) - toTimestamp(left.matchDateUtc));
}

function getTeamWinRate(teamId) {
  const completedMatches = getTeamCompletedMatches(teamId);
  if (!completedMatches.length) {
    return "0.0";
  }

  const wins = completedMatches.filter((match) => {
    const isHome = String(match.homeTeamId) === String(teamId);
    return isHome ? Number(match.homeScore) > Number(match.awayScore) : Number(match.awayScore) > Number(match.homeScore);
  }).length;

  return ((wins / completedMatches.length) * 100).toFixed(1);
}

function getTeamMetricValue(teamId, metricName) {
  const metric = state.lookups.metrics
    .filter((item) => String(item.teamId) === String(teamId) && String(item.name).toLowerCase() === metricName.toLowerCase())
    .sort((left, right) => toTimestamp(right.recordedAtUtc) - toTimestamp(left.recordedAtUtc))[0];

  return metric ? Number(metric.value) : null;
}

function getTeamRecentFormScore(teamId) {
  const recentMatches = getTeamCompletedMatches(teamId).slice(0, 5);
  if (!recentMatches.length) {
    return 0;
  }

  const pointsEarned = recentMatches.reduce((total, match) => {
    const isHome = String(match.homeTeamId) === String(teamId);
    const teamScore = isHome ? Number(match.homeScore) : Number(match.awayScore);
    const opponentScore = isHome ? Number(match.awayScore) : Number(match.homeScore);

    if (teamScore > opponentScore) {
      return total + 3;
    }

    if (teamScore === opponentScore) {
      return total + 1;
    }

    return total;
  }, 0);

  return (pointsEarned / (recentMatches.length * 3)) * 100;
}

function getLeaguePointsScore(teamId) {
  const leaguePoints = getTeamMetricValue(teamId, "LeaguePoints");
  const maxLeaguePoints = Math.max(
    ...state.lookups.teams
      .map((team) => getTeamMetricValue(team.id, "LeaguePoints"))
      .filter((value) => value !== null),
    1
  );

  if (leaguePoints === null) {
    return 0;
  }

  return (leaguePoints / maxLeaguePoints) * 100;
}

function getTablePositionScore(teamId) {
  const tablePosition = getTeamMetricValue(teamId, "TablePosition");
  const teamsCount = Math.max(state.lookups.teams.length, 1);

  if (!tablePosition) {
    return 0;
  }

  return ((teamsCount - tablePosition + 1) / teamsCount) * 100;
}

function getTeamPerformanceIndex(teamId) {
  const winRate = Number(getTeamWinRate(teamId));
  const leaguePointsScore = getLeaguePointsScore(teamId);
  const tablePositionScore = getTablePositionScore(teamId);
  const recentFormScore = getTeamRecentFormScore(teamId);

  return Math.round(
    (leaguePointsScore * 0.4) +
    (tablePositionScore * 0.25) +
    (winRate * 0.2) +
    (recentFormScore * 0.15)
  );
}

function getTeamStatusMeta(team) {
  const playerCount = getTeamPlayerCount(team.id);
  if (playerCount >= 11) {
    return { label: "Active", tone: "success" };
  }

  if (playerCount > 0) {
    return { label: "Building", tone: "warning" };
  }

  return { label: "Inactive", tone: "default" };
}

function calculateAge(birthDate) {
  if (!birthDate) {
    return null;
  }

  const date = new Date(birthDate);
  if (Number.isNaN(date.getTime())) {
    return null;
  }

  const today = new Date();
  let age = today.getFullYear() - date.getFullYear();
  const monthDelta = today.getMonth() - date.getMonth();
  if (monthDelta < 0 || (monthDelta === 0 && today.getDate() < date.getDate())) {
    age -= 1;
  }

  return age;
}

function getPlayerStatusMeta(player) {
  if (!player.teamId) {
    return { label: "Unassigned", tone: "warning" };
  }

  return { label: "Active", tone: "success" };
}

function getTableColumns(entity, showActions) {
  const columns = [];

  if (entity === "teams") {
    columns.push(
      {
        label: "Equipe",
        render: (item) => renderPrimaryCell(item.name, `Sigla ${item.shortCode ?? "-"}`)
      },
      {
        label: "Pais",
        render: (item) => escapeHtml(item.country ?? "-")
      },
      {
        label: "Tecnico",
        render: (item) => escapeHtml(item.coachName ?? "-")
      }
    );
  }

  if (entity === "players") {
    columns.push(
      {
        label: "Jogador",
        render: (item) => renderPrimaryCell(item.fullName, item.teamName ?? (resolveTeamName(item.teamId) || "Sem equipe"))
      },
      {
        label: "Posicao",
        render: (item) => renderTablePill(item.position ?? "-", "default")
      },
      {
        label: "Camisa",
        className: "align-right mono-cell",
        render: (item) => escapeHtml(String(item.shirtNumber ?? "-"))
      },
      {
        label: "Nascimento",
        className: "mono-cell",
        render: (item) => escapeHtml(formatDate(item.birthDate))
      }
    );
  }

  if (entity === "matches") {
    columns.push(
      {
        label: "Data",
        className: "mono-cell",
        render: (item) => escapeHtml(formatDateTime(item.matchDateUtc))
      },
      {
        label: "Confronto",
        render: (item) => renderPrimaryCell(
          `${item.homeTeamName ?? "-"} x ${item.awayTeamName ?? "-"}`,
          item.competition ?? item.venue ?? "Sem competicao"
        )
      },
      {
        label: "Placar",
        className: "align-right mono-cell",
        render: (item) => escapeHtml(getMatchScore(item))
      },
      {
        label: "Status",
        render: (item) => {
          const status = getMatchStatusMeta(item);
          return renderTablePill(status.label, status.tone);
        }
      }
    );
  }

  if (entity === "metrics") {
    columns.push(
      {
        label: "Metrica",
        render: (item) => renderPrimaryCell(item.name, `Escopo ${toMetricScopeLabel(item.scope)}`)
      },
      {
        label: "Referencia",
        render: (item) => escapeHtml(resolveMetricReference(item))
      },
      {
        label: "Valor",
        className: "align-right mono-cell",
        render: (item) => escapeHtml(formatMetricValue(item))
      },
      {
        label: "Registrado",
        className: "mono-cell",
        render: (item) => escapeHtml(formatDateTime(item.recordedAtUtc))
      }
    );
  }

  if (showActions) {
    columns.push({
      label: "Acoes",
      className: "align-center",
      render: (item) => `
        <div class="table-actions">
          <button type="button" class="table-action-button" title="Editar" data-edit-id="${escapeHtml(String(item.id))}">
            <span class="material-symbols-outlined">edit</span>
          </button>
          <button type="button" class="table-action-button danger" title="Arquivar" data-archive-id="${escapeHtml(String(item.id))}">
            <span class="material-symbols-outlined">archive</span>
          </button>
        </div>
      `
    });
  }

  return columns;
}

function getManagementUiMeta(entity) {
  const metadata = {
    teams: {
      title: "Teams Management",
      description: "Estrutura inspirada na tela de equipes do Stitch para cadastro e operacao administrativa.",
      formTitle: "Edit Team Data",
      editTitle: "Edit Team Data",
      listTitle: "Team Registry"
    },
    players: {
      title: "Players",
      description: "Tela inspirada no Stitch para gerenciar jogadores, vinculos e atributos esportivos.",
      formTitle: "Player Editor",
      editTitle: "Edit Player Data",
      listTitle: "Players Table"
    },
    matches: {
      title: "Matches",
      description: "Tela inspirada no Stitch para gerenciamento de calendario, placar e competicoes.",
      formTitle: "Match Editor",
      editTitle: "Edit Match Data",
      listTitle: "Matches Data Table"
    },
    metrics: {
      title: "Metrics",
      description: "Tela inspirada no Stitch para operar metricas em formato de matriz administrativa.",
      formTitle: "Metric Editor",
      editTitle: "Edit Metric Data",
      listTitle: "Performance Metrics Matrix"
    }
  };

  return metadata[entity] ?? {
    title: `Gestao de ${ENTITY_CONFIG[entity]?.label?.toLowerCase() ?? entity}`,
    description: "Area protegida para criar, editar e arquivar registros.",
    formTitle: "Formulario",
    editTitle: "Editar registro",
    listTitle: "Registros"
  };
}

function getManagementViewRefs(entity) {
  return {
    summary: document.getElementById(`${entity}-summary`),
    count: document.getElementById(`${entity}-count`),
    results: document.getElementById(`${entity}-results`)
  };
}

function populateManagementFilterOptions() {
  populateSelect(
    refs.playersTeamFilter,
    state.lookups.teams.map((team) => ({ value: team.id, label: team.name })),
    "Todas as equipes"
  );

  populateSelect(
    refs.matchesTeamFilter,
    state.lookups.teams.map((team) => ({ value: team.id, label: team.name })),
    "Todas as equipes"
  );

  populateSelect(
    refs.metricsTeamFilter,
    state.lookups.teams.map((team) => ({ value: team.id, label: team.name })),
    "Todas as equipes"
  );

  populateSelect(
    refs.metricsPlayerFilter,
    state.lookups.players.map((player) => ({
      value: player.id,
      label: `${player.fullName} - ${player.teamName ?? (resolveTeamName(player.teamId) || "Sem equipe")}`
    })),
    "Todos os jogadores"
  );

  populateSelect(
    refs.metricsMatchFilter,
    state.lookups.matches.map((match) => ({
      value: match.id,
      label: `${match.homeTeamName ?? "-"} x ${match.awayTeamName ?? "-"}`
    })),
    "Todas as partidas"
  );
}

function populateSelect(select, options, placeholderLabel) {
  if (!select) {
    return;
  }

  const currentValue = select.value;
  select.innerHTML = [
    `<option value="">${escapeHtml(placeholderLabel)}</option>`,
    ...options.map((option) => `<option value="${escapeHtml(String(option.value))}">${escapeHtml(option.label)}</option>`)
  ].join("");

  if (options.some((option) => String(option.value) === currentValue)) {
    select.value = currentValue;
  }

  syncEnhancedSelect(select);
}

function openManagementModal() {
  refs.managementModal.classList.remove("is-hidden");
}

function closeManagementModal() {
  refs.managementModal.classList.add("is-hidden");
}

function getManagementSummaryCards(entity) {
  if (entity === "teams") {
    return [
      { label: "Total Teams", value: state.management.items.length, helper: "registry", className: "text-secondary" },
      { label: "Active Rosters", value: state.lookups.players.length, helper: "players", className: "text-on-surface-variant" },
      { label: "Match Feed", value: state.lookups.matches.length, helper: "linked", className: "text-secondary" },
      { label: "Data Sync", value: "Live", helper: "ready", className: "text-on-surface-variant" }
    ];
  }

  if (entity === "players") {
    const teamsCount = new Set(state.management.items.map((item) => item.teamId).filter(Boolean)).size;
    const avgShirt = state.management.items.length
      ? Math.round(state.management.items.reduce((sum, item) => sum + (Number(item.shirtNumber) || 0), 0) / state.management.items.length)
      : 0;
    return [
      { label: "Players", value: state.management.items.length, helper: "loaded", className: "text-secondary" },
      { label: "Teams", value: teamsCount, helper: "represented", className: "text-on-surface-variant" },
      { label: "Avg Shirt", value: avgShirt, helper: "squad", className: "text-secondary" },
      { label: "Roster Mode", value: "Live", helper: "sync", className: "text-on-surface-variant" }
    ];
  }

  if (entity === "matches") {
    const upcoming = state.management.items.filter((item) => toTimestamp(item.matchDateUtc) > Date.now()).length;
    const finished = state.management.items.filter((item) => item.homeScore !== null && item.homeScore !== undefined && item.awayScore !== null && item.awayScore !== undefined).length;
    const competitions = new Set(state.management.items.map((item) => item.competition).filter(Boolean)).size;
    return [
      { label: "Matches", value: state.management.items.length, helper: "calendar", className: "text-secondary" },
      { label: "Upcoming", value: upcoming, helper: "scheduled", className: "text-on-surface-variant" },
      { label: "Finished", value: finished, helper: "scored", className: "text-secondary" },
      { label: "Competitions", value: competitions, helper: "tracked", className: "text-on-surface-variant" }
    ];
  }

  if (entity === "metrics") {
    const playerScoped = state.management.items.filter((item) => Number(item.scope) === 1).length;
    const teamScoped = state.management.items.filter((item) => Number(item.scope) === 2).length;
    const matchScoped = state.management.items.filter((item) => Number(item.scope) === 3).length;
    return [
      { label: "Metrics", value: state.management.items.length, helper: "registry", className: "text-secondary" },
      { label: "Player Scope", value: playerScoped, helper: "scope 1", className: "text-on-surface-variant" },
      { label: "Team Scope", value: teamScoped, helper: "scope 2", className: "text-secondary" },
      { label: "Match Scope", value: matchScoped, helper: "scope 3", className: "text-on-surface-variant" }
    ];
  }

  return [];
}

function getFilteredManagementItems(entity) {
  const items = [...state.management.items];
  const globalQuery = refs.globalSearch.value;

  if (entity === "teams") {
    const query = refs.teamsSearch.value.trim().toLowerCase();
    const sortMode = refs.teamsSort.value;
    const filtered = (query || globalQuery)
      ? items.filter((item) =>
          matchesEntityQuery("teams", item, query) && matchesEntityQuery("teams", item, globalQuery))
      : items;

    filtered.sort((left, right) => {
      if (sortMode === "name-desc") {
        return String(right.name ?? "").localeCompare(String(left.name ?? ""));
      }

      if (sortMode === "country-asc") {
        return String(left.country ?? "").localeCompare(String(right.country ?? ""));
      }

      return String(left.name ?? "").localeCompare(String(right.name ?? ""));
    });

    return filtered;
  }

  if (entity === "players") {
    const query = refs.playersSearch.value.trim().toLowerCase();
    const teamId = refs.playersTeamFilter.value;
    return items.filter((item) => {
      const matchesQuery = !query || matchesEntityQuery("players", item, query);
      const matchesGlobal = !globalQuery || matchesEntityQuery("players", item, globalQuery);
      const matchesTeam = !teamId || String(item.teamId) === teamId;
      return matchesQuery && matchesGlobal && matchesTeam;
    });
  }

  if (entity === "matches") {
    const from = refs.matchesFrom.value ? toTimestamp(new Date(refs.matchesFrom.value).toISOString()) : null;
    const to = refs.matchesTo.value ? toTimestamp(new Date(refs.matchesTo.value).toISOString()) : null;
    const teamId = refs.matchesTeamFilter.value;
    return items.filter((item) => {
      const timestamp = toTimestamp(item.matchDateUtc);
      const matchesFrom = from === null || timestamp >= from;
      const matchesTo = to === null || timestamp <= to + (24 * 60 * 60 * 1000 - 1);
      const matchesTeam = !teamId || String(item.homeTeamId) === teamId || String(item.awayTeamId) === teamId;
      const matchesGlobal = !globalQuery || matchesEntityQuery("matches", item, globalQuery);
      return matchesFrom && matchesTo && matchesTeam && matchesGlobal;
    });
  }

  if (entity === "metrics") {
    const teamId = refs.metricsTeamFilter.value;
    const playerId = refs.metricsPlayerFilter.value;
    const matchId = refs.metricsMatchFilter.value;
    const metricName = refs.metricsNameFilter.value.trim().toLowerCase();

    return items.filter((item) => {
      const matchesTeam = !teamId || String(item.teamId) === teamId;
      const matchesPlayer = !playerId || String(item.playerId) === playerId;
      const matchesMatch = !matchId || String(item.matchId) === matchId;
      const matchesName = !metricName || String(item.name ?? "").toLowerCase().includes(metricName);
      const matchesGlobal = !globalQuery || matchesEntityQuery("metrics", item, globalQuery);
      return matchesTeam && matchesPlayer && matchesMatch && matchesName && matchesGlobal;
    });
  }

  return items;
}

function matchesEntityQuery(entity, item, query) {
  const normalizedQuery = String(query ?? "").trim().toLowerCase();
  if (!normalizedQuery) {
    return true;
  }

  const values = [];

  if (entity === "teams") {
    values.push(item.name, item.shortCode, item.country, item.coachName);
  }

  if (entity === "players") {
    values.push(item.fullName, item.position, item.teamName, resolveTeamName(item.teamId));
  }

  if (entity === "matches") {
    values.push(
      item.homeTeamName,
      item.awayTeamName,
      item.competition,
      item.venue,
      formatDateTime(item.matchDateUtc),
      getMatchScore(item)
    );
  }

  if (entity === "metrics") {
    values.push(
      item.name,
      item.unit,
      toMetricScopeLabel(item.scope),
      resolveMetricReference(item),
      formatMetricValue(item)
    );
  }

  return values
    .filter(Boolean)
    .some((value) => String(value).toLowerCase().includes(normalizedQuery));
}

function renderPrimaryCell(primary, secondary) {
  return `
    <span class="table-primary">${escapeHtml(primary ?? "-")}</span>
    <span class="table-secondary">${escapeHtml(secondary ?? "-")}</span>
  `;
}

function renderTablePill(label, tone = "default") {
  const toneClass = tone === "success"
    ? " entity-badge--success"
    : tone === "warning"
      ? " entity-badge--warning"
      : tone === "error"
        ? " entity-badge--error"
        : "";

  return `<span class="entity-badge${toneClass}">${escapeHtml(label)}</span>`;
}

function getMatchScore(match) {
  const hasHome = match.homeScore !== null && match.homeScore !== undefined;
  const hasAway = match.awayScore !== null && match.awayScore !== undefined;
  return hasHome && hasAway ? `${match.homeScore} x ${match.awayScore}` : "-";
}

function getMatchStatusMeta(match) {
  const hasHome = match.homeScore !== null && match.homeScore !== undefined;
  const hasAway = match.awayScore !== null && match.awayScore !== undefined;
  if (hasHome && hasAway) {
    return { label: "Completed", tone: "success" };
  }

  const timestamp = toTimestamp(match.matchDateUtc);
  if (timestamp > Date.now()) {
    return { label: "Scheduled", tone: "warning" };
  }

  return { label: "In Progress", tone: "default" };
}

function resolveMetricReference(metric) {
  if (metric.playerId) {
    return resolvePlayerName(metric.playerId) || "Jogador nao encontrado";
  }

  if (metric.teamId) {
    return resolveTeamName(metric.teamId) || "Equipe nao encontrada";
  }

  if (metric.matchId) {
    return resolveMatchLabel(metric.matchId) || "Partida nao encontrada";
  }

  return "Sem referencia";
}

function formatMetricValue(metric) {
  const value = metric.value === null || metric.value === undefined ? "-" : metric.value;
  const unit = metric.unit ? ` ${metric.unit}` : "";
  return `${value}${unit}`;
}

function toTimestamp(value) {
  const date = new Date(value ?? 0);
  return Number.isNaN(date.getTime()) ? 0 : date.getTime();
}

function renderRecordCard(entity, item, showActions) {
  const title = getRecordTitle(entity, item);
  const details = getRecordDetails(entity, item)
    .map(({ label, value }) => `<span><strong>${escapeHtml(label)}:</strong> ${escapeHtml(String(value))}</span>`)
    .join("");

  return `
    <article class="record-card">
      <h4>${escapeHtml(title)}</h4>
      <div class="record-meta">
        ${details || "<span>Sem detalhes adicionais.</span>"}
      </div>
      ${showActions ? `
        <div class="record-actions">
          <button type="button" class="secondary-button small-button" data-edit-id="${escapeHtml(String(item.id))}">Editar</button>
          <button type="button" class="ghost-danger small-button" data-archive-id="${escapeHtml(String(item.id))}">Arquivar</button>
        </div>
      ` : ""}
    </article>
  `;
}

function getRecordTitle(entity, item) {
  if (entity === "teams") {
    return item.name;
  }

  if (entity === "players") {
    return item.fullName;
  }

  if (entity === "matches") {
    return `${item.homeTeamName} x ${item.awayTeamName}`;
  }

  if (entity === "metrics") {
    return `${item.name} - ${item.value} ${item.unit}`;
  }

  return item.id ?? entity;
}

function getRecordDetails(entity, item) {
  if (entity === "teams") {
    return [
      { label: "Sigla", value: item.shortCode },
      { label: "Pais", value: item.country },
      { label: "Tecnico", value: item.coachName }
    ];
  }

  if (entity === "players") {
    return [
      { label: "Posicao", value: item.position },
      { label: "Camisa", value: item.shirtNumber },
      { label: "Equipe", value: item.teamName },
      { label: "Nascimento", value: formatDate(item.birthDate) }
    ];
  }

  if (entity === "matches") {
    return [
      { label: "Competicao", value: item.competition },
      { label: "Data", value: formatDateTime(item.matchDateUtc) },
      { label: "Placar", value: `${item.homeScore} x ${item.awayScore}` },
      { label: "Local", value: item.venue }
    ];
  }

  if (entity === "metrics") {
    return [
      { label: "Escopo", value: toMetricScopeLabel(item.scope) },
      { label: "Jogador", value: resolvePlayerName(item.playerId) || "-" },
      { label: "Equipe", value: resolveTeamName(item.teamId) || "-" },
      { label: "Partida", value: resolveMatchLabel(item.matchId) || "-" },
      { label: "Registrado", value: formatDateTime(item.recordedAtUtc) }
    ];
  }

  return [];
}

function resolveTeamName(teamId) {
  return state.lookups.teams.find((team) => team.id === teamId)?.name ?? "";
}

function resolvePlayerName(playerId) {
  return state.lookups.players.find((player) => player.id === playerId)?.fullName ?? "";
}

function resolveMatchLabel(matchId) {
  const match = state.lookups.matches.find((entry) => entry.id === matchId);
  return match ? `${match.homeTeamName} x ${match.awayTeamName}` : "";
}

function getDefaultValue(field) {
  if (field.name === "scope") {
    return "1";
  }

  if (field.type === "datetime-local") {
    return toDateTimeLocalValue(new Date().toISOString());
  }

  return "";
}

function formatInputValue(field, value) {
  if (value == null) {
    return getDefaultValue(field);
  }

  if (field.type === "datetime-local") {
    return toDateTimeLocalValue(value);
  }

  return value;
}

function toDateTimeLocalValue(value) {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return "";
  }

  const offset = date.getTimezoneOffset();
  const localDate = new Date(date.getTime() - offset * 60000);
  return localDate.toISOString().slice(0, 16);
}

function toRoleLabel(roleValue) {
  const roles = {
    1: "Analista",
    2: "Tecnico",
    3: "Diretoria",
    4: "Administrador"
  };

  return roles[roleValue] ?? "Desconhecido";
}

function toMetricScopeLabel(scope) {
  const labels = {
    1: "Jogador",
    2: "Equipe",
    3: "Partida"
  };

  return labels[scope] ?? String(scope);
}

function isAuthenticated() {
  return Boolean(state.token && state.user);
}

function isAdmin() {
  return state.user?.role === ROLE.ADMINISTRATOR;
}

function ensureAuthenticated() {
  if (!isAuthenticated()) {
    throw new Error("Faca login antes de usar esta tela.");
  }
}

function ensureAdmin() {
  ensureAuthenticated();
  if (!isAdmin()) {
    throw new Error("Seu perfil nao possui acesso administrativo.");
  }
}

async function guardedAction(callback, adminOnly = false) {
  try {
    if (adminOnly) {
      ensureAdmin();
    } else {
      ensureAuthenticated();
    }

    await callback();
  } catch (error) {
    handleError(error);
  }
}

function setStatus(message, isError = false) {
  refs.status.textContent = message;
  refs.status.style.color = isError ? "#fca5a5" : "#cfe0ff";
}

function setOutput(payload) {
  refs.output.textContent = typeof payload === "string"
    ? payload
    : JSON.stringify(payload, null, 2);
}

function handleError(error) {
  const message = error?.message ?? "Ocorreu um erro inesperado.";

  if (error?.status === 401 && isAuthenticated()) {
    clearSession();
    syncRoute();
  }

  setStatus(message, true);
  setOutput(error?.payload ?? { error: message });
}

function formatDate(value) {
  if (!value) {
    return "-";
  }

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return String(value);
  }

  return date.toLocaleDateString("pt-BR");
}

function formatDateTime(value) {
  if (!value) {
    return "-";
  }

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return String(value);
  }

  return date.toLocaleString("pt-BR");
}

function escapeHtml(value) {
  return String(value)
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;")
    .replaceAll("'", "&#39;");
}

function capitalize(value) {
  return value.charAt(0).toUpperCase() + value.slice(1);
}
