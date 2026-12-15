import js from "@eslint/js";
import tseslint from "typescript-eslint";
import reactHooks from "eslint-plugin-react-hooks";
import prettierConfig from "eslint-config-prettier";

export default [
  { ignores: ["dist/**", "node_modules/**", "vite.config.ts"] },
  js.configs.recommended,
  ...tseslint.configs.recommended,
  {
    files: ["**/*.{ts,tsx}"],
    plugins: { "react-hooks": reactHooks },
    rules: {
      ...reactHooks.configs.recommended.rules,
      // The template's SignalR bootstrap builds a connection in an effect and stores it
      // with setState once per run (stable value, cleanup stops it). This is the
      // documented pattern for external-system subscriptions; revisit if hooks are refactored.
      "react-hooks/set-state-in-effect": "off",
    },
  },
  // Must be last: disables stylistic ESLint rules that conflict with Prettier.
  prettierConfig,
];
