const ROLE = {
  ANALYST: 1,
  COACH: 2,
  DIRECTOR: 3,
  ADMINISTRATOR: 4
};

const WORLD_CUP_GROUPS = "ABCDEFGHIJKL".split("");
const WORLD_CUP_THIRD_TARGETS = ["A", "B", "D", "E", "G", "I", "K", "L"];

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
      { name: "homeScore", label: "Gols mandante (opcional)", type: "number", min: 0, max: 99 },
      { name: "awayScore", label: "Gols visitante (opcional)", type: "number", min: 0, max: 99 }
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
      {
        name: "matchId",
        label: "Partida (opcional para jogador/equipe)",
        type: "select",
        source: "matches",
        scopeVisibility: [1, 2, 3]
      },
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
    { name: "toUtc", queryName: "toUtc", label: "Até", type: "date" }
  ],
  metrics: [
    { name: "teamId", queryName: "teamId", label: "Equipe", type: "select", source: "teams" },
    { name: "playerId", queryName: "playerId", label: "Jogador", type: "select", source: "players" },
    { name: "matchId", queryName: "matchId", label: "Partida", type: "select", source: "matches" },
    { name: "name", queryName: "name", label: "Nome da métrica", type: "text", placeholder: "Possession" }
  ]
};

const ROUTES = {
  dashboard: {
    title: "Visão geral",
    description: "Acompanhe os dados disponíveis e acesse as principais ferramentas.",
    screenId: "dashboard-screen"
  },
  explorer: {
    title: "Explorar dados",
    description: "Consulte equipes, jogadores, partidas e métricas com filtros simples.",
    screenId: "explorer-screen"
  },
  "manage-teams": {
    title: "Equipes",
    description: "Cadastre, edite e organize as equipes da plataforma.",
    screenId: "teams-screen",
    adminOnly: true,
    entity: "teams"
  },
  "team-detail": {
    title: "Equipe",
    description: "Perfil, elenco e calendario da equipe.",
    screenId: "team-detail-screen"
  },
  "player-detail": {
    title: "Jogador",
    description: "Perfil, vinculos e estatisticas do jogador.",
    screenId: "player-detail-screen"
  },
  "manage-players": {
    title: "Jogadores",
    description: "Gerencie atletas, vínculos com equipes e informações esportivas.",
    screenId: "players-screen",
    adminOnly: true,
    entity: "players"
  },
  "manage-matches": {
    title: "Partidas",
    description: "Organize calendário, confrontos e placares.",
    screenId: "matches-screen",
    adminOnly: true,
    entity: "matches"
  },
  "manage-metrics": {
    title: "Métricas",
    description: "Registre indicadores de jogadores, equipes e partidas.",
    screenId: "metrics-screen",
    adminOnly: true,
    entity: "metrics"
  },
  imports: {
    title: "Importação",
    description: "Importe dados de exemplo ou competições da API externa.",
    screenId: "imports-screen",
    adminOnly: true
  },
  simulator: {
    title: "Simulador de torneios",
    description: "Monte cenários para a Copa do Mundo e a Champions League.",
    screenId: "simulator-screen",
    adminOnly: true
  }
};

const state = {
  user: null,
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
    items: [],
    filters: {
      teams: {},
      players: {},
      matches: {},
      metrics: {}
    }
  },
  management: {
    entity: "teams",
    editingId: null,
    items: []
  },
  teamDetail: {
    teamId: null,
    previousRoute: "manage-teams"
  },
  playerDetail: {
    playerId: null,
    previousRoute: "manage-players"
  },
  simulator: {
    data: null,
    groups: {},
    thirdGroupOrder: [...WORLD_CUP_GROUPS],
    rounds: [],
    winners: {},
    defaultWinners: {},
    standingZone: "all",
    lastSelection: null,
    activeStep: "groups"
  }
};

const refs = {
  sidebar: document.getElementById("sidebar"),
  sidebarBackdrop: document.getElementById("sidebar-backdrop"),
  sidebarToggle: document.getElementById("btn-toggle-sidebar"),
  sidebarClose: document.getElementById("btn-close-sidebar"),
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
  teamDetailContent: document.getElementById("team-detail-content"),
  playerDetailContent: document.getElementById("player-detail-content"),
  teamsSearch: document.getElementById("teams-search"),
  teamsSort: document.getElementById("teams-sort"),
  playersSearch: document.getElementById("players-search"),
  playersTeamFilter: document.getElementById("players-team-filter"),
  matchesFrom: document.getElementById("matches-from"),
  matchesTo: document.getElementById("matches-to"),
  matchesTeamFilter: document.getElementById("matches-team-filter"),
  metricsScopeFilter: document.getElementById("metrics-scope-filter"),
  metricsTeamFilter: document.getElementById("metrics-team-filter"),
  metricsPlayerFilter: document.getElementById("metrics-player-filter"),
  metricsMatchFilter: document.getElementById("metrics-match-filter"),
  metricsNameFilter: document.getElementById("metrics-name-filter"),
  metricsInsights: document.getElementById("metrics-insights"),
  metricsActiveFilters: document.getElementById("metrics-active-filters"),
  clearMetricsFilters: document.getElementById("btn-clear-metrics-filters"),
  explorerEntity: document.getElementById("explorer-entity"),
  explorerFilters: document.getElementById("explorer-filters"),
  explorerFilterHelp: document.getElementById("explorer-filter-help"),
  explorerTitle: document.getElementById("explorer-title"),
  explorerCount: document.getElementById("explorer-count"),
  explorerResults: document.getElementById("explorer-results"),
  importCompetition: document.getElementById("import-competition"),
  importCompetitionStatus: document.getElementById("import-competition-status"),
  importCompetitionReload: document.getElementById("btn-reload-competitions"),
  importSeason: document.getElementById("import-season"),
  importSeasonHelp: document.getElementById("import-season-help"),
  importRealButton: document.getElementById("btn-import-real"),
  metricSyncTeam: document.getElementById("metric-sync-team"),
  metricSyncMaxMatches: document.getElementById("metric-sync-max-matches"),
  metricSyncOverall: document.getElementById("metric-sync-overall"),
  metricSyncMatches: document.getElementById("metric-sync-matches"),
  metricSyncButton: document.getElementById("btn-sync-metrics"),
  metricSyncEstimate: document.getElementById("metric-sync-estimate"),
  metricSyncStatus: document.getElementById("metric-sync-status"),
  simulatorCompetition: document.getElementById("simulator-competition"),
  simulatorSeason: document.getElementById("simulator-season"),
  simulatorForm: document.getElementById("simulator-form"),
  simulatorLoadButton: document.getElementById("btn-load-tournament"),
  simulatorResetButton: document.getElementById("btn-reset-simulator"),
  simulatorStatus: document.getElementById("simulator-status"),
  simulatorContent: document.getElementById("simulator-content"),
  simulatorHelp: document.getElementById("simulator-help"),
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
setupSidebar();
setupAuthForms();
setupExplorer();
setupManagement();
setupManagementFilters();
setupGlobalSearch();
setupActions();
setupSimulator();
setupInteractiveControls();
window.addEventListener("hashchange", syncRoute);

initializeSession();

async function initializeSession() {
  removeStoredSession();
  syncUi();
  syncRoute();

  try {
    const response = await apiRequest("/api/auth/session", {}, false);
    persistSession(response);
    await initializePrivateWorkspace();
    syncRoute();
  } catch (error) {
    if (error?.status !== 401) {
      handleError(error);
    }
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
    button.addEventListener("click", () => {
      navigate(button.dataset.route);
      closeSidebar();
    });
  });

  document.querySelectorAll("[data-management-route]").forEach((button) => {
    button.addEventListener("click", () => navigate(button.dataset.managementRoute));
  });

  document.addEventListener("click", (event) => {
    const teamTrigger = event.target.closest("[data-team-detail-id]");
    if (teamTrigger) {
      event.preventDefault();
      navigateTeamDetail(teamTrigger.dataset.teamDetailId);
      return;
    }

    const playerTrigger = event.target.closest("[data-player-detail-id]");
    if (playerTrigger) {
      event.preventDefault();
      navigatePlayerDetail(playerTrigger.dataset.playerDetailId);
      return;
    }

    if (event.target.closest("[data-team-detail-back]")) {
      navigate(state.teamDetail.previousRoute || (isAdmin() ? "manage-teams" : "explorer"));
    }

    if (event.target.closest("[data-player-detail-back]")) {
      navigate(state.playerDetail.previousRoute || (isAdmin() ? "manage-players" : "explorer"));
    }
  });
}

function setupSidebar() {
  refs.sidebarToggle?.addEventListener("click", () => {
    const shouldOpen = !document.body.classList.contains("sidebar-open");
    document.body.classList.toggle("sidebar-open", shouldOpen);
    refs.sidebarToggle.setAttribute("aria-expanded", String(shouldOpen));
  });

  refs.sidebarClose?.addEventListener("click", closeSidebar);
  refs.sidebarBackdrop?.addEventListener("click", closeSidebar);

  window.addEventListener("resize", () => {
    if (window.innerWidth > 960) {
      closeSidebar();
    }
  });
}

function closeSidebar() {
  document.body.classList.remove("sidebar-open");
  refs.sidebarToggle?.setAttribute("aria-expanded", "false");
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
          password: document.getElementById("login-password").value,
          rememberSession: document.getElementById("remember-session")?.checked ?? false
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
    [refs.metricsTeamFilter, "change", () => {
      populateMetricsPlayerFilterOptions();
      populateMetricsMatchFilterOptions();
      renderManagementResults("metrics");
    }],
    [refs.metricsScopeFilter, "change", () => {
      syncMetricFilterVisibility();
      renderManagementResults("metrics");
    }],
    [refs.metricsPlayerFilter, "change", () => {
      populateMetricsMatchFilterOptions();
      renderManagementResults("metrics");
    }],
    [refs.metricsMatchFilter, "change", () => renderManagementResults("metrics")],
    [refs.metricsNameFilter, "change", () => renderManagementResults("metrics")]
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
      const managementEntity = ROUTES[state.route]?.entity;
      if (managementEntity) {
        await loadManagementItems(managementEntity);
      }
      setStatus("Importacao amostral concluida.");
    }, false);
  });

  document.getElementById("btn-import-real").addEventListener("click", async () => {
    await guardedAction(async () => {
      ensureAdmin();
      const competitionCode = refs.importCompetition.value;
      const season = Number.parseInt(refs.importSeason.value, 10);
      const maximumSeason = new Date().getUTCFullYear() + 1;

      if (!competitionCode) {
        refs.importCompetition.closest(".stitch-control-shell")
          ?.querySelector(".stitch-select-trigger")
          ?.focus();
        throw new Error("Selecione uma competicao para importar.");
      }

      if (!Number.isInteger(season) || season < 1900 || season > maximumSeason) {
        refs.importSeason.focus();
        throw new Error(`Informe uma temporada entre 1900 e ${maximumSeason}.`);
      }

      if (competitionCode === "WC" && !isWorldCupEditionYear(season)) {
        refs.importSeason.focus();
        throw new Error("Para WC, informe o ano da edicao da Copa do Mundo, por exemplo 2022 ou 2026.");
      }

      const query = new URLSearchParams({
        competitionCode,
        season: String(season)
      });

      refs.importRealButton.disabled = true;
      refs.importRealButton.setAttribute("aria-busy", "true");
      const importPeriod = competitionCode === "WC"
        ? `edicao ${season}`
        : `temporada ${season}`;
      setStatus(`Importando ${competitionCode}, ${importPeriod}...`);

      try {
        const data = await apiRequest(`/api/imports/real?${query}`, { method: "POST" });
        setOutput(data);
        await refreshLookups();
        await refreshDashboard();
        const managementEntity = ROUTES[state.route]?.entity;
        if (managementEntity) {
          await loadManagementItems(managementEntity);
        }

        const importedRecords = [
          data.teamsImported,
          data.playersImported,
          data.matchesImported,
          data.metricsImported
        ].reduce((total, count) => total + (Number(count) || 0), 0);

        if (importedRecords === 0) {
          const source = data.usedCachedData ? "cache PostgreSQL" : "API externa";
          setStatus(
            `Importacao de ${competitionCode}, ${importPeriod}, concluida. ` +
            `Nenhum registro novo; os dados ja estavam atualizados (${source}).`
          );
        } else {
          setStatus(
            `Importacao de ${competitionCode}, ${importPeriod}, concluida: ` +
            `${importedRecords} registros adicionados ou atualizados.`
          );
        }
      } finally {
        refs.importRealButton.removeAttribute("aria-busy");
        syncImportAvailability();
      }
    }, false);
  });

  refs.importCompetition.addEventListener("change", () => {
    syncImportSeasonForCompetition();
    syncImportAvailability();
  });
  refs.importCompetitionReload.addEventListener("click", async () => {
    await loadImportCompetitions(true);
  });

  [
    refs.metricSyncTeam,
    refs.metricSyncMaxMatches,
    refs.metricSyncOverall,
    refs.metricSyncMatches
  ].forEach((element) => {
    element?.addEventListener("change", syncMetricSyncAvailability);
    if (element === refs.metricSyncMaxMatches) {
      element?.addEventListener("input", syncMetricSyncAvailability);
    }
  });

  refs.metricSyncButton?.addEventListener("click", async () => {
    await guardedAction(async () => {
      ensureAdmin();
      const teamId = refs.metricSyncTeam.value;
      const maxMatches = Number.parseInt(refs.metricSyncMaxMatches.value, 10);
      const includeOverall = refs.metricSyncOverall.checked;
      const includeMatches = refs.metricSyncMatches.checked;

      if (!teamId) {
        refs.metricSyncTeam.closest(".stitch-control-shell")
          ?.querySelector(".stitch-select-trigger")
          ?.focus();
        throw new Error("Selecione uma equipe para sincronizar.");
      }

      if (!includeOverall && !includeMatches) {
        throw new Error("Selecione metricas gerais, por partida, ou ambas.");
      }

      if (includeMatches && (!Number.isInteger(maxMatches) || maxMatches < 1 || maxMatches > 10)) {
        refs.metricSyncMaxMatches.focus();
        throw new Error("Informe entre 1 e 10 partidas recentes.");
      }

      const selectedTeam = state.lookups.teams.find((team) => team.id === teamId);
      refs.metricSyncButton.disabled = true;
      refs.metricSyncButton.setAttribute("aria-busy", "true");
      refs.metricSyncStatus.textContent =
        `Sincronizando ${selectedTeam?.name ?? "equipe"}. A API respeitara o intervalo de 13 segundos...`;
      setStatus(`Sincronizando metricas de ${selectedTeam?.name ?? "equipe"}...`);

      try {
        const data = await apiRequest("/api/imports/metrics", {
          method: "POST",
          body: JSON.stringify({
            teamId,
            maxMatches: includeMatches ? maxMatches : 0,
            includeOverall,
            includeMatches
          })
        });
        setOutput(data);
        await refreshLookups();
        await refreshDashboard();

        const totalMetrics = [
          data.playerOverallMetricsUpserted,
          data.teamOverallMetricsUpserted,
          data.playerMatchMetricsUpserted,
          data.teamMatchMetricsUpserted
        ].reduce((total, count) => total + (Number(count) || 0), 0);
        refs.metricSyncStatus.textContent =
          `${totalMetrics} metricas atualizadas em ${data.matchesProcessed} partidas; ` +
          `${data.requestsMade} chamadas externas e ${data.cacheHits} respostas do cache.`;
        setStatus(
          `Metricas de ${data.teamName} sincronizadas: ${totalMetrics} indicadores atualizados.`
        );
      } finally {
        refs.metricSyncButton.removeAttribute("aria-busy");
        syncMetricSyncAvailability();
      }
    }, false);
  });

  document.getElementById("btn-logout").addEventListener("click", async () => {
    try {
      await apiRequest("/api/auth/logout", { method: "POST" }, false);
    } catch {
      // The local UI still needs to leave the authenticated state if the network drops.
    }

    clearSession();
    navigate("dashboard");
  });

  refs.clearMetricsFilters?.addEventListener("click", clearMetricsFilters);
  refs.metricsInsights?.addEventListener("click", (event) => {
    const trigger = event.target.closest("[data-metric-type]");
    if (!trigger) {
      return;
    }

    refs.metricsNameFilter.value = trigger.dataset.metricType ?? "";
    syncEnhancedSelect(refs.metricsNameFilter);
    renderManagementResults("metrics");
  });
}

