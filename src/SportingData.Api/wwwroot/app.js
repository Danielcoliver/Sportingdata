const state = {
  token: localStorage.getItem("sportingdata-token") ?? "",
  user: parseStoredUser(),
  activeScreen: "dashboard-screen",
  lastCollectionName: "",
  lastCollection: []
};

const refs = {
  authView: document.getElementById("auth-view"),
  workspaceView: document.getElementById("workspace-view"),
  status: document.getElementById("status"),
  output: document.getElementById("response-output"),
  sessionUser: document.getElementById("session-user"),
  sessionEmail: document.getElementById("session-email"),
  sessionRole: document.getElementById("session-role"),
  tokenPreview: document.getElementById("token-preview"),
  screenTitle: document.getElementById("screen-title"),
  dataViewTitle: document.getElementById("data-view-title"),
  dataViewCount: document.getElementById("data-view-count"),
  dataRenderer: document.getElementById("data-renderer"),
  statTeams: document.getElementById("stat-teams"),
  statPlayers: document.getElementById("stat-players"),
  statMatches: document.getElementById("stat-matches"),
  statMetrics: document.getElementById("stat-metrics")
};

const screenTitles = {
  "dashboard-screen": "Dashboard",
  "import-screen": "Importacao",
  "explorer-screen": "Explorador",
  "team-screen": "Cadastro"
};

setupAuthTabs();
setupNavigation();
setupForms();
setupActions();
syncUi();

