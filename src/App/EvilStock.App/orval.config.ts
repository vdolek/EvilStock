import { defineConfig } from 'orval';

export default defineConfig({
  evilstock: {
    input: { target: '../../Api/openapi.json' },
    output: {
      target: 'src/app/api/generated/evilstock.ts',
      schemas: 'src/app/api/generated/model',
      mode: 'tags-split',
      client: 'angular',
      clean: true,
      override: {
        angular: { retrievalClient: 'both' },
      },
    },
  },
});
