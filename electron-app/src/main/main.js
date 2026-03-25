const { app, BrowserWindow, ipcMain, shell, dialog } = require('electron');
const { autoUpdater } = require('electron-updater');
const path = require('path');
const { DeviceFingerprint } = require('./device-fingerprint');
const { ApiClient } = require('./api-client');
const { VideoDownloader } = require('./downloader');
const { TelemetryCollector } = require('./telemetry');
const Store = require('electron-store');

const store = new Store({
  defaults: {
    downloadPath: app.getPath('downloads'),
    accessToken: null,
    refreshToken: null,
    apiBaseUrl: 'http://localhost:8080'
  }
});

let mainWindow;
let apiClient;
let telemetry;

function createWindow() {
  mainWindow = new BrowserWindow({
    width: 900,
    height: 680,
    minWidth: 700,
    minHeight: 500,
    webPreferences: {
      preload: path.join(__dirname, '..', 'preload', 'preload.js'),
      contextIsolation: true,
      nodeIntegration: false
    },
    titleBarStyle: 'hiddenInset',
    show: false
  });

  mainWindow.loadFile(path.join(__dirname, '..', 'renderer', 'index.html'));

  mainWindow.once('ready-to-show', () => {
    mainWindow.show();
  });

  mainWindow.on('closed', () => {
    mainWindow = null;
  });
}

// Auth0 login via system browser
async function handleAuth0Login() {
  const authUrl = buildAuth0Url();
  await shell.openExternal(authUrl);
}

function buildAuth0Url() {
  const domain = store.get('auth0Domain', 'YOUR_DOMAIN.auth0.com');
  const clientId = store.get('auth0ClientId', 'YOUR_CLIENT_ID');
  const audience = store.get('auth0Audience', 'YOUR_API_AUDIENCE');
  const redirectUri = 'http://localhost:18234/callback';

  const params = new URLSearchParams({
    response_type: 'code',
    client_id: clientId,
    redirect_uri: redirectUri,
    audience: audience,
    scope: 'openid profile email offline_access'
  });

  return `https://${domain}/authorize?${params.toString()}`;
}

// Local HTTP server for Auth0 callback
const http = require('http');
let authServer;

function startAuthCallbackServer() {
  authServer = http.createServer(async (req, res) => {
    const url = new URL(req.url, 'http://localhost:18234');
    if (url.pathname === '/callback' && url.searchParams.has('code')) {
      const code = url.searchParams.get('code');

      try {
        const tokens = await exchangeCodeForTokens(code);
        store.set('accessToken', tokens.access_token);
        if (tokens.refresh_token) {
          store.set('refreshToken', tokens.refresh_token);
        }

        apiClient = new ApiClient(store);

        // Register device
        const fingerprint = await DeviceFingerprint.generate();
        await apiClient.registerDevice(fingerprint);

        // Get user profile
        const profile = await apiClient.getUserProfile(fingerprint);

        mainWindow.webContents.send('auth:success', profile);

        res.writeHead(200, { 'Content-Type': 'text/html' });
        res.end('<html><body><h2>Login realizado com sucesso!</h2><p>Pode fechar esta janela.</p><script>window.close()</script></body></html>');

        telemetry.track('AppStarted', { method: 'auth0' });
      } catch (err) {
        res.writeHead(500, { 'Content-Type': 'text/html' });
        res.end(`<html><body><h2>Erro no login</h2><p>${err.message}</p></body></html>`);
      }
    }
  });

  authServer.listen(18234);
}

async function exchangeCodeForTokens(code) {
  const axios = require('axios');
  const domain = store.get('auth0Domain', 'YOUR_DOMAIN.auth0.com');
  const clientId = store.get('auth0ClientId', 'YOUR_CLIENT_ID');

  const response = await axios.post(`https://${domain}/oauth/token`, {
    grant_type: 'authorization_code',
    client_id: clientId,
    code: code,
    redirect_uri: 'http://localhost:18234/callback'
  });

  return response.data;
}

// IPC handlers
ipcMain.handle('auth:login', async () => {
  await handleAuth0Login();
});