function parseStoredUser() {
  try {
    return JSON.parse(localStorage.getItem("sportingdata-user") ?? "null");
  } catch {
    return null;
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

function toRoleLabel(roleValue) {
  const roles = {
    1: "Analista",
    2: "Tecnico",
    3: "Diretoria",
    4: "Administrador"
  };

  return roles[roleValue] ?? roleValue ?? "Desconhecido";
}

function syncUi() {
  const isAuthenticated = Boolean(state.token && state.user);

  refs.authView.classList.toggle("is-hidden", isAuthenticated);
  refs.workspaceView.classList.toggle("is-hidden", !isAuthenticated);

  if (!isAuthenticated) {
    refs.sessionUser.textContent = "Nao autenticado";
    refs.sessionEmail.textContent = "Sem usuario";
    refs.sessionRole.textContent = "Sem perfil";
    refs.tokenPreview.textContent = "Token indisponivel";
    return;
  }

  refs.sessionUser.textContent = state.user.fullName;
  refs.sessionEmail.textContent = state.user.email;
  refs.sessionRole.textContent = toRoleLabel(state.user.role);
  refs.tokenPreview.textContent = `${state.token.slice(0, 56)}...`;
  setActiveScreen(state.activeScreen);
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
  state.lastCollection = [];
  state.lastCollectionName = "";
  localStorage.removeItem("sportingdata-token");
  localStorage.removeItem("sportingdata-user");
  refs.statTeams.textContent = "0";
  refs.statPlayers.textContent = "0";
  refs.statMatches.textContent = "0";
  refs.statMetrics.textContent = "0";
  refs.dataRenderer.innerHTML = "";
  refs.dataRenderer.className = "data-renderer empty-state";
  refs.dataRenderer.textContent = "Carregue uma colecao para visualizar os registros da API.";
  refs.dataViewTitle.textContent = "Nenhuma colecao carregada";
  refs.dataViewCount.textContent = "0 itens";
  setStatus("Sessao encerrada.");
  setOutput("Sessao limpa.");
  syncUi();
}

async function apiRequest(path, options = {}, requiresAuth = true) {
  const headers = {
    "Content-Type": "application/json",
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
    const message = data?.detail ?? `Falha na requisicao (${response.status})`;
    throw new Error(message);
  }

  return data;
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
  document.querySelectorAll(".nav-button").forEach((button) => {
    button.addEventListener("click", () => setActiveScreen(button.dataset.screen));
  });
}

function setActiveScreen(screenId) {
  state.activeScreen = screenId;
  refs.screenTitle.textContent = screenTitles[screenId] ?? "Painel";

  document.querySelectorAll(".nav-button").forEach((button) => {
    button.classList.toggle("is-active", button.dataset.screen === screenId);
  });

  document.querySelectorAll(".screen").forEach((screen) => {
    screen.classList.toggle("is-active", screen.id === screenId);
  });
}

function setupForms() {
  document.getElementById("login-form").addEventListener("submit", async (event) => {
    event.preventDefault();
    try {
      setStatus("Realizando login...");
      const data = await apiRequest("/api/auth/login", {
        method: "POST",
        body: JSON.stringify({
          email: document.getElementById("login-email").value,
          password: document.getElementById("login-password").value
        })
      }, false);

      persistSession(data);
      setOutput(data);
      setStatus("Login realizado com sucesso.");
      setActiveScreen("dashboard-screen");
      await refreshDashboard();
    } catch (error) {
      handleError(error);
    }
  });

  document.getElementById("register-form").addEventListener("submit", async (event) => {
    event.preventDefault();
    try {
      setStatus("Criando usuario...");
      const data = await apiRequest("/api/auth/register", {
        method: "POST",
        body: JSON.stringify({
          fullName: document.getElementById("register-name").value,
          email: document.getElementById("register-email").value,
          password: document.getElementById("register-password").value,
          role: Number(document.getElementById("register-role").value)
        })
      }, false);

      persistSession(data);
      setOutput(data);
      setStatus("Usuario criado e autenticado.");
      setActiveScreen("dashboard-screen");
      await refreshDashboard();
    } catch (error) {
      handleError(error);
    }
  });

  document.getElementById("team-form").addEventListener("submit", async (event) => {
    event.preventDefault();
    try {
      ensureAuthenticated();
      setStatus("Salvando equipe...");
      const data = await apiRequest("/api/teams", {
        method: "POST",
        body: JSON.stringify({
          name: document.getElementById("team-name").value,
          shortCode: document.getElementById("team-short-code").value,
          country: document.getElementById("team-country").value,
          coachName: document.getElementById("team-coach").value
        })
      });

      setOutput(data);
      setStatus("Equipe cadastrada com sucesso.");
      event.target.reset();
      await refreshDashboard();
      await loadCollection("Equipes", "/api/teams");
    } catch (error) {
      handleError(error);
    }
  });
}

function setupActions() {
  document.getElementById("btn-import-sample").addEventListener("click", async () => runAction(async () => {
    const data = await apiRequest("/api/imports/sample", { method: "POST" });
    setOutput(data);
    setStatus("Importacao amostral concluida.");
    await refreshDashboard();
  }, "Importando dados amostrais..."));

  document.getElementById("btn-import-real").addEventListener("click", async () => runAction(async () => {
    const data = await apiRequest("/api/imports/real", { method: "POST" });
    setOutput(data);
    setStatus("Importacao real concluida.");
    await refreshDashboard();
  }, "Importando dados reais..."));

  document.getElementById("btn-load-teams").addEventListener("click", () => loadCollection("Equipes", "/api/teams"));
  document.getElementById("btn-load-players").addEventListener("click", () => loadCollection("Jogadores", "/api/players"));
  document.getElementById("btn-load-matches").addEventListener("click", () => loadCollection("Partidas", "/api/matches"));
  document.getElementById("btn-load-metrics").addEventListener("click", () => loadCollection("Metricas", "/api/metrics"));
  document.getElementById("btn-refresh-dashboard").addEventListener("click", () => refreshDashboard());
  document.getElementById("btn-open-import-screen").addEventListener("click", () => setActiveScreen("import-screen"));
  document.getElementById("btn-logout").addEventListener("click", clearSession);
}

async function runAction(callback, statusMessage) {
  try {
    ensureAuthenticated();
    setStatus(statusMessage);
    await callback();
  } catch (error) {
    handleError(error);
  }
}

function ensureAuthenticated() {
  if (!state.token) {
    throw new Error("Faca login antes de usar esta tela.");
  }
}

async function refreshDashboard() {
  try {
    ensureAuthenticated();
    setStatus("Atualizando painel...");
    const [teams, players, matches, metrics] = await Promise.all([
      apiRequest("/api/teams", { method: "GET" }),
      apiRequest("/api/players", { method: "GET" }),
      apiRequest("/api/matches", { method: "GET" }),
      apiRequest("/api/metrics", { method: "GET" })
    ]);

    refs.statTeams.textContent = Array.isArray(teams) ? teams.length : 0;
    refs.statPlayers.textContent = Array.isArray(players) ? players.length : 0;
    refs.statMatches.textContent = Array.isArray(matches) ? matches.length : 0;
    refs.statMetrics.textContent = Array.isArray(metrics) ? metrics.length : 0;

    setStatus("Painel atualizado.");
  } catch (error) {
    handleError(error);
  }
}

async function loadCollection(label, path) {
  try {
    ensureAuthenticated();
    setStatus(`Carregando ${label.toLowerCase()}...`);
    setActiveScreen("explorer-screen");

    const data = await apiRequest(path, { method: "GET" });
    state.lastCollectionName = label;
    state.lastCollection = Array.isArray(data) ? data : [];

    refs.dataViewTitle.textContent = label;
    refs.dataViewCount.textContent = `${state.lastCollection.length} itens`;
    renderCollection(state.lastCollection, label);
    setOutput(data);
    setStatus(`${label} carregadas com sucesso.`);
  } catch (error) {
    handleError(error);
  }
}

function renderCollection(items, label) {
  if (!Array.isArray(items) || items.length === 0) {
    refs.dataRenderer.className = "data-renderer empty-state";
    refs.dataRenderer.textContent = `Nenhum registro encontrado em ${label.toLowerCase()}.`;
    return;
  }

  refs.dataRenderer.className = "data-renderer data-grid";
  refs.dataRenderer.innerHTML = items.map((item) => renderRecordCard(item, label)).join("");
}

function renderRecordCard(item, label) {
  const title = item.name
    ?? item.fullName
    ?? item.competition
    ?? item.id
    ?? label;

  const preferredKeys = [
    "shortCode",
    "country",
    "coachName",
    "position",
    "shirtNumber",
    "teamName",
    "homeTeamName",
    "awayTeamName",
    "matchDateUtc",
    "value",
    "unit",
    "scope",
    "recordedAtUtc"
  ];

  const details = preferredKeys
    .filter((key) => item[key] !== undefined && item[key] !== null && item[key] !== "")
    .slice(0, 5)
    .map((key) => `<span><strong>${formatKey(key)}:</strong> ${formatValue(item[key])}</span>`)
    .join("");

  return `
    <article class="record-card">
      <h4>${escapeHtml(String(title))}</h4>
      <div class="record-meta">
        ${details || "<span>Sem detalhes adicionais.</span>"}
      </div>
    </article>
  `;
}

function formatKey(key) {
  return key
    .replace(/([A-Z])/g, " $1")
    .replace(/^./, (char) => char.toUpperCase());
}

function formatValue(value) {
  if (typeof value === "string") {
    return escapeHtml(value);
  }

  return escapeHtml(String(value));
}

function escapeHtml(value) {
  return value
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;")
    .replaceAll("'", "&#39;");
}

function handleError(error) {
  const message = error?.message ?? "Ocorreu um erro inesperado.";
  setStatus(message, true);
  setOutput({ error: message });
}

if (state.token && state.user) {
  refreshDashboard();
}
