import crypto from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import react from '@vitejs/plugin-react';
import { defineConfig, type Plugin } from 'vite';

/**
 * DEV-30 / PCI-DSS 4.0 Req 6.4.3 :
 * Injecte automatiquement les empreintes Subresource Integrity (sha384-...)
 * sur tous les scripts et feuilles de style locaux émis dans dist/index.html.
 */
function subresourceIntegrityPlugin(): Plugin {
  return {
    name: 'ticketflow-sri-sha384',
    apply: 'build',
    closeBundle() {
      const distDir = path.resolve(process.cwd(), 'dist');
      const indexPath = path.join(distDir, 'index.html');
      if (!fs.existsSync(indexPath)) return;

      let html = fs.readFileSync(indexPath, 'utf8');

      const computeSha384 = (relPath: string): string | null => {
        const clean = relPath.replace(/^\//, '');
        const fullPath = path.join(distDir, clean);
        if (!fs.existsSync(fullPath)) return null;
        const hash = crypto.createHash('sha384').update(fs.readFileSync(fullPath)).digest('base64');
        return `sha384-${hash}`;
      };

      html = html.replace(
        /<script\s+([^>]*?)src="(\/assets\/[^"]+)"([^>]*)><\/script>/g,
        (match: string, before: string, src: string, after: string) => {
          if (match.includes('integrity=')) return match;
          const sri = computeSha384(src);
          return sri
            ? `<script ${before}src="${src}" integrity="${sri}" crossorigin="anonymous"${after}></script>`
            : match;
        },
      );

      html = html.replace(
        /<link\s+([^>]*?)href="(\/assets\/[^"]+\.css)"([^>]*)>/g,
        (match: string, before: string, href: string, after: string) => {
          if (match.includes('integrity=')) return match;
          const sri = computeSha384(href);
          return sri
            ? `<link ${before}href="${href}" integrity="${sri}" crossorigin="anonymous"${after}>`
            : match;
        },
      );

      fs.writeFileSync(indexPath, html, 'utf8');
    },
  };
}

/**
 * In `vite dev`, @vite/client injects inline <style> tags for HMR and CSS modules.
 * Allow 'unsafe-inline' in style-src only during dev serve, keeping production builds strict.
 */
function devCspStylePlugin(): Plugin {
  return {
    name: 'ticketflow-dev-csp-style',
    apply: 'serve',
    transformIndexHtml(html: string) {
      return html.replace(
        "style-src 'self' https://fonts.googleapis.com;",
        "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com;",
      );
    },
  };
}

export default defineConfig({
  plugins: [react(), devCspStylePlugin(), subresourceIntegrityPlugin()],
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      '/api': {
        target: 'http://localhost:5145',
        changeOrigin: true,
      },
    },
  },
  // Le build de prod (dist) est servi par `vite preview` (port 4173) ; comme le serveur dev,
  // on proxifie /api vers l'API .NET pour tester le parcours complet (checkout → Stripe) en UI stylée.
  preview: {
    port: 4173,
    strictPort: true,
    proxy: {
      '/api': {
        target: 'http://localhost:5145',
        changeOrigin: true,
      },
    },
  },
});
