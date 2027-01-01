import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  plugins: [react()],
  // In development the API runs on its own, see src/README.md.
  server: { proxy: { '/api': 'http://localhost:5080' } },
  test: { environment: 'jsdom', globals: true },
});
