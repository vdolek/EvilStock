import js from '@eslint/js';
import angular from 'angular-eslint';
import prettier from 'eslint-config-prettier/flat';
import { defineConfig, globalIgnores } from 'eslint/config';
import tseslint from 'typescript-eslint';

const restrictedPaths = [
  {
    name: '@angular/common/http',
    importNames: [
      'HttpClient',
      'HttpRequest',
      'HttpBackend',
      'HttpHandler',
      'HttpXhrBackend',
      'FetchBackend',
      'httpResource',
    ],
    message: 'Call the API through the generated client in src/app/api/generated/.',
  },
  { name: '@angular/core', importNames: ['NgZone'], message: 'The application is zoneless.' },
];

export default defineConfig(
  globalIgnores(['.angular', 'icons', 'playwright-report', 'test-results', 'src/app/api/generated']),
  {
    linterOptions: { noInlineConfig: true, reportUnusedDisableDirectives: 'error' },
  },
  {
    files: ['**/*.ts'],
    extends: [
      js.configs.recommended,
      tseslint.configs.strictTypeChecked,
      tseslint.configs.stylisticTypeChecked,
      angular.configs.tsRecommended,
    ],
    processor: angular.processInlineTemplates,
    languageOptions: {
      parserOptions: {
        projectService: true,
        tsconfigRootDir: import.meta.dirname,
      },
    },
    rules: {
      '@typescript-eslint/ban-ts-comment': [
        'error',
        { 'ts-expect-error': true, 'ts-ignore': true, 'ts-nocheck': true },
      ],
      '@typescript-eslint/no-extraneous-class': ['error', { allowWithDecorator: true }],
      '@angular-eslint/component-selector': ['error', { type: 'element', prefix: 'app', style: 'kebab-case' }],
      '@angular-eslint/directive-selector': ['error', { type: 'attribute', prefix: 'app', style: 'camelCase' }],
      '@angular-eslint/prefer-signals': 'error',
      'no-restricted-imports': ['error', { paths: restrictedPaths }],
    },
  },
  {
    files: ['src/app/**/*.ts'],
    ignores: [
      'src/app/pages/**',
      'src/app/investments/names.ts',
      'src/app/investments/price-download.ts',
      'src/app/investments/selection.ts',
      'src/app/investments/transaction-pages.ts',
      'src/app/investments/assets-card/**',
      '**/*.spec.ts',
    ],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          paths: restrictedPaths,
          patterns: [
            {
              regex: 'api/generated$',
              message:
                'Code the shell loads imports a generated service from its own file; the index pulls every service into the initial bundle.',
            },
          ],
        },
      ],
    },
  },
  {
    files: ['**/*.html'],
    extends: [angular.configs.templateRecommended, angular.configs.templateAccessibility],
    rules: {
      '@angular-eslint/template/no-inline-styles': 'error',
      '@angular-eslint/template/prefer-control-flow': 'error',
    },
  },
  prettier,
);
