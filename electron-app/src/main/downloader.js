const { spawn } = require('child_process');
const path = require('path');
const fs = require('fs');
const os = require('os');

class VideoDownloader {
  constructor() {
    this.ytDlpPath = this._findYtDlp();
  }

  _findYtDlp() {
    // Check bundled binary first
    const { app } = require('electron');
    const resourcesPath = process.resourcesPath || path.join(__dirname, '..', '..', '..');
    const ext = os.platform() === 'win32' ? '.exe' : '';
    const bundled = path.join(resourcesPath, 'bin', `yt-dlp${ext}`);
    if (fs.existsSync(bundled)) return bundled;

    // Fall back to system PATH
    return os.platform() === 'win32' ? 'yt-dlp.exe' : 'yt-dlp';
  }

  async download(url, outputDir, options = {}) {
    return new Promise((resolve, reject) => {
      const format = options.format || 'mp4';
      const quality = options.quality || 'best';

      const args = [
        url,
        '-o', path.join(outputDir, '%(title)s.%(ext)s'),
        '--format', quality,
        '--merge-output-format', format,
        '--no-playlist',
        '--print-json',
        '--no-warnings',
        '--cookies-from-browser', options.browser || 'chrome'
      ];

      if (options.audioOnly) {
        args.push('--extract-audio', '--audio-format', 'mp3');
      }

      let jsonOutput = '';
      let stderrOutput = '';

      const proc = spawn(this.ytDlpPath, args, {
        env: { ...process.env },
        windowsHide: true
      });

      proc.stdout.on('data', (data) => {
        jsonOutput += data.toString();
      });

      proc.stderr.on('data', (data) => {
        stderrOutput += data.toString();
      });

      proc.on('close', (code) => {
        if (code !== 0) {
          return reject(new Error(stderrOutput || `yt-dlp exited with code ${code}`));
        }

        try {
          // yt-dlp --print-json outputs video metadata as JSON
          const lines = jsonOutput.trim().split('\n');
          const metadata = JSON.parse(lines[lines.length - 1]);

          const filePath = metadata._filename || metadata.filename || path.join(outputDir, `${metadata.title}.${format}`);

          resolve({
            title: metadata.title || 'Unknown',
            filePath: filePath,
            fileSize: metadata.filesize || metadata.filesize_approx || 0,
            format: metadata.ext || format,
            duration: metadata.duration || 0,
            source: this._detectSource(url),
            thumbnail: metadata.thumbnail
          });
        } catch {
          resolve({
            title: 'Downloaded video',
            filePath: outputDir,
            fileSize: 0,
            format: format,
            source: this._detectSource(url)
          });
        }
      });

      proc.on('error', (err) => {
        reject(new Error(`Failed to start yt-dlp: ${err.message}. Make sure yt-dlp is installed.`));
      });
    });
  }

  _detectSource(url) {
    const lower = url.toLowerCase();
    if (lower.includes('youtube.com') || lower.includes('youtu.be')) return 'YouTube';
    if (lower.includes('instagram.com')) return 'Instagram';
    if (lower.includes('tiktok.com')) return 'TikTok';
    if (lower.includes('twitter.com') || lower.includes('x.com')) return 'Twitter';
    if (lower.includes('vimeo.com')) return 'Vimeo';
    return 'Other';
  }
}

module.exports = { VideoDownloader };
