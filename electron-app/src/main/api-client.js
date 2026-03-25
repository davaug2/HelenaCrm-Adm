const axios = require('axios');

class ApiClient {
  constructor(store) {
    this.store = store;
    this.baseUrl = store.get('apiBaseUrl', 'http://localhost:8080');

    this.http = axios.create({
      baseURL: this.baseUrl,
      timeout: 30000
    });

    this.http.interceptors.request.use((config) => {
      const token = this.store.get('accessToken');
      if (token) {
        config.headers.Authorization = `Bearer ${token}`;
      }
      return config;
    });
  }

  async getUserProfile(deviceFingerprint) {
    const { data } = await this.http.get('/api/users/me', {
      params: { deviceFingerprint }
    });
    return data;
  }

  async registerDevice(fingerprint) {
    const os = require('os');
    const { app } = require('electron');
    await this.http.post('/api/users/devices', {
      deviceFingerprint: fingerprint,
      operatingSystem: `${os.platform()} ${os.release()}`,
      appVersion: app.getVersion(),
      machineName: os.hostname()
    });
  }

  async checkDownload(deviceFingerprint) {
    const { data } = await this.http.post('/api/license/check-download', {
      deviceFingerprint
    });
    return data;
  }

  async recordDownload(record) {
    await this.http.post('/api/license/record-download', record);
  }

  async createCheckout(priceId, successUrl, cancelUrl) {
    const { data } = await this.http.post('/api/subscription/checkout', {
      priceId, successUrl, cancelUrl
    });
    return data;
  }

  async createPortal(returnUrl) {
    const { data } = await this.http.post('/api/subscription/portal', {
      returnUrl
    });
    return data;
  }

  async sendTelemetry(events) {
    await this.http.post('/api/telemetry/batch', { events });
  }
}

module.exports = { ApiClient };
