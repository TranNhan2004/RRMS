import { defineConfig } from 'vitest/config';

export default defineConfig({
  resolve: {
    // Resolve the local UI package against this application's Angular runtime.
    preserveSymlinks: true,
    dedupe: [
      '@angular/core',
      '@angular/common',
      '@angular/forms',
      '@angular/platform-browser',
      '@angular/material',
      '@angular/cdk',
      'rxjs',
    ],
  },
  test: {
    server: {
      deps: {
        inline: ['@team-platform/ui'],
      },
    },
  },
});
