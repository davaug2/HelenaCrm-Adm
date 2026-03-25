const { contextBridge, ipcRenderer } = require('electron');

contextBridge.exposeInMainWorld('api', {
  // Auth
  login: () => ipcRenderer.invoke('auth:login'),
  logout: () => ipcRenderer.invoke('auth:logout'),
  getProfile: () => ipcRenderer.invoke('auth:getProfile'),

  // Downloads
  checkDownload: () => ipcRenderer.invoke('download:check'),
  startDownload: (url, options) => ipcRenderer.invoke('download:start', url, options),
  setDownloadPath: () => ipcRenderer.invoke('download:setPath'),
  getDownloadPath: () => ipcRenderer.invoke('download:getPath'),

  // Subscription
  checkout: (priceId) => ipcRenderer.invoke('subscription:checkout', priceId),
  manageSubscription: () => ipcRenderer.invoke('subscription:portal'),

  // Events from main process
  onAuthSuccess: (callback) => ipcRenderer.on('auth:success', (_e, data) => callback(data)),
  onAuthLoggedOut: (callback) => ipcRenderer.on('auth:loggedOut', () => callback()),
  onDownloadProgress: (callback) => ipcRenderer.on('download:progress', (_e, data) => callback(data)),
  onUpdateAvailable: (callback) => ipcRenderer.on('update:available', (_e, data) => callback(data)),
  onUpdateDownloaded: (callback) => ipcRenderer.on('update:downloaded', (_e, data) => callback(data))
});
