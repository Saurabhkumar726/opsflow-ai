---
name: react-component-development
description: Use this skill when building or refactoring React, TypeScript, Vite, and Tailwind CSS components, hooks, or SignalR-connected views with light and dark theme support.
---

# React Component Development

## Standards
- **TypeScript**: Use strict typing for props, state, and API responses; avoid `any`.
- **Tailwind CSS & Themes**: Support both light and dark themes (`dark:` classes or semantic CSS variables) and responsive breakpoints (`sm:`, `md:`, `lg:`).
- **Accessibility**: Use semantic HTML (`button`, `nav`, `main`, `dialog`), keyboard navigation, focus-visible rings, and ARIA labels on icon-only controls.

## Steps
1. Inspect `package.json`, `tsconfig.json`, Tailwind config, and existing UI primitives before creating new components.
2. Keep components focused and composable; extract reusable data-fetching or SignalR subscription logic into custom hooks (`use*`).
3. Explicitly handle `loading`, `empty`, `error`, and `success` states.
4. Never reference server-side secrets in `import.meta.env.VITE_*` variables.
5. Run type-checking (`tsc --noEmit`), linting, and component/Playwright tests to verify.
