import js from '@eslint/js'
import globals from 'globals'
import reactHooks from 'eslint-plugin-react-hooks'
import reactRefresh from 'eslint-plugin-react-refresh'
import tseslint from 'typescript-eslint'
import prettier from 'eslint-config-prettier'
import storybook from 'eslint-plugin-storybook'
import { defineConfig, globalIgnores } from 'eslint/config'

export default defineConfig([
  // shadcn output (components/shadcn/) and the generated API client are never hand-edited
  globalIgnores([
    'dist',
    'storybook-static',
    'src/components/shadcn',
    'src/lib/api/generated',
    'src/routeTree.gen.ts',
  ]),
  {
    files: ['**/*.{ts,tsx}'],
    extends: [
      js.configs.recommended,
      tseslint.configs.recommended,
      reactHooks.configs.flat.recommended,
      reactRefresh.configs.vite,
    ],
    languageOptions: {
      globals: globals.browser,
    },
  },
  {
    // Everything in src/ uses the FlixFind wrappers in components/, never the raw shadcn files.
    files: ['src/**/*.{ts,tsx}'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            {
              group: ['@/components/shadcn/*', '**/shadcn/*'],
              message:
                'Import the FlixFind wrapper from @/components/<name> instead of the raw shadcn file.',
            },
          ],
        },
      ],
    },
  },
  {
    // Only the wrapper files may import shadcn. Their stories and tests still use the wrappers.
    files: ['src/components/*.tsx'],
    ignores: ['src/components/*.{stories,test}.tsx'],
    rules: { 'no-restricted-imports': 'off' },
  },
  ...storybook.configs['flat/recommended'],
  prettier,
])
