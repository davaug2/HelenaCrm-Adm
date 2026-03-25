// DOM elements
const loginScreen = document.getElementById('login-screen');
const appScreen = document.getElementById('app-screen');
const btnLogin = document.getElementById('btn-login');
const btnDownload = document.getElementById('btn-download');
const urlInput = document.getElementById('url-input');
const formatSelect = document.getElementById('format-select');
const qualitySelect = document.getElementById('quality-select');
const downloadsContainer = document.getElementById('downloads-container');
const emptyState = document.getElementById('empty-state');
const planBadge = document.getElementById('plan-badge');
const downloadsCount = document.getElementById('downloads-count');
const userAvatar = document.getElementById('user-avatar');
const userName = document.getElementById('user-name');
const downloadPathDisplay = document.getElementById('download-path-display');
const btnMenu = document.getElementById('btn-menu');
const dropdownMenu = document.getElementById('dropdown-menu');
const upgradeBanner = document.getElementById('upgrade-banner');
const btnUpgrade = document.getElementById('btn-upgrade');
const btnManageSub = document.getElementById('btn-manage-sub');
const btnChangePath = document.getElementById('btn-change-path');
const btnLogout = document.getElementById('btn-logout');
const updateToast = document.getElementById('update-toast');

let downloads = [];

// Initialize
async function init() {
  const profile = await window.api.getProfile();
  if (profile) {
    showApp(profile);
  } else {
    showLogin();
  }

  const downloadPath = await window.api.getDownloadPath();
  downloadPathDisplay.textContent = `📁 ${shortenPath(downloadPath)}`;
  downloadPathDisplay.title = downloadPath;
}

function showLogin() {
  loginScreen.classList.remove('hidden');
  appScreen.classList.add('hidden');
}

function showApp(profile) {
  loginScreen.classList.add('hidden');
  appScreen.classList.remove('hidden');
  updateProfile(profile);
}

function updateProfile(profile) {
  userName.textContent = profile.displayName || profile.email;
  if (profile.avatarUrl) {
    userAvatar.src = profile.avatarUrl;
  }

  const plan = profile.plan.toLowerCase();
  planBadge.textContent = profile.plan;
  planBadge.className = `plan-badge ${plan}`;
  downloadsCount.textContent = `${profile.downloadsUsed}/${profile.downloadsLimit}`;

  if (profile.downloadsRemaining <= 0) {
    upgradeBanner.classList.remove('hidden');
    btnDownload.disabled = true;
  } else {
    upgradeBanner.classList.add('hidden');
    btnDownload.disabled = false;
  }
}

// Auth
btnLogin.addEventListener('click', () => {
  window.api.login();
});

window.api.onAuthSuccess((profile) => {
  showApp(profile);
});

window.api.onAuthLoggedOut(() => {
  showLogin();
});

// Download
btnDownload.addEventListener('click', async () => {
  const url = urlInput.value.trim();
  if (!url) return;

  urlInput.value = '';
  btnDownload.disabled = true;

  const format = formatSelect.value;
  const audioOnly = format === 'mp3';

  addDownloadItem(url);

  const result = await window.api.startDownload(url, {
    format: audioOnly ? 'mp3' : 'mp4',
    quality: qualitySelect.value,
    audioOnly
  });

  btnDownload.disabled = false;

  // Refresh profile to update counts
  const profile = await window.api.getProfile();
  if (profile) updateProfile(profile);
});

urlInput.addEventListener('keydown', (e) => {
  if (e.key === 'Enter') btnDownload.click();
});

function addDownloadItem(url) {
  emptyState.classList.add('hidden');

  const id = Date.now();
  downloads.unshift({ id, url, status: 'downloading', title: '' });

  const item = document.createElement('div');
  item.className = 'download-item';
  item.id = `dl-${id}`;
  item.innerHTML = `
    <div class="info">
      <div class="title">Baixando...</div>
      <div class="url">${escapeHtml(url)}</div>
    </div>
    <div class="status status-downloading">Baixando</div>
  `;

  downloadsContainer.insertBefore(item, downloadsContainer.firstChild);
}

window.api.onDownloadProgress((data) => {
  // Find the item by URL
  const dl = downloads.find(d => d.url === data.url);
  if (!dl) return;

  dl.status = data.status;
  const item = document.getElementById(`dl-${dl.id}`);
  if (!item) return;

  const statusEl = item.querySelector('.status');
  const titleEl = item.querySelector('.title');

  if (data.status === 'completed' && data.result) {
    dl.title = data.result.title;
    titleEl.textContent = data.result.title;
    statusEl.textContent = 'Concluído';
    statusEl.className = 'status status-completed';
  } else if (data.status === 'failed') {
    titleEl.textContent = data.error || 'Falha no download';
    statusEl.textContent = 'Falhou';
    statusEl.className = 'status status-failed';
  }
});

// Path
downloadPathDisplay.addEventListener('click', async () => {
  const newPath = await window.api.setDownloadPath();
  downloadPathDisplay.textContent = `📁 ${shortenPath(newPath)}`;
  downloadPathDisplay.title = newPath;
});

btnChangePath.addEventListener('click', async () => {
  const newPath = await window.api.setDownloadPath();
  downloadPathDisplay.textContent = `📁 ${shortenPath(newPath)}`;
  downloadPathDisplay.title = newPath;
  dropdownMenu.classList.add('hidden');
});

// Menu
btnMenu.addEventListener('click', (e) => {
  e.stopPropagation();
  dropdownMenu.classList.toggle('hidden');
});

document.addEventListener('click', () => {
  dropdownMenu.classList.add('hidden');
});

btnLogout.addEventListener('click', () => {
  window.api.logout();
  dropdownMenu.classList.add('hidden');
});

btnManageSub.addEventListener('click', () => {
  window.api.manageSubscription();
  dropdownMenu.classList.add('hidden');
});

// Upgrade
btnUpgrade.addEventListener('click', () => {
  // Open Stripe checkout for Basic plan by default
  window.api.checkout('BASIC_PRICE_ID');
});

// Update toast
window.api.onUpdateDownloaded(() => {
  updateToast.classList.remove('hidden');
});

// Helpers
function shortenPath(p) {
  if (!p) return '';
  const parts = p.split(/[\\/]/);
  if (parts.length > 3) {
    return `.../${parts.slice(-2).join('/')}`;
  }
  return p;
}

function escapeHtml(str) {
  const div = document.createElement('div');
  div.textContent = str;
  return div.innerHTML;
}

// Init
init();
