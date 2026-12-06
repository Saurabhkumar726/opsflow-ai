---
name: playwright-testing
description: Use this skill when writing, debugging, or running Playwright end-to-end tests, browser assertions, or light/dark theme visual checks for OpsFlow AI.
---

# Playwright Testing

## Best Practices
1. **Resilient Locators**: Prefer role, label, and test-id locators (`getByRole`, `getByLabel`, `getByTestId`) over brittle CSS/XPath selectors.
2. **No Arbitrary Sleeps**: Use Playwright's built-in web-first assertions (`await expect(locator).toBeVisible()`) instead of `waitForTimeout`.
3. **Isolation**: Each test should set up its own state (via API seeding or storageState) and not depend on test execution order.
4. **Theme & Responsive Coverage**: Verify critical flows across desktop and mobile viewports and both light and dark color schemes.

## Verification
- Run `npx playwright test` (or project test script) and inspect trace/report output on failure.