ipcMain.handle('auth:logout', async () => {
  store.delete('accessToken');
  store.delete('refreshToken');
  apiClient = null;
  mainWindow.webContents.send('auth:loggedOut');
});

ipcMain.handle('auth:getProfile', async () => {
  if (!apiClient) return null;
  const fingerprint = await DeviceFingerprint.generate();
  return apiClient.getUserProfile(fingerprint);
});

ipcMain.handle('download:check', async () => {
  if (!apiClient) return { allowed: false, reason: 'Not logged in' };
  const fingerprint = await DeviceFingerprint.generate();
  return apiClient.checkDownload(fingerprint);
});

ipcMain.handle('download:start', async (_event, url, options) => {
  if (!apiClient) throw new Error('Not logged in');

  const fingerprint = await DeviceFingerprint.generate();

  // Check limits first
  const check = await apiClient.checkDownload(fingerprint);
  if (!check.allowed) {
    return { success: false, error: check.reason };
  }

  const downloadPath = store.get('downloadPath');
  const downloader = new VideoDownloader();

  try {
    mainWindow.webContents.send('download:progress', { url, status: 'downloading' });

    const result = await downloader.download(url, downloadPath, options);

    // Record successful download
    await apiClient.recordDownload({
      deviceFingerprint: fingerprint,
      url: url,
      title: result.title,
      fileSizeBytes: result.fileSize,
      outputFormat: result.format,
      success: true
    });

    telemetry.track('DownloadCompleted', {
      source: result.source,
      fileSizeBytes: result.fileSize,
      format: result.format
    });

    mainWindow.webContents.send('download:progress', { url, status: 'completed', result });
    return { success: true, result };
  } catch (err) {
    // Record failed download
    await apiClient.recordDownload({
      deviceFingerprint: fingerprint,
      url: url,
      success: false,
      errorMessage: err.message
    });

    telemetry.track('DownloadFailed', { url, error: err.message });

    mainWindow.webContents.send('download:progress', { url, status: 'failed', error: err.message });
    return { success: false, error: err.message };
  }
});

ipcMain.handle('download:setPath', async () => {
  const result = await dialog.showOpenDialog(mainWindow, {
    properties: ['openDirectory']
  });
  if (!result.canceled && result.filePaths[0]) {
    store.set('downloadPath', result.filePaths[0]);
    return result.filePaths[0];
  }
  return store.get('downloadPath');
});

ipcMain.handle('download:getPath', () => {
  return store.get('downloadPath');
});

ipcMain.handle('subscription:checkout', async (_event, priceId) => {
  if (!apiClient) throw new Error('Not logged in');
  const result = await apiClient.createCheckout(priceId, 'http://localhost:18234/success', 'http://localhost:18234/cancel');
  if (result.url) {
    await shell.openExternal(result.url);
  }
  return result;
});

ipcMain.handle('subscription:portal', async () => {
  if (!apiClient) throw new Error('Not logged in');
  const result = await apiClient.createPortal('http://localhost:18234/portal-return');
  if (result.url) {
    await shell.openExternal(result.url);
  }
  return result;
});

// App lifecycle
app.whenReady().then(async () => {
  telemetry = new TelemetryCollector(store);
  startAuthCallbackServer();

  // Restore session if token exists
  if (store.get('accessToken')) {
    apiClient = new ApiClient(store);
  }

  createWindow();

  // Auto-update
  autoUpdater.checkForUpdatesAndNotify();

  autoUpdater.on('update-available', (info) => {
    mainWindow?.webContents.send('update:available', info);
  });

  autoUpdater.on('update-downloaded', (info) => {
    mainWindow?.webContents.send('update:downloaded', info);
  });

  telemetry.track('AppStarted', { version: app.getVersion() });
});

app.on('window-all-closed', () => {
  telemetry?.flush();
  if (authServer) authServer.close();
  if (process.platform !== 'darwin') app.quit();
});

app.on('activate', () => {
  if (BrowserWindow.getAllWindows().length === 0) createWindow();
});
