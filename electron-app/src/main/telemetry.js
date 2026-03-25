const { DeviceFingerprint } = require('./device-fingerprint');
const os = require('os');

class TelemetryCollector {
  constructor(store) {
    this.store = store;
    this.buffer = [];
    this.flushInterval = setInterval(() => this.flush(), 60000); // flush every 60s
  }

  async track(eventType, eventData = {}) {
    const fingerprint = await DeviceFingerprint.generate();
    const { app } = require('electron');

    this.buffer.push({
      eventType,
      eventData: JSON.stringify(eventData),
      deviceFingerprint: fingerprint,
      appVersion: app.getVersion(),
      operatingSystem: `${os.platform()} ${os.release()}`,
      occurredAt: new Date().toISOString()
    });

    // Auto-flush if buffer is large
    if (this.buffer.length >= 20) {
      this.flush();
    }
  }

  async flush() {
    if (this.buffer.length === 0) return;

    const events = [...this.buffer];
    this.buffer = [];

    const token = this.store.get('accessToken');
    if (!token) return; // Can't send without auth

    try {
      const { ApiClient } = require('./api-client');
      const client = new ApiClient(this.store);
      await client.sendTelemetry(events);
    } catch {
      // Re-add to buffer on failure (max 100 events to prevent memory leak)
      this.buffer.push(...events);
      if (this.buffer.length > 100) {
        this.buffer = this.buffer.slice(-100);
      }
    }
  }

  destroy() {
    clearInterval(this.flushInterval);
    this.flush();
  }
}

module.exports = { TelemetryCollector };
