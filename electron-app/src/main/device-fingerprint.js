const crypto = require('crypto');
const os = require('os');

class DeviceFingerprint {
  static async generate() {
    // Try node-machine-id first for a stable hardware-based ID
    try {
      const { machineIdSync } = require('node-machine-id');
      return machineIdSync(true);
    } catch {
      // Fallback: hash from OS-level identifiers
      return this._fallbackFingerprint();
    }
  }

  static _fallbackFingerprint() {
    const components = [
      os.hostname(),
      os.platform(),
      os.arch(),
      os.cpus().length.toString(),
      os.cpus()[0]?.model || '',
      os.totalmem().toString(),
      os.homedir()
    ];

    return crypto
      .createHash('sha256')
      .update(components.join('|'))
      .digest('hex');
  }
}

module.exports = { DeviceFingerprint };