function setupSimulator() {
  refs.simulatorCompetition.addEventListener("change", () => {
    const isWorldCup = refs.simulatorCompetition.value === "WC";
    refs.simulatorSeason.value = isWorldCup ? "2026" : "2025";
    refs.simulatorHelp.textContent = isWorldCup
      ? "A Copa usa o ano da edicao. O formato implementado e o oficial de 2026, com 12 grupos."
      : "A Champions usa o ano inicial da temporada. Exemplo: 2025 representa 2025/26.";
  });

  refs.simulatorForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    await loadTournamentSimulator();
  });

  refs.simulatorResetButton.addEventListener("click", () => {
    if (!state.simulator.data) {
      return;
    }

    initializeTournamentSimulator(state.simulator.data);
    renderTournamentSimulator();
    refs.simulatorStatus.textContent = "Simulacao restaurada para o estado inicial.";
  });

  refs.simulatorContent.addEventListener("click", (event) => {
    const stepButton = event.target.closest("[data-simulator-step]");
    if (stepButton) {
      state.simulator.activeStep = stepButton.dataset.simulatorStep;
      renderTournamentSimulator();
      document.getElementById("simulator-workspace")?.scrollIntoView({
        behavior: "smooth",
        block: "start"
      });
      return;
    }

    const positionButton = event.target.closest("[data-group-position]");
    if (positionButton) {
      animateWorldCupGroupPosition(
        positionButton.dataset.group,
        Number(positionButton.dataset.groupIndex),
        Number(positionButton.dataset.groupPosition));
      return;
    }

    const thirdMove = event.target.closest("[data-third-move]");
    if (thirdMove) {
      moveWorldCupThirdGroup(
        Number(thirdMove.dataset.thirdIndex),
        Number(thirdMove.dataset.thirdMove));
      return;
    }

    const zoneButton = event.target.closest("[data-standing-zone]");
    if (zoneButton) {
      state.simulator.standingZone = zoneButton.dataset.standingZone || "all";
      renderTournamentSimulator();
      return;
    }

    const winnerButton = event.target.closest("[data-bracket-match][data-team-key]");
    if (winnerButton && !winnerButton.disabled) {
      state.simulator.winners[winnerButton.dataset.bracketMatch] = winnerButton.dataset.teamKey;
      state.simulator.lastSelection = {
        matchId: winnerButton.dataset.bracketMatch,
        teamKey: winnerButton.dataset.teamKey
      };
      renderTournamentSimulator();
      window.setTimeout(() => {
        state.simulator.lastSelection = null;
      }, 0);
    }
  });
}

async function loadTournamentSimulator() {
  await guardedAction(async () => {
    ensureAdmin();
    const competitionCode = refs.simulatorCompetition.value;
    const season = Number.parseInt(refs.simulatorSeason.value, 10);
    const maximumSeason = new Date().getUTCFullYear() + 1;

    if (!["WC", "CL"].includes(competitionCode)) {
      throw new Error("Escolha WC ou CL para o simulador.");
    }

    if (!Number.isInteger(season) || season < 1900 || season > maximumSeason) {
      refs.simulatorSeason.focus();
      throw new Error(`Informe uma temporada entre 1900 e ${maximumSeason}.`);
    }

    if (competitionCode === "WC" && !isWorldCupEditionYear(season)) {
      refs.simulatorSeason.focus();
      throw new Error("Para WC, use um ano de edicao valido, como 2026.");
    }

    refs.simulatorLoadButton.disabled = true;
    refs.simulatorLoadButton.setAttribute("aria-busy", "true");
    refs.simulatorResetButton.disabled = true;
    refs.simulatorStatus.textContent = `Carregando ${competitionCode} ${season}...`;
    refs.simulatorContent.className = "simulator-loading";
    refs.simulatorContent.innerHTML = `
      <span class="material-symbols-outlined">progress_activity</span>
      <strong>Carregando regras e confrontos</strong>
      <span>A primeira consulta pode aguardar o limite da API externa.</span>
    `;

    try {
      const data = await apiRequest(
        `/api/tournaments/${encodeURIComponent(competitionCode)}?season=${encodeURIComponent(season)}`
      );
      initializeTournamentSimulator(data);
      renderTournamentSimulator();

      const source = data.fromCache ? "cache PostgreSQL" : "API externa";
      refs.simulatorStatus.textContent =
        `${competitionCode} ${season} carregada: ${data.matches.length} partidas, via ${source}.`;
      setStatus(`Simulador de ${competitionCode} ${season} carregado via ${source}.`);
      setOutput({
        competitionCode: data.competitionCode,
        season: data.season,
        format: data.format,
        teams: data.teams.length,
        matches: data.matches.length,
        standings: data.standings.length,
        fromCache: data.fromCache,
        sourceFetchedAtUtc: data.sourceFetchedAtUtc
      });
    } catch (error) {
      refs.simulatorContent.className = "simulator-error";
      refs.simulatorContent.innerHTML = `
        <strong>Nao foi possivel carregar o torneio</strong>
        <span>${escapeHtml(error?.message ?? "Erro inesperado.")}</span>
      `;
      refs.simulatorStatus.textContent = error?.message ?? "Falha ao carregar o torneio.";
      throw error;
    } finally {
      refs.simulatorLoadButton.disabled = false;
      refs.simulatorLoadButton.removeAttribute("aria-busy");
      refs.simulatorResetButton.disabled = !state.simulator.data;
    }
  }, true);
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
  refs.tokenPreview.textContent = "Sessao protegida por cookie HttpOnly";

  document.querySelectorAll("[data-admin-only]").forEach((element) => {
    element.classList.toggle("is-hidden", !admin);
  });
}

function syncRoute() {
  const desiredRoute = getRouteFromHash();
  const nextRoute = getAllowedRoute(desiredRoute);
  const routeConfig = ROUTES[nextRoute];
  const previousRoute = state.route;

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

  if (previousRoute !== nextRoute) {
    scrollWorkspaceToTop();
  }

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

  if (routeConfig.screenId === "team-detail-screen") {
    renderTeamDetail();
  }

  if (routeConfig.screenId === "player-detail-screen") {
    renderPlayerDetail();
  }

  const expectedHash = nextRoute === "team-detail" && state.teamDetail.teamId
    ? `#team/${encodeURIComponent(state.teamDetail.teamId)}`
    : nextRoute === "player-detail" && state.playerDetail.playerId
      ? `#player/${encodeURIComponent(state.playerDetail.playerId)}`
      : `#${nextRoute}`;

  if (desiredRoute !== nextRoute && location.hash !== expectedHash) {
    location.hash = `#${nextRoute}`;
    return;
  }
}

