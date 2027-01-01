import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  plugins: [react()],
  // In development the API runs on its own, see src/README.md.
  // The release notes are outside of this folder, so the whole repository is readable.
  server: { proxy: { '/api': 'http://localhost:5080' }, fs: { allow: ['../..'] } },
  test: { environment: 'jsdom', globals: true },
});
