import { createBdd, test as base } from 'playwright-bdd';

/** What a scenario remembers from one step to the next. Add a field when a step needs one. */
type World = { answer?: unknown };

export const test = base.extend<{ world: World }>({
  world: async ({}, use) => use({}),
});

// Import these three in every step file: import { Given, Then, When } from './world.ts';
// Every scenario has to start with the same invented data. Reset it here when the product can store something.
export const { Given, When, Then } = createBdd(test);