function getRouteFromHash() {
  const route = (location.hash || "#dashboard").replace(/^#/, "");
  if (route.startsWith("team/")) {
    const teamId = decodeURIComponent(route.slice("team/".length)).trim();
    if (teamId) {
      state.teamDetail.teamId = teamId;
      return "team-detail";
    }
  }

  if (route.startsWith("player/")) {
    const playerId = decodeURIComponent(route.slice("player/".length)).trim();
    if (playerId) {
      state.playerDetail.playerId = playerId;
      return "player-detail";
    }
  }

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
  scrollWorkspaceToTop();
  location.hash = `#${route}`;
}

function navigateTeamDetail(teamId) {
  if (!teamId) {
    return;
  }

  if (state.route !== "team-detail" && ROUTES[state.route]) {
    state.teamDetail.previousRoute = state.route;
  }

  state.teamDetail.teamId = String(teamId);
  scrollWorkspaceToTop();
  location.hash = `#team/${encodeURIComponent(teamId)}`;
}

function navigatePlayerDetail(playerId) {
  if (!playerId) {
    return;
  }

  if (state.route !== "player-detail" && ROUTES[state.route]) {
    state.playerDetail.previousRoute = state.route;
  }

  state.playerDetail.playerId = String(playerId);
  scrollWorkspaceToTop();
  location.hash = `#player/${encodeURIComponent(playerId)}`;
}

function scrollWorkspaceToTop() {
  document.querySelector(".app-main")?.scrollTo({
    top: 0,
    behavior: "auto"
  });
}

async function initializePrivateWorkspace() {
  syncUi();
  const results = await Promise.allSettled([
    refreshDashboard(),
    refreshLookups(),
    loadImportCompetitions()
  ]);
  const workspaceFailure = results.find((result) => result.status === "rejected");
  if (workspaceFailure) {
    handleError(workspaceFailure.reason);
  }

  renderExplorerFilters();
  syncRoute();
}

async function loadImportCompetitions(showGlobalStatus = false) {
  if (!isAdmin() || !refs.importCompetition || !refs.importSeason) {
    return false;
  }

  const now = new Date();
  const currentYear = now.getUTCFullYear();
  const maximumSeason = currentYear + 1;
  const defaultSeason = now.getUTCMonth() < 6 ? currentYear - 1 : currentYear;

  refs.importSeason.max = String(maximumSeason);
  if (!refs.importSeason.value) {
    refs.importSeason.value = String(defaultSeason);
  }

  setImportCompetitionLoading();

  try {
    const competitions = await apiRequest("/api/imports/competitions", {}, false);
    if (!Array.isArray(competitions) || competitions.length === 0) {
      throw new Error("A API nao retornou competicoes disponiveis.");
    }

    refs.importCompetition.disabled = false;
    populateSelect(
      refs.importCompetition,
      competitions.map((competition) => ({
        value: competition.code,
        label: `${competition.code} - ${competition.name}`
      })),
      "Selecione uma competicao"
    );
    refs.importCompetitionStatus.textContent = `${competitions.length} competicoes disponiveis.`;
    refs.importCompetitionReload.classList.add("is-hidden");
    syncImportSeasonForCompetition();
    syncImportAvailability();
    return true;
  } catch (error) {
    refs.importCompetition.disabled = true;
    populateSelect(refs.importCompetition, [], "Falha ao carregar competicoes");
    refs.importCompetitionStatus.textContent = "Nao foi possivel carregar as competicoes.";
    refs.importCompetitionReload.classList.remove("is-hidden");
    syncImportAvailability();

    if (showGlobalStatus) {
      handleError(error);
    }

    return false;
  }
}

function setImportCompetitionLoading() {
  refs.importCompetition.disabled = true;
  populateSelect(refs.importCompetition, [], "Carregando competicoes...");
  refs.importCompetitionStatus.textContent = "Carregando competicoes...";
  refs.importCompetitionReload.classList.add("is-hidden");
  syncImportAvailability();
}

function syncImportAvailability() {
  const catalogReady = Boolean(
    refs.importCompetition &&
    !refs.importCompetition.disabled &&
    refs.importCompetition.value
  );
  const importInProgress = refs.importRealButton?.getAttribute("aria-busy") === "true";

  refs.importRealButton.disabled = !catalogReady || importInProgress;
}

function syncImportSeasonForCompetition() {
  if (!refs.importCompetition || !refs.importSeason || !refs.importSeasonHelp) {
    return;
  }

  if (refs.importCompetition.value === "WC") {
    const currentYear = new Date().getUTCFullYear();
    const editionYear = getRelevantWorldCupEdition(currentYear);
    refs.importSeason.value = String(editionYear);
    refs.importSeasonHelp.textContent =
      `Para a Copa do Mundo, use o ano da edicao. Edicao aplicavel: ${editionYear}.`;
    return;
  }

  refs.importSeasonHelp.textContent =
    "Use o ano inicial da temporada, por exemplo 2025 para a temporada europeia 2025/26.";
}

function getRelevantWorldCupEdition(currentYear) {
  const nextEdition = 2022 + Math.ceil((currentYear - 2022) / 4) * 4;
  return nextEdition <= currentYear + 1 ? nextEdition : nextEdition - 4;
}

function isWorldCupEditionYear(year) {
  return Number.isInteger(year) && (year - 2022) % 4 === 0;
}

function persistSession(authResponse) {
  state.user = {
    fullName: authResponse.fullName,
    email: authResponse.email,
    role: authResponse.role
  };

  removeStoredSession();
  syncUi();
}

function clearSession() {
  state.user = null;
  state.dashboard = { teams: 0, players: 0, matches: 0, metrics: 0 };
  state.lookups = { teams: [], players: [], matches: [], metrics: [] };
  state.explorer = {
    entity: "teams",
    items: [],
    filters: {
      teams: {},
      players: {},
      matches: {},
      metrics: {}
    }
  };
  state.management = { entity: "teams", editingId: null, items: [] };
  state.teamDetail = { teamId: null, previousRoute: "manage-teams" };
  state.playerDetail = { playerId: null, previousRoute: "manage-players" };

  removeStoredSession();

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

function removeStoredSession() {
  localStorage.removeItem("sportingdata-token");
  localStorage.removeItem("sportingdata-user");
  sessionStorage.removeItem("sportingdata-token");
  sessionStorage.removeItem("sportingdata-user");
}

async function apiRequest(path, options = {}, requiresAuth = true) {
  const headers = {
    ...(options.body ? { "Content-Type": "application/json" } : {}),
    ...(options.headers ?? {})
  };

  let response;
  try {
    response = await fetch(path, {
      ...options,
      credentials: "same-origin",
      headers
    });
  } catch {
    throw new Error(
      "Nao foi possivel conectar com a API."
    );
  }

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
  populateMetricSyncTeams();
  renderDashboardPreview();
  renderDashboardActivity();
  renderExplorerFilters();

  if (ROUTES[state.route]?.entity) {
    renderManagementScreen(ROUTES[state.route].entity);
  }

  if (state.route === "team-detail") {
    renderTeamDetail();
  }

  if (state.route === "player-detail") {
    renderPlayerDetail();
  }
}

async function runExplorer() {
  await guardedAction(async () => {
    const entity = refs.explorerEntity.value;
    const filterValues = rememberExplorerFilterValues(entity);
    validateExplorerFilterValues(entity, filterValues);
    const params = buildExplorerQueryParams(entity, filterValues);
    const path = buildCollectionPath(entity, params);

    state.explorer.entity = entity;
    setStatus(`Consultando ${ENTITY_CONFIG[entity]?.label?.toLowerCase() ?? entity}...`);
    const data = await apiRequest(path);
    state.explorer.items = Array.isArray(data) ? data : [];

    renderExplorerResults();
    setOutput(data);
    setStatus(
      state.explorer.items.length
        ? `Consulta concluída: ${state.explorer.items.length} ${state.explorer.items.length === 1 ? "registro encontrado" : "registros encontrados"}.`
        : "Consulta concluída, mas nenhum registro importado corresponde aos filtros."
    );
  }, false);
}

function populateMetricSyncTeams() {
  if (!refs.metricSyncTeam) {
    return;
  }

  const currentValue = refs.metricSyncTeam.value;
  populateSelect(
    refs.metricSyncTeam,
    state.lookups.teams.map((team) => ({
      value: team.id,
      label: team.name
    })),
    "Selecione uma equipe"
  );
  if (state.lookups.teams.some((team) => team.id === currentValue)) {
    refs.metricSyncTeam.value = currentValue;
    syncEnhancedSelect(refs.metricSyncTeam);
  }

  syncMetricSyncAvailability();
}

function syncMetricSyncAvailability() {
  if (!refs.metricSyncButton) {
    return;
  }

  const team = state.lookups.teams.find((item) => item.id === refs.metricSyncTeam.value);
  const includeOverall = refs.metricSyncOverall.checked;
  const includeMatches = refs.metricSyncMatches.checked;
  const maxMatches = Number.parseInt(refs.metricSyncMaxMatches.value, 10);
  const validMatches = !includeMatches ||
    (Number.isInteger(maxMatches) && maxMatches >= 1 && maxMatches <= 10);
  const busy = refs.metricSyncButton.getAttribute("aria-busy") === "true";

  refs.metricSyncMaxMatches.disabled = !includeMatches;
  refs.metricSyncButton.disabled =
    !team || (!includeOverall && !includeMatches) || !validMatches || busy;

  if (!team) {
    refs.metricSyncEstimate.textContent =
      "Selecione uma equipe para calcular o custo maximo.";
    return;
  }

  if (!includeOverall && !includeMatches) {
    refs.metricSyncEstimate.textContent =
      "Escolha pelo menos um tipo de metrica.";
    return;
  }

  const estimatedCalls =
    1 +
    (team.sofaScoreTeamId ? 0 : 1) +
    (includeOverall ? 2 : 0) +
    (includeMatches && validMatches ? maxMatches * 2 : 0);
  const estimatedSeconds = Math.max(estimatedCalls - 1, 0) * 13;
  const estimatedMinutes = Math.ceil(estimatedSeconds / 60);
  refs.metricSyncEstimate.textContent =
    `Custo maximo: ${estimatedCalls} chamadas externas, cerca de ${estimatedMinutes} min. ` +
    "Respostas ja armazenadas no PostgreSQL nao gastam a cota.";
}

function renderExplorerFilters(captureCurrentValues = true) {
  const entity = refs.explorerEntity.value || state.explorer.entity;
  const renderedEntity = refs.explorerFilters.dataset.entity;
  if (captureCurrentValues && refs.explorerFilters.children.length && renderedEntity) {
    rememberExplorerFilterValues(renderedEntity);
  }

  state.explorer.entity = entity;
  refs.explorerEntity.value = entity;
  const values = state.explorer.filters[entity] ?? {};
  const fields = getExplorerFilterFields(entity, values);
  refs.explorerFilters.innerHTML = renderFieldGroup(fields, values);
  refs.explorerFilters.dataset.entity = entity;
  syncEnhancedSelect(refs.explorerEntity);
  enhanceInteractiveControls(refs.explorerFilters);
  bindExplorerFilterBehavior(entity);
  renderExplorerFilterHelp(entity, values);
}

function getExplorerFilterFields(entity, values) {
  if (entity === "matches") {
    const matchCounts = new Map();
    state.lookups.matches.forEach((match) => {
      [match.homeTeamId, match.awayTeamId].forEach((teamId) => {
        const key = String(teamId);
        matchCounts.set(key, (matchCounts.get(key) ?? 0) + 1);
      });
    });

    return EXPLORER_FILTERS.matches.map((field) => {
      if (field.source !== "teams") {
        return field;
      }

      return {
        ...field,
        options: state.lookups.teams
          .filter((team) => matchCounts.has(String(team.id)))
          .map((team) => {
            const matchCount = matchCounts.get(String(team.id)) ?? 0;
            return {
              value: team.id,
              label: `${team.name} (${team.shortCode}) · ${matchCount} ${matchCount === 1 ? "partida" : "partidas"}`
            };
          })
          .sort((left, right) => left.label.localeCompare(right.label, "pt-BR"))
      };
    });
  }

  if (entity !== "metrics") {
    return EXPLORER_FILTERS[entity];
  }

  const selectedPlayer = state.lookups.players.find(
    (player) => String(player.id) === String(values.playerId ?? ""));
  const contextTeamId = String(values.teamId || selectedPlayer?.teamId || "");
  const players = contextTeamId
    ? state.lookups.players.filter((player) => String(player.teamId) === contextTeamId)
    : state.lookups.players;
  const matches = contextTeamId
    ? state.lookups.matches.filter((match) => matchIncludesTeam(match, contextTeamId))
    : state.lookups.matches;

  return EXPLORER_FILTERS.metrics.map((field) => {
    if (field.source === "players") {
      return {
        ...field,
        options: players
          .map((player) => ({
            value: player.id,
            label: `${player.fullName} - ${player.teamName || resolveTeamName(player.teamId) || "Sem equipe"}`
          }))
          .sort((left, right) => left.label.localeCompare(right.label, "pt-BR"))
      };
    }

    if (field.source === "matches") {
      return {
        ...field,
        options: matches
          .map((match) => ({
            value: match.id,
            label: `${match.homeTeamName} x ${match.awayTeamName} - ${formatDate(match.matchDateUtc)}`
          }))
          .sort((left, right) => left.label.localeCompare(right.label, "pt-BR"))
      };
    }

    return field;
  });
}

function bindExplorerFilterBehavior(entity) {
  refs.explorerFilters.querySelectorAll("select, input").forEach((input) => {
    input.addEventListener("change", () => {
      const values = rememberExplorerFilterValues(entity);
      if (entity !== "metrics") {
        renderExplorerFilterHelp(entity, values);
        return;
      }

      if (input.name === "teamId") {
        const player = state.lookups.players.find(
          (entry) => String(entry.id) === String(values.playerId ?? ""));
        if (player && String(player.teamId) !== String(values.teamId)) {
          values.playerId = "";
        }

        const match = state.lookups.matches.find(
          (entry) => String(entry.id) === String(values.matchId ?? ""));
        if (match && values.teamId && !matchIncludesTeam(match, values.teamId)) {
          values.matchId = "";
        }
      }

      if (input.name === "playerId") {
        const player = state.lookups.players.find(
          (entry) => String(entry.id) === String(values.playerId ?? ""));
        if (player) {
          values.teamId = String(player.teamId);
        }

        const match = state.lookups.matches.find(
          (entry) => String(entry.id) === String(values.matchId ?? ""));
        if (match && values.teamId && !matchIncludesTeam(match, values.teamId)) {
          values.matchId = "";
        }
      }

      state.explorer.filters.metrics = values;
      renderExplorerFilters(false);
    });
  });
}

function rememberExplorerFilterValues(entity) {
  const values = { ...(state.explorer.filters[entity] ?? {}) };
  EXPLORER_FILTERS[entity].forEach((filter) => {
    const input = refs.explorerFilters.querySelector(`[name="${filter.name}"]`);
    if (input) {
      values[filter.name] = input.value;
    }
  });

  state.explorer.filters[entity] = values;
  return values;
}

function renderExplorerFilterHelp(entity, values) {
  if (!refs.explorerFilterHelp) {
    return;
  }

  if (entity === "matches") {
    const teamMatchCount = values.teamId
      ? state.lookups.matches.filter((match) => matchIncludesTeam(match, values.teamId)).length
      : state.lookups.matches.length;
    refs.explorerFilterHelp.textContent =
      `Há ${teamMatchCount} ${teamMatchCount === 1 ? "partida importada disponível" : "partidas importadas disponíveis"} para esta seleção. ` +
      "O período inclui os dias inicial e final completos, considerando horários em UTC.";
    return;
  }

  if (entity !== "metrics") {
    refs.explorerFilterHelp.textContent = "";
    return;
  }

  const player = state.lookups.players.find(
    (entry) => String(entry.id) === String(values.playerId ?? ""));
  const teamName = resolveTeamName(values.teamId || player?.teamId);

  if (values.matchId) {
    refs.explorerFilterHelp.textContent =
      "A consulta usará a partida como referência. Equipe e jogador apenas refinam as opções disponíveis.";
    return;
  }

  if (player) {
    refs.explorerFilterHelp.textContent =
      `As partidas exibidas pertencem à equipe ${teamName || "do jogador"}. ` +
      "O banco atual não registra escalações ou minutos jogados, então não é possível afirmar em quais partidas o atleta entrou em campo.";
    return;
  }

  if (values.teamId) {
    refs.explorerFilterHelp.textContent =
      `Jogadores e partidas foram limitados à equipe ${teamName || "selecionada"}.`;
    return;
  }

  refs.explorerFilterHelp.textContent =
    "Selecione uma equipe para limitar jogadores e partidas. Cada métrica possui apenas uma referência: partida, jogador ou equipe.";
}

function matchIncludesTeam(match, teamId) {
  const normalizedTeamId = String(teamId ?? "");
  return normalizedTeamId &&
    (String(match.homeTeamId) === normalizedTeamId || String(match.awayTeamId) === normalizedTeamId);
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

    if ((payload.homeScore === null) !== (payload.awayScore === null)) {
      throw new Error("Informe os dois placares ou deixe ambos em branco.");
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

function buildExplorerQueryParams(entity, values) {
  const params = new URLSearchParams();

  if (entity === "matches") {
    if (values.teamId) {
      params.set("teamId", values.teamId);
    }
    if (values.fromUtc) {
      params.set("fromUtc", buildUtcDayBoundary(values.fromUtc, false));
    }
    if (values.toUtc) {
      params.set("toUtc", buildUtcDayBoundary(values.toUtc, true));
    }
    return params;
  }

  if (entity === "metrics") {
    if (values.matchId) {
      params.set("matchId", values.matchId);
    } else if (values.playerId) {
      params.set("playerId", values.playerId);
    } else if (values.teamId) {
      params.set("teamId", values.teamId);
    }

    if (values.name?.trim()) {
      params.set("name", values.name.trim());
    }
    return params;
  }

  EXPLORER_FILTERS[entity].forEach((filter) => {
    const value = values[filter.name];
    if (value) {
      params.set(filter.queryName, value);
    }
  });
  return params;
}

function buildUtcDayBoundary(value, endOfDay) {
  return `${value}T${endOfDay ? "23:59:59.999" : "00:00:00.000"}Z`;
}

function validateExplorerFilterValues(entity, values) {
  if (entity === "matches" && values.fromUtc && values.toUtc && values.fromUtc > values.toUtc) {
    throw new Error("A data inicial não pode ser posterior à data final.");
  }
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
                    <span class="dashboard-match-teams">
                      ${renderTeamNameLink(match.homeTeamId, match.homeTeamName)}
                      <span class="dashboard-match-versus">vs</span>
                      ${renderTeamNameLink(match.awayTeamId, match.awayTeamName)}
                    </span>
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
    refs.explorerResults.textContent = entity === "matches"
      ? "Nenhuma partida importada foi encontrada para a equipe e o período selecionados."
      : entity === "metrics"
        ? "Nenhuma métrica importada foi encontrada para a referência selecionada."
        : "Nenhum registro foi encontrado com os filtros aplicados.";
    return;
  }

  refs.explorerResults.className = "table-host";
  refs.explorerResults.innerHTML = renderEntityTable(entity, filteredItems, false);
}

function renderManagementResults(entity = state.management.entity) {
  const config = ENTITY_CONFIG[entity];
  const viewRefs = getManagementViewRefs(entity);
  const filteredItems = getFilteredManagementItems(entity);
  const displayItems = entity === "players"
    ? groupPlayersByIdentity(filteredItems)
    : filteredItems;

  viewRefs.count.textContent = entity === "players" && displayItems.length !== filteredItems.length
    ? `${displayItems.length} ${displayItems.length === 1 ? "pessoa" : "pessoas"} · ${filteredItems.length} vínculos`
    : `${displayItems.length} ${displayItems.length === 1 ? "item" : "itens"}`;

  if (entity === "metrics") {
    renderManagementSummary(entity, filteredItems);
    renderMetricsInsights(filteredItems);
    renderMetricsActiveFilters();
  }

  if (!displayItems.length) {
    viewRefs.results.className = "table-host empty-state";
    viewRefs.results.textContent = entity === "metrics"
      ? "Nenhuma métrica encontrada para os filtros aplicados."
      : `No records found in ${config.label.toLowerCase()}.`;
    return;
  }

  viewRefs.results.className = "table-host";
  viewRefs.results.innerHTML = renderEntityTable(entity, displayItems, true);
}

function renderManagementSummary(entity, items = state.management.items) {
  const viewRefs = getManagementViewRefs(entity);
  const cards = getManagementSummaryCards(entity, items);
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
                    <button
                      type="button"
                      class="team-profile-link"
                      data-team-detail-id="${escapeHtml(String(item.id))}"
                      aria-label="${escapeHtml(`Abrir pagina do ${item.name ?? "time"}`)}"
                    >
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
                    </button>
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
              const affiliations = item.affiliations ?? [item];
              const positions = [...new Set(affiliations.map((entry) => entry.position).filter(Boolean))];
              const nationality = affiliations.map((entry) => entry.nationality).find(Boolean);
              const heightCm = affiliations.map((entry) => entry.heightCm).find(Boolean);
              const preferredFoot = affiliations.map((entry) => entry.preferredFoot).find(Boolean);
              const profileDetails = [
                nationality,
                heightCm ? `${heightCm} cm` : null,
                preferredFoot ? `Pe ${preferredFoot}` : null
              ].filter(Boolean);
              return `
                <tr>
                  <td>
                    <div class="player-cell">
                      <div class="player-avatar">
                        <span class="material-symbols-outlined" style="font-size:16px;">person</span>
                      </div>
                      <span>
                        <button type="button" class="entity-title player-name-link" data-player-detail-id="${escapeHtml(String(item.id ?? ""))}">${escapeHtml(item.fullName ?? "-")}</button>
                        ${affiliations.length > 1
                          ? `<span class="entity-subtitle">${escapeHtml(`${affiliations.length} vínculos encontrados`)}</span>`
                          : ""}
                        ${profileDetails.length
                          ? `<span class="entity-subtitle">${escapeHtml(profileDetails.join(" | "))}</span>`
                          : ""}
                      </span>
                    </div>
                  </td>
                  <td>
                    <div class="player-affiliations">
                      ${affiliations.map((entry) => `
                        <span class="player-affiliation">
                          ${escapeHtml(entry.teamName ?? (resolveTeamName(entry.teamId) || "Sem equipe"))}
                        </span>
                      `).join("")}
                    </div>
                  </td>
                  <td>${positions.map((position) => renderTablePill(position, "default")).join(" ") || renderTablePill("-", "default")}</td>
                  <td class="align-right mono-cell">${escapeHtml(String(calculateAge(item.birthDate) ?? "-"))}</td>
                  <td>${renderTablePill(status.label, status.tone)}</td>
                  ${showActions ? `<td class="align-right">${renderPlayerAffiliationActions(affiliations)}</td>` : ""}
                </tr>
              `;
            }).join("")}
          </tbody>
        </table>
      </div>
    </div>
  `;
}

function renderPlayerAffiliationActions(affiliations) {
  if (affiliations.length === 1) {
    return renderTableActions(affiliations[0]);
  }

  return `
    <div class="table-actions player-affiliation-actions">
      ${affiliations.map((item) => {
        const teamName = item.teamName ?? resolveTeamName(item.teamId) ?? "Equipe";
        return `
          <span class="player-affiliation-action">
            <span class="player-affiliation-action__team" title="${escapeHtml(teamName)}">${escapeHtml(teamName)}</span>
            <button type="button" class="table-action-button" title="${escapeHtml(`Editar vínculo com ${teamName}`)}" data-edit-id="${escapeHtml(String(item.id))}">
              <span class="material-symbols-outlined">edit</span>
            </button>
            <button type="button" class="table-action-button danger" title="${escapeHtml(`Arquivar vínculo com ${teamName}`)}" data-archive-id="${escapeHtml(String(item.id))}">
              <span class="material-symbols-outlined">archive</span>
            </button>
          </span>
        `;
      }).join("")}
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
                  <td>${renderTeamNameLink(item.homeTeamId, item.homeTeamName ?? resolveTeamName(item.homeTeamId))}</td>
                  <td>${renderTeamNameLink(item.awayTeamId, item.awayTeamName ?? resolveTeamName(item.awayTeamId))}</td>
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
  const orderedItems = [...items].sort((left, right) => {
    const dateDifference = toTimestamp(right.recordedAtUtc) - toTimestamp(left.recordedAtUtc);
    return dateDifference || String(left.name ?? "").localeCompare(String(right.name ?? ""), "pt-BR");
  });

  return `
    <div class="management-table-shell">
      <div class="management-table-scroll">
        <table class="management-table">
          <thead>
            <tr>
              <th>Métrica</th>
              <th>Referência</th>
              <th>Escopo</th>
              <th class="align-right">Valor</th>
              <th class="mono-cell">Registrado</th>
              ${showActions ? "<th class=\"align-right\">Ações</th>" : ""}
            </tr>
          </thead>
          <tbody>
            ${orderedItems.map((item) => `
              <tr>
                <td>
                  <div class="metric-cell">
                    <div>
                      <span class="entity-title">${escapeHtml(item.name ?? "-")}</span>
                      <span class="entity-subtitle">${escapeHtml(item.unit ? `Unidade: ${item.unit}` : "Sem unidade")}</span>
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

function renderTeamNameLink(teamId, fallbackName) {
  const teamName = fallbackName || resolveTeamName(teamId) || "-";
  if (!teamId) {
    return `<span class="entity-title">${escapeHtml(teamName)}</span>`;
  }

  return `
    <button
      type="button"
      class="team-name-link"
      data-team-detail-id="${escapeHtml(String(teamId))}"
      aria-label="${escapeHtml(`Abrir pagina do ${teamName}`)}"
    >
      ${escapeHtml(teamName)}
    </button>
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

function getTeamUpcomingMatches(teamId) {
  return getTeamMatches(teamId)
    .filter((match) => !hasMatchScore(match) && toTimestamp(match.matchDateUtc) >= Date.now())
    .sort((left, right) => toTimestamp(left.matchDateUtc) - toTimestamp(right.matchDateUtc));
}

function getTeamMatchOutcome(match, teamId) {
  if (!hasMatchScore(match)) {
    return { label: "Agendado", tone: "scheduled" };
  }

  const isHome = String(match.homeTeamId) === String(teamId);
  const teamScore = Number(isHome ? match.homeScore : match.awayScore);
  const opponentScore = Number(isHome ? match.awayScore : match.homeScore);

  if (teamScore > opponentScore) {
    return { label: "Vitoria", tone: "win" };
  }

  if (teamScore < opponentScore) {
    return { label: "Derrota", tone: "loss" };
  }

  return { label: "Empate", tone: "draw" };
}

function renderTeamDetail() {
  if (!refs.teamDetailContent) {
    return;
  }

  const teamId = state.teamDetail.teamId;
  const team = state.lookups.teams.find((item) => String(item.id) === String(teamId));

  if (!team) {
    refs.screenTitle.textContent = "Equipe";
    refs.screenDescription.textContent = "Perfil, elenco e calendario da equipe.";
    refs.teamDetailContent.className = "team-detail-empty";
    refs.teamDetailContent.innerHTML = state.lookups.teams.length
      ? `
        <span class="material-symbols-outlined">search_off</span>
        <strong>Equipe nao encontrada</strong>
        <p>O registro pode ter sido removido ou ainda nao foi carregado.</p>
        <button type="button" class="secondary-button" data-team-detail-back>Voltar para equipes</button>
      `
      : `
        <span class="material-symbols-outlined">progress_activity</span>
        <strong>Carregando equipe...</strong>
        <p>Estamos preparando os dados ja salvos na plataforma.</p>
      `;
    return;
  }

  const completedMatches = getTeamCompletedMatches(team.id);
  const upcomingMatches = getTeamUpcomingMatches(team.id);
  const wins = completedMatches.filter((match) => getTeamMatchOutcome(match, team.id).tone === "win").length;
  const nextMatch = upcomingMatches[0];
  const teamStatus = getTeamStatusMeta(team);
  const crestFallback = getInitials(team.shortCode || team.name || "SD");

  refs.screenTitle.textContent = team.name || "Equipe";
  refs.screenDescription.textContent = "Perfil, elenco e calendario da equipe.";
  refs.teamDetailContent.className = "team-detail-page";
  refs.teamDetailContent.innerHTML = `
    <button type="button" class="team-detail-back" data-team-detail-back>
      <span class="material-symbols-outlined" aria-hidden="true">arrow_back</span>
      Voltar
    </button>

    <article class="team-detail-hero">
      <div class="team-detail-identity">
        <div class="team-detail-crest">
          <span class="team-detail-crest__fallback">${escapeHtml(crestFallback)}</span>
          ${team.crestUrl ? `
            <img
              src="${escapeHtml(team.crestUrl)}"
              alt="${escapeHtml(`Escudo do ${team.name ?? "time"}`)}"
              referrerpolicy="no-referrer"
              onerror="this.remove()"
            >
          ` : ""}
        </div>
        <div class="team-detail-copy">
          <span class="team-detail-eyebrow">Pagina da equipe</span>
          <h2>${escapeHtml(team.name ?? "-")}</h2>
          <div class="team-detail-meta">
            ${team.shortCode ? `<span>${escapeHtml(team.shortCode)}</span>` : ""}
            ${team.country ? `<span>${escapeHtml(team.country)}</span>` : ""}
            <span>${escapeHtml(team.coachName ? `Treinador: ${team.coachName}` : "Treinador nao informado")}</span>
          </div>
        </div>
      </div>
      <div class="team-detail-status">
        ${renderTablePill(teamStatus.label, teamStatus.tone)}
      </div>
    </article>

    <section class="team-detail-stats" aria-label="Resumo da equipe">
      ${renderTeamDetailStat("Elenco", getTeamPlayerCount(team.id), "jogadores cadastrados", "groups")}
      ${renderTeamDetailStat("Jogos feitos", completedMatches.length, "partidas com placar", "sports_soccer")}
      ${renderTeamDetailStat("Aproveitamento", `${getTeamWinRate(team.id)}%`, `${wins} vitorias`, "monitoring")}
      ${renderTeamDetailStat(
        "Proximo jogo",
        nextMatch ? formatCompactDate(nextMatch.matchDateUtc) : "Sem agenda",
        nextMatch ? getTeamOpponentName(nextMatch, team.id) : "nenhuma partida futura",
        "event"
      )}
    </section>

    <div class="team-detail-grid">
      ${renderTeamMatchSection(
        "Ultimos jogos",
        "Resultados mais recentes da equipe",
        completedMatches.slice(0, 6),
        team.id,
        "Nenhum jogo finalizado foi importado para esta equipe."
      )}
      ${renderTeamMatchSection(
        "Proximos jogos",
        "Calendario futuro ja salvo na plataforma",
        upcomingMatches.slice(0, 6),
        team.id,
        "Nenhum proximo jogo foi importado para esta equipe."
      )}
    </div>
  `;
}

function renderPlayerDetail() {
  if (!refs.playerDetailContent) {
    return;
  }

  const playerId = state.playerDetail.playerId;
  const player = state.lookups.players.find((item) => String(item.id) === String(playerId));

  if (!player) {
    refs.screenTitle.textContent = "Jogador";
    refs.screenDescription.textContent = "Perfil, vinculos e estatisticas do jogador.";
    refs.playerDetailContent.className = "team-detail-empty";
    refs.playerDetailContent.innerHTML = state.lookups.players.length
      ? `
        <span class="material-symbols-outlined">person_off</span>
        <strong>Jogador nao encontrado</strong>
        <p>O registro pode ter sido removido ou ainda nao foi carregado.</p>
        <button type="button" class="secondary-button" data-player-detail-back>Voltar para jogadores</button>
      `
      : `
        <span class="material-symbols-outlined">progress_activity</span>
        <strong>Carregando jogador...</strong>
        <p>Estamos preparando os dados ja salvos na plataforma.</p>
      `;
    return;
  }

  const affiliations = getPlayerAffiliations(player);
  const playerMetrics = getPlayerMetrics(player);
  const matchMetricGroups = getPlayerMatchMetricGroups(playerMetrics);
  const primaryTeam = state.lookups.teams.find((team) => String(team.id) === String(player.teamId));
  const positions = [...new Set(affiliations.map((entry) => entry.position).filter(Boolean))];
  const shirtNumbers = [...new Set(affiliations.map((entry) => entry.shirtNumber).filter(Boolean))];
  const status = getPlayerStatusMeta(player);
  const age = calculateAge(player.birthDate);
  const goals = getPlayerMetricTotal(playerMetrics, ["goal", "goals", "gol", "gols"]);
  const assists = getPlayerMetricTotal(playerMetrics, ["assist", "assists", "assistencia", "assistencias"]);
  const averageRating = getPlayerMetricAverage(playerMetrics, ["rating", "average rating", "nota"]);

  refs.screenTitle.textContent = player.fullName || "Jogador";
  refs.screenDescription.textContent = "Perfil, vinculos e estatisticas do jogador.";
  refs.playerDetailContent.className = "team-detail-page player-detail-page";
  refs.playerDetailContent.innerHTML = `
    <button type="button" class="team-detail-back" data-player-detail-back>
      <span class="material-symbols-outlined" aria-hidden="true">arrow_back</span>
      Voltar
    </button>

    <article class="team-detail-hero player-detail-hero">
      <div class="team-detail-identity">
        <div class="team-detail-crest player-detail-avatar" aria-hidden="true">
          <span class="material-symbols-outlined">person</span>
        </div>
        <div class="team-detail-copy">
          <span class="team-detail-eyebrow">Pagina do jogador</span>
          <h2>${escapeHtml(player.fullName ?? "-")}</h2>
          <div class="team-detail-meta">
            ${positions.length ? `<span>${escapeHtml(positions.join(" / "))}</span>` : ""}
            ${shirtNumbers.length ? `<span>${escapeHtml(`Camisa ${shirtNumbers.join(", ")}`)}</span>` : ""}
            ${primaryTeam ? `<span>${escapeHtml(primaryTeam.name)}</span>` : ""}
            ${player.nationality ? `<span>${escapeHtml(player.nationality)}</span>` : ""}
          </div>
        </div>
      </div>
      <div class="team-detail-status">
        ${renderTablePill(status.label, status.tone)}
      </div>
    </article>

    <section class="team-detail-stats" aria-label="Resumo do jogador">
      ${renderTeamDetailStat("Idade", age ?? "-", player.birthDate ? formatCompactDate(player.birthDate) : "nascimento nao informado", "cake")}
      ${renderTeamDetailStat("Vinculos", affiliations.length, affiliations.length === 1 ? "equipe cadastrada" : "equipes cadastradas", "groups")}
      ${renderTeamDetailStat("Metricas", playerMetrics.length, `${matchMetricGroups.length} partidas com estatisticas`, "analytics")}
      ${renderTeamDetailStat("Gols", goals ?? "-", assists !== null ? `${assists} assistencias` : "assistencias indisponiveis", "sports_soccer")}
      ${renderTeamDetailStat("Nota media", averageRating ?? "-", "quando a API informar rating", "star")}
    </section>

    <div class="team-detail-grid player-detail-grid">
      ${renderPlayerAffiliationsSection(affiliations)}
      ${renderPlayerMetricSummarySection(playerMetrics)}
      ${renderPlayerMatchMetricsSection(matchMetricGroups)}
    </div>
  `;
}

function getPlayerAffiliations(player) {
  const identityKey = buildPlayerIdentityKey(player);
  return state.lookups.players
    .filter((item) => buildPlayerIdentityKey(item) === identityKey)
    .sort((left, right) => String(resolveTeamName(left.teamId)).localeCompare(String(resolveTeamName(right.teamId))));
}

function getPlayerMetrics(player) {
  const playerIds = new Set(getPlayerAffiliations(player).map((item) => String(item.id)));
  return state.lookups.metrics
    .filter((metric) => metric.playerId && playerIds.has(String(metric.playerId)))
    .sort((left, right) => toTimestamp(right.recordedAtUtc) - toTimestamp(left.recordedAtUtc));
}

function getPlayerMetricTotal(metrics, names) {
  const normalizedNames = names.map((name) => name.toLowerCase());
  const total = metrics
    .filter((metric) => normalizedNames.some((name) => String(metric.name).toLowerCase().includes(name)))
    .reduce((sum, metric) => sum + (Number(metric.value) || 0), 0);

  return total > 0 ? formatMetricNumber(total) : null;
}

function getPlayerMetricAverage(metrics, names) {
  const normalizedNames = names.map((name) => name.toLowerCase());
  const values = metrics
    .filter((metric) => normalizedNames.some((name) => String(metric.name).toLowerCase().includes(name)))
    .map((metric) => Number(metric.value))
    .filter((value) => Number.isFinite(value));

  if (!values.length) {
    return null;
  }

  const average = values.reduce((sum, value) => sum + value, 0) / values.length;
  return formatMetricNumber(average);
}

function renderPlayerAffiliationsSection(affiliations) {
  return `
    <section class="team-detail-panel">
      <header class="team-detail-panel-header">
        <div>
          <span class="team-detail-eyebrow">Vinculos</span>
          <h3>Equipes do jogador</h3>
          <p>Clubes ou selecoes associados ao mesmo atleta.</p>
        </div>
        <span class="team-detail-count">${affiliations.length}</span>
      </header>
      <div class="player-affiliation-list">
        ${affiliations.map((entry) => {
          const teamName = entry.teamName || resolveTeamName(entry.teamId) || "Equipe nao encontrada";
          return `
            <article class="player-detail-affiliation">
              <button type="button" data-team-detail-id="${escapeHtml(String(entry.teamId ?? ""))}">
                <span class="material-symbols-outlined" aria-hidden="true">shield</span>
                <strong>${escapeHtml(teamName)}</strong>
              </button>
              <span>${escapeHtml(entry.position || "Posicao nao informada")}</span>
              <small>${escapeHtml(entry.shirtNumber ? `Camisa ${entry.shirtNumber}` : "Sem numero cadastrado")}</small>
            </article>
          `;
        }).join("")}
      </div>
    </section>
  `;
}

function renderPlayerMetricSummarySection(metrics) {
  const groups = Array.from(metrics.reduce((map, metric) => {
    const key = String(metric.name || "Metrica").trim() || "Metrica";
    if (!map.has(key)) {
      map.set(key, []);
    }
    map.get(key).push(metric);
    return map;
  }, new Map()).entries())
    .map(([name, entries]) => {
      const ordered = entries.sort((left, right) => toTimestamp(right.recordedAtUtc) - toTimestamp(left.recordedAtUtc));
      const values = ordered.map((metric) => Number(metric.value)).filter((value) => Number.isFinite(value));
      const average = values.length ? values.reduce((sum, value) => sum + value, 0) / values.length : null;
      return { name, entries: ordered, latest: ordered[0], average };
    })
    .sort((left, right) => right.entries.length - left.entries.length || left.name.localeCompare(right.name));

  return `
    <section class="team-detail-panel">
      <header class="team-detail-panel-header">
        <div>
          <span class="team-detail-eyebrow">Estatisticas</span>
          <h3>Resumo de metricas</h3>
          <p>Ultimos valores e medias ja salvos para este jogador.</p>
        </div>
        <span class="team-detail-count">${groups.length}</span>
      </header>
      ${groups.length
        ? `<div class="player-metric-list">${groups.slice(0, 12).map((group) => `
            <article class="player-metric-row">
              <div>
                <strong>${escapeHtml(group.name)}</strong>
                <span>${escapeHtml(`${group.entries.length} registro${group.entries.length === 1 ? "" : "s"}`)}</span>
              </div>
              <div>
                <span>Ultimo: ${escapeHtml(formatMetricValue(group.latest))}</span>
                <small>Media: ${escapeHtml(group.average === null ? "-" : `${formatMetricNumber(group.average)} ${group.latest.unit || ""}`.trim())}</small>
              </div>
            </article>
          `).join("")}</div>`
        : `
          <div class="team-match-empty">
            <span class="material-symbols-outlined" aria-hidden="true">bar_chart_off</span>
            <p>Nenhuma metrica foi importada ou cadastrada para este jogador.</p>
          </div>
        `}
    </section>
  `;
}

function getPlayerMatchMetricGroups(metrics) {
  return Array.from(metrics
    .filter((metric) => metric.matchId)
    .reduce((map, metric) => {
      const key = String(metric.matchId);
      if (!map.has(key)) {
        map.set(key, []);
      }
      map.get(key).push(metric);
      return map;
    }, new Map()).entries())
    .map(([matchId, entries]) => ({
      match: state.lookups.matches.find((match) => String(match.id) === matchId),
      entries: entries.sort((left, right) => String(left.name).localeCompare(String(right.name)))
    }))
    .sort((left, right) => toTimestamp(right.match?.matchDateUtc) - toTimestamp(left.match?.matchDateUtc));
}

function renderPlayerMatchMetricsSection(groups) {
  return `
    <section class="team-detail-panel player-detail-wide-panel">
      <header class="team-detail-panel-header">
        <div>
          <span class="team-detail-eyebrow">Partidas</span>
          <h3>Metricas por partida</h3>
          <p>Indicadores vinculados a jogos especificos.</p>
        </div>
        <span class="team-detail-count">${groups.length}</span>
      </header>
      ${groups.length
        ? `<div class="player-match-metric-list">${groups.slice(0, 8).map(({ match, entries }) => `
            <article class="player-match-metric-card">
              <div class="team-match-meta">
                <span>${escapeHtml(match ? formatDateTime(match.matchDateUtc) : "Partida nao encontrada")}</span>
                ${match?.competition ? `<span>${escapeHtml(match.competition)}</span>` : ""}
                ${match ? `<span>${escapeHtml(resolveMatchLabel(match.id) || getMatchScore(match))}</span>` : ""}
              </div>
              <div class="player-match-metric-values">
                ${entries.map((metric) => `
                  <span>
                    <strong>${escapeHtml(metric.name)}</strong>
                    ${escapeHtml(formatMetricValue(metric))}
                  </span>
                `).join("")}
              </div>
            </article>
          `).join("")}</div>`
        : `
          <div class="team-match-empty">
            <span class="material-symbols-outlined" aria-hidden="true">sports_score</span>
            <p>Nenhuma metrica por partida foi salva para este jogador.</p>
          </div>
        `}
    </section>
  `;
}

function renderTeamDetailStat(label, value, helper, icon) {
  return `
    <article class="team-detail-stat">
      <span class="material-symbols-outlined" aria-hidden="true">${icon}</span>
      <div>
        <span>${escapeHtml(label)}</span>
        <strong>${escapeHtml(String(value))}</strong>
        <small>${escapeHtml(helper)}</small>
      </div>
    </article>
  `;
}

function renderTeamMatchSection(title, subtitle, matches, teamId, emptyMessage) {
  return `
    <section class="team-detail-panel">
      <header class="team-detail-panel-header">
        <div>
          <span class="team-detail-eyebrow">Calendario</span>
          <h3>${escapeHtml(title)}</h3>
          <p>${escapeHtml(subtitle)}</p>
        </div>
        <span class="team-detail-count">${matches.length}</span>
      </header>
      ${matches.length
        ? `<div class="team-match-list">${matches.map((match) => renderTeamDetailMatch(match, teamId)).join("")}</div>`
        : `
          <div class="team-match-empty">
            <span class="material-symbols-outlined" aria-hidden="true">event_busy</span>
            <p>${escapeHtml(emptyMessage)}</p>
          </div>
        `}
    </section>
  `;
}

function renderTeamDetailMatch(match, teamId) {
  const homeTeam = state.lookups.teams.find((team) => String(team.id) === String(match.homeTeamId));
  const awayTeam = state.lookups.teams.find((team) => String(team.id) === String(match.awayTeamId));
  const outcome = getTeamMatchOutcome(match, teamId);

  return `
    <article class="team-match-card">
      <div class="team-match-meta">
        <span>${escapeHtml(formatDateTime(match.matchDateUtc))}</span>
        <span>${escapeHtml(match.competition || "Competicao nao informada")}</span>
        ${match.venue ? `<span>${escapeHtml(match.venue)}</span>` : ""}
      </div>
      <div class="team-match-opponents">
        ${renderTeamMatchSide(homeTeam, match.homeTeamId, match.homeTeamName, "Casa")}
        <div class="team-match-score">
          <strong>${escapeHtml(hasMatchScore(match) ? getMatchScore(match) : "x")}</strong>
          <span class="team-match-result team-match-result--${outcome.tone}">${escapeHtml(outcome.label)}</span>
        </div>
        ${renderTeamMatchSide(awayTeam, match.awayTeamId, match.awayTeamName, "Fora")}
      </div>
    </article>
  `;
}

function renderTeamMatchSide(team, teamId, fallbackName, sideLabel) {
  const teamName = team?.name || fallbackName || resolveTeamName(teamId) || "-";
  const fallback = getInitials(team?.shortCode || teamName);

  return `
    <button type="button" class="team-match-side" data-team-detail-id="${escapeHtml(String(teamId ?? ""))}">
      <span class="team-match-side__label">${escapeHtml(sideLabel)}</span>
      <span class="team-match-mini-crest">
        <span>${escapeHtml(fallback)}</span>
        ${team?.crestUrl ? `
          <img
            src="${escapeHtml(team.crestUrl)}"
            alt=""
            loading="lazy"
            referrerpolicy="no-referrer"
            onerror="this.remove()"
          >
        ` : ""}
      </span>
      <strong>${escapeHtml(teamName)}</strong>
    </button>
  `;
}

function getTeamOpponentName(match, teamId) {
  const isHome = String(match.homeTeamId) === String(teamId);
  const opponentId = isHome ? match.awayTeamId : match.homeTeamId;
  const fallbackName = isHome ? match.awayTeamName : match.homeTeamName;
  return fallbackName || resolveTeamName(opponentId) || "Adversario a definir";
}

function formatCompactDate(value) {
  const timestamp = toTimestamp(value);
  if (!Number.isFinite(timestamp)) {
    return "-";
  }

  return new Intl.DateTimeFormat("pt-BR", {
    day: "2-digit",
    month: "short"
  }).format(new Date(timestamp));
}

function getTeamCompletedMatches(teamId) {
  return getTeamMatches(teamId)
    .filter((match) => hasMatchScore(match) && toTimestamp(match.matchDateUtc) <= Date.now())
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

  populateMetricsPlayerFilterOptions();
  populateMetricsMatchFilterOptions();

  populateSelect(
    refs.metricsNameFilter,
    [...new Set(state.lookups.metrics
      .map((metric) => String(metric.name ?? "").trim())
      .filter(Boolean))]
      .sort((left, right) => left.localeCompare(right, "pt-BR"))
      .map((name) => ({ value: name, label: name })),
    "Todos os tipos"
  );

  syncMetricFilterVisibility();
}

function populateMetricsPlayerFilterOptions() {
  const teamId = refs.metricsTeamFilter?.value ?? "";
  const players = teamId
    ? state.lookups.players.filter((player) => String(player.teamId) === teamId)
    : state.lookups.players;
  const playerGroups = teamId
    ? players.map((player) => ({
        ...player,
        identityKey: buildPlayerIdentityKey(player),
        affiliations: [player]
      }))
    : groupPlayersByIdentity(players);

  populateSelect(
    refs.metricsPlayerFilter,
    playerGroups.map((player) => ({
      value: player.affiliations.length > 1 ? `person:${player.identityKey}` : player.id,
      label: `${player.fullName} - ${player.affiliations
        .map((entry) => entry.teamName ?? (resolveTeamName(entry.teamId) || "Sem equipe"))
        .join(" / ")}`
    })),
    teamId ? "Todos os jogadores da equipe" : "Todos os jogadores"
  );
}

function populateMetricsMatchFilterOptions() {
  if (!refs.metricsMatchFilter) {
    return;
  }

  const currentValue = refs.metricsMatchFilter.value;
  const teamIds = new Set();
  if (refs.metricsTeamFilter?.value) {
    teamIds.add(refs.metricsTeamFilter.value);
  } else {
    resolveMetricPlayerFilterIds(refs.metricsPlayerFilter?.value ?? "")
      .forEach((playerId) => {
        const player = state.lookups.players.find((item) => String(item.id) === playerId);
        if (player?.teamId) {
          teamIds.add(String(player.teamId));
        }
      });
  }

  const matches = teamIds.size === 0
    ? state.lookups.matches
    : state.lookups.matches.filter((match) =>
        teamIds.has(String(match.homeTeamId)) ||
        teamIds.has(String(match.awayTeamId)));
  populateSelect(
    refs.metricsMatchFilter,
    matches.map((match) => ({
      value: match.id,
      label: `${match.homeTeamName ?? "-"} x ${match.awayTeamName ?? "-"}`
    })),
    teamIds.size > 0 ? "Todas as partidas da equipe" : "Todas as partidas"
  );

  if (matches.some((match) => String(match.id) === currentValue)) {
    refs.metricsMatchFilter.value = currentValue;
    syncEnhancedSelect(refs.metricsMatchFilter);
  }
}

function syncMetricFilterVisibility() {
  if (!refs.metricsScopeFilter) {
    return;
  }

  const scope = refs.metricsScopeFilter.value;
  const teamField = document.getElementById("metrics-team-filter-field");
  const playerField = document.getElementById("metrics-player-filter-field");
  const matchField = document.getElementById("metrics-match-filter-field");
  const showTeam = !scope || scope === "1" || scope === "2";
  const showPlayer = !scope || scope === "1";
  const showMatch = true;

  teamField?.classList.toggle("is-hidden", !showTeam);
  playerField?.classList.toggle("is-hidden", !showPlayer);
  matchField?.classList.toggle("is-hidden", !showMatch);

  if (!showTeam && refs.metricsTeamFilter.value) {
    refs.metricsTeamFilter.value = "";
    syncEnhancedSelect(refs.metricsTeamFilter);
  }

  if (!showPlayer && refs.metricsPlayerFilter.value) {
    refs.metricsPlayerFilter.value = "";
    syncEnhancedSelect(refs.metricsPlayerFilter);
  }

  if (!showMatch && refs.metricsMatchFilter.value) {
    refs.metricsMatchFilter.value = "";
    syncEnhancedSelect(refs.metricsMatchFilter);
  }

  if (showPlayer) {
    populateMetricsPlayerFilterOptions();
  }
  populateMetricsMatchFilterOptions();
}

function clearMetricsFilters() {
  [
    refs.metricsScopeFilter,
    refs.metricsTeamFilter,
    refs.metricsPlayerFilter,
    refs.metricsMatchFilter,
    refs.metricsNameFilter
  ].forEach((select) => {
    if (!select) {
      return;
    }

    select.value = "";
    syncEnhancedSelect(select);
  });

  populateMetricsPlayerFilterOptions();
  populateMetricsMatchFilterOptions();
  syncMetricFilterVisibility();
  renderManagementResults("metrics");
}

function renderMetricsActiveFilters() {
  if (!refs.metricsActiveFilters) {
    return;
  }

  const filters = [
    getSelectedFilterLabel(refs.metricsScopeFilter, "Escopo"),
    getSelectedFilterLabel(refs.metricsTeamFilter, "Equipe"),
    getSelectedFilterLabel(refs.metricsPlayerFilter, "Jogador"),
    getSelectedFilterLabel(refs.metricsMatchFilter, "Partida"),
    getSelectedFilterLabel(refs.metricsNameFilter, "Métrica")
  ].filter(Boolean);

  refs.metricsActiveFilters.innerHTML = filters.length
    ? `
      <span class="metrics-active-filters__label">Filtros ativos</span>
      ${filters.map((filter) => `
        <span class="metrics-filter-chip">
          <strong>${escapeHtml(filter.label)}:</strong>
          ${escapeHtml(filter.value)}
        </span>
      `).join("")}
    `
    : '<span class="metrics-active-filters__empty">Visão geral de todas as métricas disponíveis.</span>';
}

function getSelectedFilterLabel(select, label) {
  if (!select?.value) {
    return null;
  }

  return {
    label,
    value: select.selectedOptions?.[0]?.textContent?.trim() || select.value
  };
}

function renderMetricsInsights(items) {
  if (!refs.metricsInsights) {
    return;
  }

  const selectedMetricName = refs.metricsNameFilter?.value ?? "";
  const groupedTypes = [...state.management.items.reduce((groups, metric) => {
    const name = String(metric.name ?? "").trim();
    if (!name) {
      return groups;
    }

    const current = groups.get(name) ?? {
      name,
      count: 0,
      scope: metric.scope,
      units: new Set()
    };
    current.count += 1;
    if (metric.unit) {
      current.units.add(metric.unit);
    }
    groups.set(name, current);
    return groups;
  }, new Map()).values()]
    .sort((left, right) => left.name.localeCompare(right.name, "pt-BR"));

  if (!selectedMetricName) {
    refs.metricsInsights.innerHTML = `
      <div class="metrics-insights__header">
        <div>
          <span class="metrics-insights__eyebrow">Cobertura disponível</span>
          <h3>Escolha uma métrica para comparar</h3>
          <p>Os valores só são comparados quando possuem o mesmo tipo e unidade.</p>
        </div>
        <span class="metrics-insights__status">${escapeHtml(String(groupedTypes.length))} tipos</span>
      </div>
      <div class="metric-type-grid">
        ${groupedTypes.map((metric) => `
          <button
            type="button"
            class="metric-type-card"
            data-metric-type="${escapeHtml(metric.name)}"
            aria-label="${escapeHtml(`Analisar ${metric.name}`)}">
            <span class="metric-type-card__icon material-symbols-outlined">${escapeHtml(getMetricIcon(metric.name))}</span>
            <span class="metric-type-card__body">
              <strong>${escapeHtml(metric.name)}</strong>
              <small>${escapeHtml(`${metric.count} registros · ${toMetricScopeLabel(metric.scope)}`)}</small>
            </span>
            <span class="metric-type-card__unit">${escapeHtml([...metric.units].join(", ") || "sem unidade")}</span>
          </button>
        `).join("") || renderMetricInsightEmpty("Nenhum tipo de métrica foi carregado.")}
      </div>
      <p class="metrics-insights__notice">
        A importação atual mantém o valor mais recente por métrica e referência. Por isso esta tela compara o estado atual, não uma série histórica.
      </p>
    `;
    return;
  }

  if (!items.length) {
    refs.metricsInsights.innerHTML = `
      ${renderMetricInsightHeader(selectedMetricName, 0, "Nenhum resultado")}
      ${renderMetricInsightEmpty("Não há registros para esta combinação de filtros. Limpe parte dos filtros ou escolha outra métrica.")}
    `;
    return;
  }

  const units = [...new Set(items.map((item) => String(item.unit ?? "").trim()).filter(Boolean))];
  const numericItems = items.filter((item) => Number.isFinite(Number(item.value)));
  const comparable = units.length <= 1 && numericItems.length === items.length;
  const ascending = isLowerMetricBetter(selectedMetricName);
  const orderedItems = comparable
    ? [...numericItems].sort((left, right) =>
        ascending
          ? Number(left.value) - Number(right.value)
          : Number(right.value) - Number(left.value))
    : [];
  const values = numericItems.map((item) => Number(item.value));
  const minimum = values.length ? Math.min(...values) : 0;
  const maximum = values.length ? Math.max(...values) : 0;
  const average = values.length
    ? values.reduce((total, value) => total + value, 0) / values.length
    : 0;
  const unit = units[0] ?? "";
  const hasTeamContextRisk = items.length > 1 &&
    items.some((item) => Number(item.scope) === 2) &&
    !refs.metricsTeamFilter.value;

  refs.metricsInsights.innerHTML = `
    ${renderMetricInsightHeader(
      selectedMetricName,
      items.length,
      comparable ? (ascending ? "Menor valor é melhor" : "Maior valor é melhor") : "Unidades incompatíveis")}
    ${comparable ? `
      <div class="metric-stat-grid">
        ${renderMetricStat("Mínimo", minimum, unit)}
        ${renderMetricStat("Média", average, unit)}
        ${renderMetricStat("Máximo", maximum, unit)}
      </div>
      <div class="metric-comparison-list">
        ${orderedItems.slice(0, 8).map((item, index) =>
          renderMetricComparisonRow(item, index, orderedItems, ascending)).join("")}
      </div>
      ${orderedItems.length > 8
        ? `<p class="metrics-insights__notice">Mostrando 8 de ${escapeHtml(String(orderedItems.length))} referências. A tabela abaixo contém todos os registros.</p>`
        : ""}
      ${hasTeamContextRisk
        ? `
          <p class="metrics-insights__warning">
            Contexto parcial: as métricas atuais não armazenam competição nem temporada. Esta comparação pode reunir equipes de campeonatos diferentes.
          </p>
        `
        : ""}
    ` : renderMetricInsightEmpty(
      `Esta seleção mistura unidades (${units.join(", ") || "não informadas"}) e não pode ser comparada com segurança.`)}
  `;
}

function renderMetricInsightHeader(name, count, status) {
  return `
    <div class="metrics-insights__header">
      <div>
        <span class="metrics-insights__eyebrow">Análise contextual</span>
        <h3>${escapeHtml(name)}</h3>
        <p>${escapeHtml(`${count} ${count === 1 ? "registro encontrado" : "registros encontrados"}`)}</p>
      </div>
      <span class="metrics-insights__status">${escapeHtml(status)}</span>
    </div>
  `;
}

function renderMetricInsightEmpty(message) {
  return `
    <div class="metrics-insights__empty">
      <span class="material-symbols-outlined">query_stats</span>
      <p>${escapeHtml(message)}</p>
    </div>
  `;
}

function renderMetricStat(label, value, unit) {
  return `
    <div class="metric-stat">
      <span>${escapeHtml(label)}</span>
      <strong>${escapeHtml(formatMetricNumber(value))}</strong>
      <small>${escapeHtml(unit || "sem unidade")}</small>
    </div>
  `;
}

function renderMetricComparisonRow(item, index, orderedItems, ascending) {
  const values = orderedItems.map((entry) => Number(entry.value));
  const minimum = Math.min(...values);
  const maximum = Math.max(...values);
  const range = maximum - minimum;
  const normalized = range === 0
    ? 1
    : ascending
      ? (maximum - Number(item.value)) / range
      : (Number(item.value) - minimum) / range;
  const width = Math.max(8, Math.round(normalized * 100));

  return `
    <div class="metric-comparison-row">
      <span class="metric-comparison-row__rank">${escapeHtml(String(index + 1))}</span>
      <div class="metric-comparison-row__content">
        <div class="metric-comparison-row__label">
          <strong>${escapeHtml(resolveMetricReference(item))}</strong>
          <span>${escapeHtml(formatMetricValue(item))}</span>
        </div>
        <div class="metric-comparison-row__track" aria-hidden="true">
          <span style="width:${width}%"></span>
        </div>
      </div>
    </div>
  `;
}

function formatMetricNumber(value) {
  return new Intl.NumberFormat("pt-BR", {
    maximumFractionDigits: 2
  }).format(Number(value));
}

function isLowerMetricBetter(name) {
  return ["tableposition", "position", "rank", "ranking"]
    .includes(String(name ?? "").replace(/\s+/g, "").toLowerCase());
}

function getMetricIcon(name) {
  const normalizedName = String(name ?? "").toLowerCase();
  if (normalizedName.includes("goal")) {
    return "sports_soccer";
  }
  if (normalizedName.includes("possession")) {
    return "donut_large";
  }
  if (normalizedName.includes("position") || normalizedName.includes("rank")) {
    return "leaderboard";
  }
  if (normalizedName.includes("point")) {
    return "stars";
  }
  return "analytics";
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

function getManagementSummaryCards(entity, items = state.management.items) {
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
    const metricTypes = new Set(items.map((item) => String(item.name ?? "").trim()).filter(Boolean));
    const references = new Set(items.map((item) => item.playerId ?? item.teamId ?? item.matchId).filter(Boolean));
    const latestTimestamp = items.reduce(
      (latest, item) => Math.max(latest, toTimestamp(item.recordedAtUtc)),
      0);
    const latestLabel = latestTimestamp
      ? new Intl.DateTimeFormat("pt-BR", { day: "2-digit", month: "2-digit" })
          .format(new Date(latestTimestamp))
      : "-";
    return [
      { label: "Registros", value: items.length, helper: "filtrados", className: "text-secondary" },
      { label: "Tipos", value: metricTypes.size, helper: "métricas", className: "text-on-surface-variant" },
      { label: "Referências", value: references.size, helper: "entidades", className: "text-secondary" },
      { label: "Atualização", value: latestLabel, helper: "mais recente", className: "text-on-surface-variant" }
    ];
  }

  return [];
}

function groupPlayersByIdentity(players) {
  const groups = new Map();

  players.forEach((player) => {
    const identityKey = buildPlayerIdentityKey(player);
    const existing = groups.get(identityKey);

    if (!existing) {
      groups.set(identityKey, {
        ...player,
        identityKey,
        affiliations: [player]
      });
      return;
    }

    if (!existing.affiliations.some((entry) => String(entry.id) === String(player.id))) {
      existing.affiliations.push(player);
      existing.affiliations.sort((left, right) =>
        String(left.teamName ?? "").localeCompare(String(right.teamName ?? ""), "pt-BR"));
    }
  });

  return Array.from(groups.values()).sort((left, right) =>
    String(left.fullName ?? "").localeCompare(String(right.fullName ?? ""), "pt-BR"));
}

function buildPlayerIdentityKey(player) {
  const normalizedName = String(player.fullName ?? "")
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .trim()
    .toLowerCase()
    .replace(/\s+/g, " ");
  const birthDate = String(player.birthDate ?? "").slice(0, 10);
  return `${normalizedName}|${birthDate || player.id}`;
}

function resolveMetricPlayerFilterIds(filterValue) {
  if (!filterValue) {
    return new Set();
  }

  if (!filterValue.startsWith("person:")) {
    return new Set([filterValue]);
  }

  const identityKey = filterValue.slice("person:".length);
  return new Set(
    state.lookups.players
      .filter((player) => buildPlayerIdentityKey(player) === identityKey)
      .map((player) => String(player.id)));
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
    const scope = refs.metricsScopeFilter.value;
    const teamId = refs.metricsTeamFilter.value;
    const playerFilter = refs.metricsPlayerFilter.value;
    const playerIds = resolveMetricPlayerFilterIds(playerFilter);
    const teamPlayerIds = teamId
      ? new Set(
          state.lookups.players
            .filter((player) => String(player.teamId) === teamId)
            .map((player) => String(player.id)))
      : new Set();
    const matchId = refs.metricsMatchFilter.value;
    const metricName = refs.metricsNameFilter.value.trim();

    return items.filter((item) => {
      const matchesScope = !scope || String(item.scope) === scope;
      const matchesTeam = !teamId ||
        String(item.teamId) === teamId ||
        (item.playerId && teamPlayerIds.has(String(item.playerId)));
      const matchesPlayer = playerIds.size === 0 || playerIds.has(String(item.playerId));
      const matchesMatch = !matchId || String(item.matchId) === matchId;
      const matchesName = !metricName || String(item.name ?? "") === metricName;
      const matchesGlobal = !globalQuery || matchesEntityQuery("metrics", item, globalQuery);
      return matchesScope && matchesTeam && matchesPlayer && matchesMatch && matchesName && matchesGlobal;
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
  return hasMatchScore(match) ? `${match.homeScore} x ${match.awayScore}` : "-";
}

function getMatchStatusMeta(match) {
  if (hasMatchScore(match)) {
    return { label: "Completed", tone: "success" };
  }

  const timestamp = toTimestamp(match.matchDateUtc);
  if (timestamp > Date.now()) {
    return { label: "Scheduled", tone: "warning" };
  }

  return { label: "In Progress", tone: "default" };
}

function hasMatchScore(match) {
  return match.homeScore !== null &&
    match.homeScore !== undefined &&
    match.awayScore !== null &&
    match.awayScore !== undefined;
}

function resolveMetricReference(metric) {
  const matchContext = metric.matchId
    ? resolveMatchLabel(metric.matchId) || "Partida nao encontrada"
    : "";

  if (metric.playerId) {
    const player = resolvePlayerName(metric.playerId) || "Jogador nao encontrado";
    return matchContext ? `${player} - ${matchContext}` : player;
  }

  if (metric.teamId) {
    const team = resolveTeamName(metric.teamId) || "Equipe nao encontrada";
    return matchContext ? `${team} - ${matchContext}` : team;
  }

  if (matchContext) {
    return matchContext;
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
      { label: "Nascimento", value: formatDate(item.birthDate) },
      { label: "Nacionalidade", value: item.nationality || "-" },
      { label: "Altura", value: item.heightCm ? `${item.heightCm} cm` : "-" },
      { label: "Pe preferido", value: item.preferredFoot || "-" },
      { label: "SofaScore ID", value: item.sofaScorePlayerId || "-" }
    ];
  }

  if (entity === "matches") {
    return [
      { label: "Competicao", value: item.competition },
      { label: "Data", value: formatDateTime(item.matchDateUtc) },
      { label: "Placar", value: getMatchScore(item) },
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

function initializeTournamentSimulator(data) {
  state.simulator.data = data;
  state.simulator.winners = {};
  state.simulator.defaultWinners = {};
  state.simulator.thirdGroupOrder = [...WORLD_CUP_GROUPS];
  state.simulator.standingZone = "all";
  state.simulator.lastSelection = null;

  if (data.competitionCode === "WC") {
    state.simulator.activeStep = "groups";
    state.simulator.groups = buildWorldCupGroups(data);
    state.simulator.rounds = buildWorldCupRounds();
    return;
  }

  state.simulator.groups = {};
  state.simulator.activeStep = "standings";
  const championsLeague = buildChampionsLeagueRounds(data);
  state.simulator.rounds = championsLeague.rounds;
  state.simulator.defaultWinners = championsLeague.defaultWinners;
  state.simulator.winners = { ...championsLeague.defaultWinners };
}

function buildWorldCupGroups(data) {
  const teamIndex = buildTournamentTeamIndex(data);
  const groups = {};

  WORLD_CUP_GROUPS.forEach((groupLetter) => {
    const teams = new Map();
    data.matches
      .filter((match) =>
        match.stage === "GROUP_STAGE" &&
        String(match.group ?? "").toUpperCase() === `GROUP_${groupLetter}`)
      .forEach((match) => {
        [match.homeTeamId, match.awayTeamId].forEach((teamId) => {
          const team = teamIndex.get(Number(teamId));
          if (team) {
            teams.set(team.key, team);
          }
        });
      });

    const orderedTeams = Array.from(teams.values())
      .sort((left, right) => left.name.localeCompare(right.name, "pt-BR"));

    while (orderedTeams.length < 4) {
      const pendingNumber = orderedTeams.length + 1;
      orderedTeams.push({
        key: `pending-${groupLetter}-${pendingNumber}`,
        id: null,
        name: "Classificado pendente",
        code: "TBD",
        pending: true
      });
    }

    groups[groupLetter] = orderedTeams.slice(0, 4);
  });

  return groups;
}

function buildTournamentTeamIndex(data) {
  const teams = data.teams ?? [];
  const providerCodeCounts = teams.reduce((counts, team) => {
    const code = normalizeTournamentCode(team.tla);
    if (code) {
      counts.set(code, (counts.get(code) ?? 0) + 1);
    }
    return counts;
  }, new Map());
  const usedCodes = new Set(
    Array.from(providerCodeCounts.entries())
      .filter(([, count]) => count === 1)
      .map(([code]) => code)
  );

  return new Map(teams.map((team) => [
    Number(team.providerId),
    {
      key: `team-${team.providerId}`,
      id: Number(team.providerId),
      name: team.shortName || team.name,
      fullName: team.name,
      code: resolveTournamentDisplayCode(team, providerCodeCounts, usedCodes),
      crestUrl: team.crestUrl,
      pending: false
    }
  ]));
}

function resolveTournamentDisplayCode(team, providerCodeCounts, usedCodes) {
  const backendDisplayCode = normalizeTournamentCode(team.displayCode);
  if (backendDisplayCode) {
    usedCodes.add(backendDisplayCode);
    return backendDisplayCode;
  }

  const providerCode = normalizeTournamentCode(team.tla);
  if (providerCode && providerCodeCounts.get(providerCode) === 1) {
    return providerCode;
  }

  const tokens = String(team.shortName || team.name || "TEAM")
    .split(/\s+/)
    .map(normalizeTournamentCode)
    .filter(Boolean);
  const prefixes = new Set([
    "AC", "AFC", "AS", "CA", "CD", "CF", "CR", "EC", "FC", "FK",
    "PAE", "RB", "RC", "RCD", "SC", "SE", "SK", "SL", "SSC"
  ]);
  const readableToken = tokens.find((token) => !prefixes.has(token)) || tokens[0] || "TEAM";
  const readableCode = readableToken.slice(0, 3);
  if (!usedCodes.has(readableCode)) {
    usedCodes.add(readableCode);
    return readableCode;
  }

  let suffix = 1;
  while (usedCodes.has(`${readableCode}${suffix}`)) {
    suffix += 1;
  }

  const uniqueCode = `${readableCode}${suffix}`;
  usedCodes.add(uniqueCode);
  return uniqueCode;
}

function normalizeTournamentCode(value) {
  return String(value || "")
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/[^a-z0-9]/gi, "")
    .toUpperCase()
    .slice(0, 10);
}

function buildWorldCupRounds() {
  const seed = (group, position) => state.simulator.groups[group]?.[position - 1] ?? null;
  const thirdTeamsByTarget = resolveWorldCupThirdTeams();
  const teamSource = (team) => ({ type: "team", team });
  const winnerSource = (matchId) => ({ type: "winner", matchId });
  const match = (id, left, right) => ({
    id,
    label: id,
    sources: [left, right]
  });

  return [
    {
      id: "ROUND_OF_32",
      label: "32 avos",
      matches: [
        match("M73", teamSource(seed("A", 2)), teamSource(seed("B", 2))),
        match("M74", teamSource(seed("E", 1)), teamSource(thirdTeamsByTarget.E)),
        match("M75", teamSource(seed("F", 1)), teamSource(seed("C", 2))),
        match("M76", teamSource(seed("C", 1)), teamSource(seed("F", 2))),
        match("M77", teamSource(seed("I", 1)), teamSource(thirdTeamsByTarget.I)),
        match("M78", teamSource(seed("E", 2)), teamSource(seed("I", 2))),
        match("M79", teamSource(seed("A", 1)), teamSource(thirdTeamsByTarget.A)),
        match("M80", teamSource(seed("L", 1)), teamSource(thirdTeamsByTarget.L)),
        match("M81", teamSource(seed("D", 1)), teamSource(thirdTeamsByTarget.D)),
        match("M82", teamSource(seed("G", 1)), teamSource(thirdTeamsByTarget.G)),
        match("M83", teamSource(seed("K", 2)), teamSource(seed("L", 2))),
        match("M84", teamSource(seed("H", 1)), teamSource(seed("J", 2))),
        match("M85", teamSource(seed("B", 1)), teamSource(thirdTeamsByTarget.B)),
        match("M86", teamSource(seed("J", 1)), teamSource(seed("H", 2))),
        match("M87", teamSource(seed("K", 1)), teamSource(thirdTeamsByTarget.K)),
        match("M88", teamSource(seed("D", 2)), teamSource(seed("G", 2)))
      ]
    },
    {
      id: "ROUND_OF_16",
      label: "Oitavas",
      matches: [
        match("M89", winnerSource("M74"), winnerSource("M77")),
        match("M90", winnerSource("M73"), winnerSource("M75")),
        match("M91", winnerSource("M76"), winnerSource("M78")),
        match("M92", winnerSource("M79"), winnerSource("M80")),
        match("M93", winnerSource("M83"), winnerSource("M84")),
        match("M94", winnerSource("M81"), winnerSource("M82")),
        match("M95", winnerSource("M86"), winnerSource("M88")),
        match("M96", winnerSource("M85"), winnerSource("M87"))
      ]
    },
    {
      id: "QUARTER_FINALS",
      label: "Quartas",
      matches: [
        match("M97", winnerSource("M89"), winnerSource("M90")),
        match("M98", winnerSource("M93"), winnerSource("M94")),
        match("M99", winnerSource("M91"), winnerSource("M92")),
        match("M100", winnerSource("M95"), winnerSource("M96"))
      ]
    },
    {
      id: "SEMI_FINALS",
      label: "Semifinais",
      matches: [
        match("M101", winnerSource("M97"), winnerSource("M98")),
        match("M102", winnerSource("M99"), winnerSource("M100"))
      ]
    },
    {
      id: "FINAL",
      label: "Final",
      matches: [
        match("M104", winnerSource("M101"), winnerSource("M102"))
      ]
    }
  ];
}

function resolveWorldCupThirdTeams() {
  const qualifyingGroups = state.simulator.thirdGroupOrder.slice(0, 8);
  const key = [...qualifyingGroups].sort().join("");
  const assignment = state.simulator.data.thirdPlaceAssignments?.[key] ?? "";
  const targets = state.simulator.data.thirdPlaceTargetGroups?.length === 8
    ? state.simulator.data.thirdPlaceTargetGroups
    : WORLD_CUP_THIRD_TARGETS;

  return Object.fromEntries(targets.map((target, index) => {
    const sourceGroup = assignment[index];
    return [target, state.simulator.groups[sourceGroup]?.[2] ?? {
      key: `pending-third-${target}`,
      id: null,
      name: "Terceiro colocado pendente",
      code: "3rd",
      pending: true
    }];
  }));
}

function buildChampionsLeagueRounds(data) {
  const teamIndex = buildTournamentTeamIndex(data);
  const stageDefinitions = [
    ["PLAYOFFS", "Playoffs"],
    ["LAST_16", "Oitavas"],
    ["QUARTER_FINALS", "Quartas"],
    ["SEMI_FINALS", "Semifinais"],
    ["FINAL", "Final"]
  ];
  const tiesByStage = new Map();

  stageDefinitions.forEach(([stage, label]) => {
    const matchesByPair = new Map();
    data.matches
      .filter((match) =>
        match.stage === stage &&
        teamIndex.has(Number(match.homeTeamId)) &&
        teamIndex.has(Number(match.awayTeamId)))
      .forEach((match) => {
        const pair = [Number(match.homeTeamId), Number(match.awayTeamId)]
          .sort((left, right) => left - right)
          .join("-");
        const stageMatches = matchesByPair.get(pair) ?? [];
        stageMatches.push(match);
        matchesByPair.set(pair, stageMatches);
      });

    const ties = Array.from(matchesByPair.entries())
      .map(([pair, matches]) => {
        const teamIds = pair.split("-").map(Number);
        const participants = teamIds.map((teamId) => teamIndex.get(teamId)).filter(Boolean);
        return {
          id: `CL-${stage}-${pair}`,
          label: matches.length > 1 ? `${matches.length} jogos` : "Jogo unico",
          participants,
          sourceMatches: matches,
          actualWinner: calculateChampionsLeagueTieWinner(matches, participants)
        };
      })
      .filter((tie) => tie.participants.length === 2)
      .sort((left, right) =>
        Math.min(...left.sourceMatches.map((match) => toTimestamp(match.utcDate))) -
        Math.min(...right.sourceMatches.map((match) => toTimestamp(match.utcDate))));

    if (ties.length > 0) {
      tiesByStage.set(stage, { id: stage, label, ties });
    }
  });

  const availableStages = stageDefinitions
    .map(([stage]) => tiesByStage.get(stage))
    .filter(Boolean);

  for (let index = 0; index < availableStages.length - 1; index++) {
    const current = availableStages[index];
    const next = availableStages[index + 1];

    current.ties.forEach((tie) => {
      const advancingTeam = tie.participants.find((team) =>
        next.ties.some((nextTie) =>
          nextTie.participants.some((participant) => participant.key === team.key)));
      if (advancingTeam) {
        tie.actualWinner = advancingTeam;
      }
    });
  }

  const rounds = availableStages.map((stage, stageIndex) => {
    const previousStage = availableStages[stageIndex - 1];
    return {
      id: stage.id,
      label: stage.label,
      matches: stage.ties.map((tie) => ({
        id: tie.id,
        label: tie.label,
        sources: tie.participants.map((team) => {
          const sourceTie = previousStage?.ties.find((previousTie) =>
            previousTie.participants.some((participant) => participant.key === team.key));
          return sourceTie
            ? { type: "winner", matchId: sourceTie.id }
            : { type: "team", team };
        })
      }))
    };
  });

  const defaultWinners = {};
  availableStages.forEach((stage) => {
    stage.ties.forEach((tie) => {
      if (tie.actualWinner) {
        defaultWinners[tie.id] = tie.actualWinner.key;
      }
    });
  });

  return { rounds, defaultWinners };
}

function calculateChampionsLeagueTieWinner(matches, participants) {
  const totals = new Map(participants.map((team) => [team.id, 0]));

  matches.forEach((match) => {
    if (Number.isFinite(match.homeScore)) {
      totals.set(Number(match.homeTeamId), (totals.get(Number(match.homeTeamId)) ?? 0) + match.homeScore);
    }
    if (Number.isFinite(match.awayScore)) {
      totals.set(Number(match.awayTeamId), (totals.get(Number(match.awayTeamId)) ?? 0) + match.awayScore);
    }
  });

  if (totals.get(participants[0].id) !== totals.get(participants[1].id)) {
    return totals.get(participants[0].id) > totals.get(participants[1].id)
      ? participants[0]
      : participants[1];
  }

  const latestMatch = [...matches].sort((left, right) =>
    toTimestamp(right.utcDate) - toTimestamp(left.utcDate))[0];
  if (latestMatch?.winner === "HOME_TEAM") {
    return participants.find((team) => team.id === Number(latestMatch.homeTeamId)) ?? null;
  }
  if (latestMatch?.winner === "AWAY_TEAM") {
    return participants.find((team) => team.id === Number(latestMatch.awayTeamId)) ?? null;
  }

  return null;
}

function resolveTournamentRounds() {
  const resolvedMatches = new Map();

  const rounds = state.simulator.rounds.map((round) => ({
    ...round,
    matches: round.matches.map((match) => {
      const participants = match.sources.map((source) => {
        if (source.type === "team") {
          return source.team;
        }

        const parent = resolvedMatches.get(source.matchId);
        const selectedTeamKey = state.simulator.winners[source.matchId];
        return parent?.participants.find((team) => team?.key === selectedTeamKey) ?? null;
      });

      const validTeamKeys = participants.filter(Boolean).map((team) => team.key);
      if (!validTeamKeys.includes(state.simulator.winners[match.id])) {
        delete state.simulator.winners[match.id];
      }

      const resolvedMatch = { ...match, participants };
      resolvedMatches.set(match.id, resolvedMatch);
      return resolvedMatch;
    })
  }));

  return rounds;
}

function animateWorldCupGroupPosition(group, currentIndex, targetIndex) {
  const teams = state.simulator.groups[group];
  if (
    !teams
    || currentIndex < 0
    || currentIndex >= teams.length
    || targetIndex < 0
    || targetIndex >= teams.length
    || currentIndex === targetIndex
  ) {
    return;
  }

  const groupElement = Array.from(
    refs.simulatorContent.querySelectorAll("[data-world-cup-group]"))
    .find((element) => element.dataset.worldCupGroup === group);
  if (groupElement?.classList.contains("is-animating")) {
    return;
  }

  const previousPositions = new Map(
    Array.from(groupElement?.querySelectorAll("[data-team-key]") ?? [])
      .map((element) => [element.dataset.teamKey, element.getBoundingClientRect()]));
  const movedTeam = teams[currentIndex];
  const displacedTeam = teams[targetIndex];

  [teams[currentIndex], teams[targetIndex]] = [teams[targetIndex], teams[currentIndex]];
  state.simulator.rounds = buildWorldCupRounds();
  renderTournamentSimulator();

  const updatedGroup = Array.from(
    refs.simulatorContent.querySelectorAll("[data-world-cup-group]"))
    .find((element) => element.dataset.worldCupGroup === group);
  const status = document.getElementById("group-swap-status");
  if (status) {
    status.textContent = `${movedTeam.name} agora está em ${targetIndex + 1}º e ${displacedTeam.name} em ${currentIndex + 1}º no Grupo ${group}.`;
  }

  if (
    !updatedGroup
    || previousPositions.size === 0
    || window.matchMedia("(prefers-reduced-motion: reduce)").matches
    || typeof Element.prototype.animate !== "function"
  ) {
    return;
  }

  const buttons = Array.from(updatedGroup.querySelectorAll("[data-group-position]"));
  const animations = [];
  updatedGroup.classList.add("is-animating");
  updatedGroup.setAttribute("aria-busy", "true");
  buttons.forEach((button) => {
    button.disabled = true;
  });

  Array.from(updatedGroup.querySelectorAll("[data-team-key]")).forEach((element) => {
    const previous = previousPositions.get(element.dataset.teamKey);
    if (!previous) {
      return;
    }

    const current = element.getBoundingClientRect();
    const offsetX = previous.left - current.left;
    const offsetY = previous.top - current.top;
    if (offsetX === 0 && offsetY === 0) {
      return;
    }

    element.classList.add("is-swapping");
    animations.push(element.animate(
      [
        { transform: `translate(${offsetX}px, ${offsetY}px)`, zIndex: 2 },
        { transform: "translate(0, 0)", zIndex: 2 }
      ],
      {
        duration: 320,
        easing: "cubic-bezier(0.22, 1, 0.36, 1)"
      }));
  });

  Promise.allSettled(animations.map((animation) => animation.finished))
    .finally(() => {
      updatedGroup.classList.remove("is-animating");
      updatedGroup.removeAttribute("aria-busy");
      updatedGroup.querySelectorAll("[data-team-key]").forEach((element) => {
        element.classList.remove("is-swapping");
      });
      buttons.forEach((button) => {
        button.disabled = false;
      });
    });
}

function moveWorldCupThirdGroup(index, direction) {
  const targetIndex = index + direction;
  if (targetIndex < 0 || targetIndex >= state.simulator.thirdGroupOrder.length) {
    return;
  }

  const order = state.simulator.thirdGroupOrder;
  [order[index], order[targetIndex]] = [order[targetIndex], order[index]];
  state.simulator.rounds = buildWorldCupRounds();
  renderTournamentSimulator();
}

function renderTournamentSimulator() {
  const data = state.simulator.data;
  if (!data) {
    return;
  }

  try {
    refs.simulatorContent.className = "simulator-layout";
    refs.simulatorContent.innerHTML = data.competitionCode === "WC"
      ? renderWorldCupSimulator(data)
      : renderChampionsLeagueSimulator(data);
    refs.simulatorResetButton.disabled = false;
  } catch (error) {
    refs.simulatorContent.className = "simulator-error";
    refs.simulatorContent.innerHTML = `
      <strong>Os dados do torneio nao formam uma chave valida</strong>
      <span>${escapeHtml(error?.message ?? "Formato inesperado.")}</span>
    `;
  }
}

function renderWorldCupSimulator(data) {
  const groups = WORLD_CUP_GROUPS.map((group) => renderWorldCupGroup(group)).join("");
  const thirds = state.simulator.thirdGroupOrder
    .map((group, index) => renderWorldCupThirdRow(group, index))
    .join("");
  const activeStep = ["groups", "thirds", "bracket"].includes(state.simulator.activeStep)
    ? state.simulator.activeStep
    : "groups";
  const steps = [
    { id: "groups", number: "01", title: "Classifique os grupos", detail: "Defina as quatro posições" },
    { id: "thirds", number: "02", title: "Ordene os terceiros", detail: "Oito seleções avançam" },
    { id: "bracket", number: "03", title: "Simule a chave", detail: "Escolha cada vencedor" }
  ];
  let workspace;

  if (activeStep === "groups") {
    workspace = `
      <section class="simulator-panel">
        <div class="simulator-panel-header">
          <div>
            <span class="simulator-panel-eyebrow">Etapa 1 de 3</span>
            <h3 class="simulator-panel-title">Como terminou cada grupo?</h3>
          </div>
          <p class="simulator-note">Escolha a posição final de cada seleção. As duas primeiras vagas avançam diretamente.</p>
        </div>
        ${renderQualificationLegend([
          { tone: "direct", label: "1o e 2o", detail: "Classificacao direta" },
          { tone: "playoff", label: "3o lugar", detail: "Disputa entre terceiros" },
          { tone: "eliminated", label: "4o lugar", detail: "Eliminado" }
        ])}
        <div class="world-cup-groups">${groups}</div>
        ${renderSimulatorStepActions(null, "thirds", "Continuar para os terceiros")}
      </section>
    `;
  } else if (activeStep === "thirds") {
    workspace = `
      <section class="simulator-panel">
        <div class="simulator-panel-header">
          <div>
            <span class="simulator-panel-eyebrow">Etapa 2 de 3</span>
            <h3 class="simulator-panel-title">Quais foram os melhores terceiros?</h3>
          </div>
          <p class="simulator-note">Coloque os melhores desempenhos no topo. Os oito itens destacados seguem para a matriz oficial da FIFA.</p>
        </div>
        ${renderQualificationLegend([
          { tone: "direct", label: "Top 8", detail: "Avanca ao mata-mata" },
          { tone: "eliminated", label: "9o ao 12o", detail: "Eliminado" }
        ])}
        <div class="third-place-list">${thirds}</div>
        ${renderSimulatorStepActions("groups", "bracket", "Montar a chave oficial")}
      </section>
    `;
  } else {
    workspace = `
      ${renderBracketPanel(
        "Etapa 3 de 3",
        "Escolha quem avança",
        "A chave M73-M104 já respeita o regulamento. Clique em uma seleção em cada confronto para levá-la à fase seguinte.",
        resolveTournamentRounds())}
    `;
  }

  return `
    ${renderSimulatorOverview(
      "FIFA World Cup 2026",
      "Você define a classificação; o sistema aplica automaticamente a matriz oficial dos oito melhores terceiros.",
      data)}
    <span id="group-swap-status" class="sr-only" aria-live="polite"></span>
    <div id="simulator-workspace">
      ${renderSimulatorStepper(steps, activeStep)}
      ${workspace}
    </div>
  `;
}

function renderWorldCupGroup(group) {
  const teams = state.simulator.groups[group] ?? [];
  return `
    <article class="world-cup-group" data-world-cup-group="${escapeHtml(group)}">
      <h4>Grupo ${escapeHtml(group)}</h4>
      ${teams.map((team, index) => {
        const positionMeta = getWorldCupPositionMeta(index);
        return `
        <div
          class="ranking-team ${positionMeta.className}"
          data-team-key="${escapeHtml(team.key)}">
          <span class="ranking-team-identity">
            ${renderTournamentTeamCrest(team)}
            <span class="ranking-team-copy">
              <strong>${escapeHtml(team.name)}</strong>
              <span class="ranking-team-meta">
                <span>${escapeHtml(team.code)}</span>
                <span class="qualification-tag qualification-tag--${positionMeta.tone}">
                  ${escapeHtml(positionMeta.label)}
                </span>
              </span>
            </span>
          </span>
          <div class="ranking-position-control">
            <span class="ranking-position-label">Posição</span>
            <span
              class="ranking-position-options"
              role="group"
              aria-label="Posição de ${escapeHtml(team.name)} no Grupo ${escapeHtml(group)}">
              ${teams.map((_, positionIndex) => `
                <button
                  type="button"
                  class="ranking-position-button${positionIndex === index ? " is-active" : ""}"
                  data-group="${escapeHtml(group)}"
                  data-group-index="${index}"
                  data-group-position="${positionIndex}"
                  aria-label="Definir ${escapeHtml(team.name)} como ${positionIndex + 1}º do Grupo ${escapeHtml(group)}"
                  aria-pressed="${positionIndex === index}">
                  ${positionIndex + 1}º
                </button>
              `).join("")}
            </span>
          </div>
        </div>
      `;
      }).join("")}
    </article>
  `;
}

function renderWorldCupThirdRow(group, index) {
  const team = state.simulator.groups[group]?.[2];
  const qualified = index < 8;
  return `
    <div class="third-place-row ${qualified ? "is-qualified" : "is-eliminated"}">
      <span class="ranking-position">${index + 1}</span>
      <span class="ranking-team-identity">
        ${renderTournamentTeamCrest(team)}
        <span class="ranking-team-copy">
          <strong>3o ${escapeHtml(group)} - ${escapeHtml(team?.name ?? "Pendente")}</strong>
          <span>${qualified ? "Classificado" : "Eliminado"}</span>
        </span>
      </span>
      <span class="qualification-tag qualification-tag--${qualified ? "direct" : "eliminated"}">
        ${qualified ? "Avanca" : "Fora"}
      </span>
      <span class="ranking-actions">
        <button
          type="button"
          class="ranking-move"
          data-third-index="${index}"
          data-third-move="-1"
          aria-label="Subir terceiro colocado do Grupo ${escapeHtml(group)}"
          ${index === 0 ? "disabled" : ""}>
          <span class="material-symbols-outlined">keyboard_arrow_up</span>
        </button>
        <button
          type="button"
          class="ranking-move"
          data-third-index="${index}"
          data-third-move="1"
          aria-label="Descer terceiro colocado do Grupo ${escapeHtml(group)}"
          ${index === state.simulator.thirdGroupOrder.length - 1 ? "disabled" : ""}>
          <span class="material-symbols-outlined">keyboard_arrow_down</span>
        </button>
      </span>
    </div>
  `;
}

function getWorldCupPositionMeta(index) {
  if (index < 2) {
    return {
      className: "is-direct",
      tone: "direct",
      label: "Direto"
    };
  }

  if (index === 2) {
    return {
      className: "is-playoff",
      tone: "playoff",
      label: "3o lugar"
    };
  }

  return {
    className: "is-eliminated",
    tone: "eliminated",
    label: "Eliminado"
  };
}

function renderTournamentTeamCrest(team) {
  const code = team?.code || "TBD";
  return `
    <span class="ranking-team-crest-shell" aria-hidden="true">
      <span class="ranking-team-crest-fallback">${escapeHtml(code)}</span>
      ${team?.crestUrl ? `
        <img
          class="ranking-team-crest"
          src="${escapeHtml(team.crestUrl)}"
          alt=""
          loading="lazy"
          referrerpolicy="no-referrer"
          onerror="this.remove()">
      ` : ""}
    </span>
  `;
}

function renderChampionsLeagueSimulator(data) {
  const standings = (data.standings ?? []).slice(0, 36);
  const teamIndex = buildTournamentTeamIndex(data);
  const activeStep = standings.length > 0 && state.simulator.activeStep === "standings"
    ? "standings"
    : "bracket";
  const zoneCounts = standings.reduce((counts, standing) => {
    const meta = getChampionsLeagueStandingMeta(standing.position);
    counts[meta.zone] = (counts[meta.zone] ?? 0) + 1;
    return counts;
  }, { direct: 0, playoff: 0, eliminated: 0 });
  const selectedZone = ["all", "direct", "playoff", "eliminated"].includes(state.simulator.standingZone)
    ? state.simulator.standingZone
    : "all";
  const visibleStandings = selectedZone === "all"
    ? standings
    : standings.filter((standing) => getChampionsLeagueStandingMeta(standing.position).zone === selectedZone);
  const steps = [
    { id: "standings", number: "01", title: "Entenda os seeds", detail: "Classificação da fase de liga" },
    { id: "bracket", number: "02", title: "Simule o mata-mata", detail: "Chave oficial publicada" }
  ];
  const standingsPanel = standings.length > 0
    ? `
      <section class="simulator-panel">
        <div class="simulator-panel-header">
          <div>
            <span class="simulator-panel-eyebrow">Etapa 1 de 2</span>
            <h3 class="simulator-panel-title">Classificação da fase de liga</h3>
          </div>
          <p class="simulator-note">Do 1º ao 8º lugar, os clubes avançam às oitavas. Do 9º ao 24º, disputam os playoffs.</p>
        </div>
        ${renderQualificationLegend([
          { tone: "direct", label: "1o ao 8o", detail: "Oitavas de final" },
          { tone: "playoff", label: "9o ao 24o", detail: "Playoffs" },
          { tone: "eliminated", label: "25o ao 36o", detail: "Eliminados" }
        ])}
        ${renderStandingZoneFilters(zoneCounts, selectedZone)}
        <div class="standings-strip">
          ${visibleStandings.map((standing) => {
            const team = teamIndex.get(Number(standing.teamId)) ?? {
              name: standing.teamName,
              code: standing.teamTla || String(standing.teamName).slice(0, 3).toUpperCase()
            };
            const qualification = getChampionsLeagueStandingMeta(standing.position);
            return `
              <article class="standing-seed is-${qualification.zone}">
                <span class="standing-position">${standing.position}</span>
                ${renderTournamentTeamCrest(team)}
                <span class="standing-team-copy">
                  <strong>${escapeHtml(standing.teamName)}</strong>
                  <span>${standing.points} pts</span>
                </span>
                <span class="qualification-tag qualification-tag--${qualification.tone}">
                  ${escapeHtml(qualification.label)}
                </span>
              </article>
            `;
          }).join("") || `
            <div class="simulator-zone-empty">
              Nenhuma equipe disponivel nesta zona.
            </div>
          `}
        </div>
        ${renderSimulatorStepActions(null, "bracket", "Ir para o mata-mata")}
      </section>
    `
    : "";
  const bracketPanel = `
    ${renderBracketPanel(
      "Etapa 2 de 2",
      "Chave oficial e simulação",
      "Os resultados reais aparecem como ponto de partida. Clique em outro clube para testar um caminho alternativo.",
      resolveTournamentRounds())}
  `;

  return `
    ${renderSimulatorOverview(
      "UEFA Champions League",
      "A classificação explica os seeds; os confrontos seguem a chave oficial publicada pela API.",
      data)}
    <div id="simulator-workspace">
      ${renderSimulatorStepper(standings.length > 0 ? steps : steps.slice(1), activeStep)}
      ${activeStep === "standings" ? standingsPanel : bracketPanel}
    </div>
  `;
}

function getChampionsLeagueStandingMeta(position) {
  if (position <= 8) {
    return {
      zone: "direct",
      tone: "direct",
      label: "Oitavas"
    };
  }

  if (position <= 24) {
    return {
      zone: "playoff",
      tone: "playoff",
      label: "Playoff"
    };
  }

  return {
    zone: "eliminated",
    tone: "eliminated",
    label: "Eliminado"
  };
}

function renderStandingZoneFilters(counts, selectedZone) {
  const filters = [
    {
      id: "all",
      label: "Todos",
      count: Number(counts.direct ?? 0) + Number(counts.playoff ?? 0) + Number(counts.eliminated ?? 0)
    },
    { id: "direct", label: "Classificados", count: counts.direct ?? 0 },
    { id: "playoff", label: "Playoffs", count: counts.playoff ?? 0 },
    { id: "eliminated", label: "Eliminados", count: counts.eliminated ?? 0 }
  ];

  return `
    <div class="standing-zone-filters" role="group" aria-label="Filtrar classificacao por zona">
      ${filters.map((filter) => `
        <button
          type="button"
          class="standing-zone-filter standing-zone-filter--${filter.id}${selectedZone === filter.id ? " is-active" : ""}"
          data-standing-zone="${filter.id}"
          aria-pressed="${selectedZone === filter.id}">
          <span>${escapeHtml(filter.label)}</span>
          <strong>${escapeHtml(String(filter.count))}</strong>
        </button>
      `).join("")}
    </div>
  `;
}

function renderQualificationLegend(items) {
  return `
    <div class="qualification-legend" aria-label="Legenda das zonas de classificacao">
      ${items.map((item) => `
        <span class="qualification-legend-item qualification-legend-item--${item.tone}">
          <span class="qualification-legend-dot" aria-hidden="true"></span>
          <strong>${escapeHtml(item.label)}</strong>
          <span>${escapeHtml(item.detail)}</span>
        </span>
      `).join("")}
    </div>
  `;
}

function renderSimulatorStepper(steps, activeStep) {
  const activeIndex = Math.max(0, steps.findIndex((step) => step.id === activeStep));
  return `
    <nav class="simulator-stepper" style="--step-count:${steps.length}" aria-label="Etapas do simulador">
      ${steps.map((step, index) => `
        <button
          type="button"
          class="simulator-step${step.id === activeStep ? " is-active" : ""}${index < activeIndex ? " is-complete" : ""}"
          data-simulator-step="${escapeHtml(step.id)}"
          aria-current="${step.id === activeStep ? "step" : "false"}">
          <span class="simulator-step-number">
            ${index < activeIndex
              ? '<span class="material-symbols-outlined" aria-hidden="true">check</span>'
              : escapeHtml(step.number)}
          </span>
          <span class="simulator-step-copy">
            <strong>${escapeHtml(step.title)}</strong>
            <span>${escapeHtml(step.detail)}</span>
          </span>
        </button>
      `).join("")}
    </nav>
  `;
}

function renderSimulatorStepActions(previousStep, nextStep, nextLabel) {
  return `
    <div class="simulator-step-actions">
      <span>
        ${previousStep ? `
          <button type="button" class="stitch-ghost-action" data-simulator-step="${escapeHtml(previousStep)}">
            <span class="material-symbols-outlined text-[18px]">arrow_back</span>
            Voltar
          </button>
        ` : ""}
      </span>
      <span>
        ${nextStep ? `
          <button type="button" class="stitch-primary-inline" data-simulator-step="${escapeHtml(nextStep)}">
            ${escapeHtml(nextLabel ?? "Continuar")}
            <span class="material-symbols-outlined text-[18px]">arrow_forward</span>
          </button>
        ` : ""}
      </span>
    </div>
  `;
}

function renderSimulatorOverview(title, description, data) {
  const source = data.fromCache ? "Cache PostgreSQL" : "API externa";
  const selectedWinners = Object.keys(state.simulator.winners).length;
  return `
    <section class="simulator-panel simulator-overview">
      <div class="simulator-overview-main">
        <span class="simulator-overview-icon" aria-hidden="true">
          <span class="material-symbols-outlined">emoji_events</span>
        </span>
        <div class="simulator-overview-copy">
          <span class="simulator-panel-eyebrow">${escapeHtml(data.competitionCode)} ${escapeHtml(String(data.season))}</span>
          <h3 class="simulator-panel-title">${escapeHtml(title)}</h3>
          <p class="simulator-note">${escapeHtml(description)}</p>
        </div>
      </div>
      <div class="simulator-overview-side">
        <span class="simulator-source-badge">
          <span class="material-symbols-outlined text-[15px]">database</span>
          ${escapeHtml(source)}
        </span>
        <div class="simulator-overview-stats" aria-label="Resumo dos dados do torneio">
          <span><strong>${escapeHtml(String(data.teams?.length ?? 0))}</strong> equipes</span>
          <span><strong>${escapeHtml(String(data.matches?.length ?? 0))}</strong> partidas</span>
          <span><strong>${escapeHtml(String(selectedWinners))}</strong> escolhas</span>
        </div>
      </div>
    </section>
  `;
}

function renderBracketPanel(eyebrow, title, description, rounds) {
  const finalMatch = rounds.at(-1)?.matches?.[0];
  const championKey = finalMatch ? state.simulator.winners[finalMatch.id] : null;
  const champion = finalMatch?.participants.find((team) => team?.key === championKey);
  const allMatches = rounds.flatMap((round) => round.matches);
  const resolvedMatches = allMatches.filter((match) => {
    const selectedKey = state.simulator.winners[match.id];
    return selectedKey && match.participants.some((team) => team?.key === selectedKey);
  }).length;
  const progress = allMatches.length
    ? Math.round((resolvedMatches / allMatches.length) * 100)
    : 0;

  return `
    <section class="simulator-panel">
      <div class="simulator-panel-header">
        <div>
          <span class="simulator-panel-eyebrow">${escapeHtml(eyebrow)}</span>
          <h3 class="simulator-panel-title">${escapeHtml(title)}</h3>
        </div>
        <p class="simulator-note">${escapeHtml(description)}</p>
      </div>
      ${renderQualificationLegend([
        { tone: "direct", label: "Avanca", detail: "Vencedor escolhido" },
        { tone: "eliminated", label: "Eliminado", detail: "Perde o confronto" },
        { tone: "pending", label: "Em disputa", detail: "Aguardando escolha" }
      ])}
      <div class="bracket-progress" aria-label="${resolvedMatches} de ${allMatches.length} confrontos definidos">
        <div>
          <span>Progresso da simulacao</span>
          <strong>${resolvedMatches} de ${allMatches.length} confrontos</strong>
        </div>
        <div class="bracket-progress-track">
          <span style="width:${progress}%"></span>
        </div>
        <span class="bracket-progress-value">${progress}%</span>
      </div>
      <div class="bracket-scroll custom-scrollbar">
        <div class="tournament-bracket">
          ${rounds.map((round, index) => `
            <div class="bracket-round bracket-round--${getBracketRoundTone(index, rounds.length)}">
              <h4 class="bracket-round-title">${escapeHtml(round.label)}</h4>
              ${round.matches.map(renderBracketMatch).join("")}
            </div>
          `).join("")}
        </div>
      </div>
      ${champion ? `
        <div class="champion-card mt-lg" role="status">
          <span class="champion-card-trophy material-symbols-outlined" aria-hidden="true">emoji_events</span>
          ${renderTournamentTeamCrest(champion)}
          <span class="champion-card-copy">
            <span>Campeao da simulacao</span>
            <strong>${escapeHtml(champion.name)}</strong>
            <span>O caminho foi concluido. Troque qualquer vencedor para testar outro cenario.</span>
          </span>
        </div>
      ` : ""}
    </section>
  `;
}

function renderBracketMatch(match) {
  const selectedKey = state.simulator.winners[match.id];
  const resolved = selectedKey && match.participants.some((team) => team?.key === selectedKey);
  return `
    <article class="bracket-match${resolved ? " is-resolved" : ""}">
      <div class="bracket-match-id">
        <span>${escapeHtml(match.label)}</span>
        <span>${resolved ? "Definido" : escapeHtml(match.id)}</span>
      </div>
      ${match.participants.map((team, index) => renderBracketTeam(match, team, index)).join("")}
    </article>
  `;
}

function renderBracketTeam(match, team, index) {
  if (!team) {
    return `
      <button type="button" class="bracket-team" disabled>
        <span class="bracket-team-code">TBD</span>
        <span class="bracket-team-name">Aguardando vencedor</span>
      </button>
    `;
  }

  const selected = state.simulator.winners[match.id] === team.key;
  const hasWinner = Boolean(state.simulator.winners[match.id]);
  const eliminated = hasWinner && !selected;
  const justSelected = selected &&
    state.simulator.lastSelection?.matchId === match.id &&
    state.simulator.lastSelection?.teamKey === team.key;
  return `
    <button
      type="button"
      class="bracket-team${selected ? " is-winner" : ""}${eliminated ? " is-eliminated" : ""}${justSelected ? " is-just-selected" : ""}"
      data-bracket-match="${escapeHtml(match.id)}"
      data-team-key="${escapeHtml(team.key)}"
      aria-pressed="${selected}"
      aria-label="Selecionar ${escapeHtml(team.name)} como vencedor de ${escapeHtml(match.id)}"
      ${team.pending ? "disabled" : ""}>
      <span class="bracket-team-code">
        <span class="bracket-team-fallback">${escapeHtml(team.code || String(index + 1))}</span>
        ${team.crestUrl ? `
          <img
            class="bracket-team-crest"
            src="${escapeHtml(team.crestUrl)}"
            alt=""
            loading="lazy"
            referrerpolicy="no-referrer"
            onerror="this.remove()">
        ` : ""}
      </span>
      <span class="bracket-team-name">${escapeHtml(team.name)}</span>
      <span class="bracket-team-status">
        <span class="material-symbols-outlined" aria-hidden="true">${selected ? "check_circle" : eliminated ? "cancel" : "touch_app"}</span>
        ${selected ? "Avanca" : eliminated ? "Eliminado" : "Escolher"}
      </span>
    </button>
  `;
}

function getBracketRoundTone(index, totalRounds) {
  if (index === totalRounds - 1) {
    return "final";
  }

  if (index === totalRounds - 2) {
    return "semifinal";
  }

  if (index === totalRounds - 3) {
    return "quarter";
  }

  return "opening";
}

function isAuthenticated() {
  return Boolean(state.user);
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
  refs.status.style.color = isError ? "#b3261e" : "#435047";
}

function setOutput(payload) {
  const safePayload = sanitizeOutput(payload);
  refs.output.textContent = typeof safePayload === "string"
    ? safePayload
    : JSON.stringify(safePayload, null, 2);
}

function sanitizeOutput(value) {
  if (Array.isArray(value)) {
    return value.map(sanitizeOutput);
  }

  if (!value || typeof value !== "object") {
    return value;
  }

  return Object.fromEntries(Object.entries(value).map(([key, entryValue]) => {
    const normalizedKey = key.toLowerCase();
    const isSensitive = ["token", "password", "secret", "authorization", "apitoken"]
      .some((term) => normalizedKey.includes(term));

    return [key, isSensitive ? "[REDACTED]" : sanitizeOutput(entryValue)];
  }));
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
