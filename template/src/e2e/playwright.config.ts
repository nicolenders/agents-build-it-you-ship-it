import { defineConfig, devices } from '@playwright/test';
import { defineBddConfig } from 'playwright-bdd';

// The scenarios of the specification are the tests. Nobody copies them.
const scenarios = defineBddConfig({
  features: '../../spec/requirements/*/acceptance.feature',
  featuresRoot: '../../spec/requirements',
  steps: 'steps/*.ts',
  tags: 'not @pending',
});

export default defineConfig({
  // All tests share one database, so they run one after the other.
  workers: 1,
  forbidOnly: !!process.env.CI,
  reporter: 'list',
  use: {
    ...devices['Desktop Chrome'],
    baseURL: process.env.APP_URL ?? 'http://localhost:8080',
    locale: 'en-GB',
    trace: 'retain-on-failure',
  },
  projects: [
    { name: 'scenarios', testDir: scenarios },
    { name: 'checks', testDir: 'checks' },
  ],
});
