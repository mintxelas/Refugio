import type { Page } from '@playwright/test';

/** Collects the console messages a production CSP block leaves. */
export function cspViolations(page: Page) {
  const violations: string[] = [];
  page.on('console', m => { if (/Content Security Policy|Refused to/i.test(m.text())) violations.push(m.text()); });
  return violations;
}
